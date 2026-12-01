using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace COMP4122.Flow
{
    /// <summary>Progress kept across runs. Serialized with JsonUtility.</summary>
    [Serializable]
    public sealed class MetaSaveData
    {
        public int version = 1;
        public int runsStarted;
        public int runsWon;
        public int bossesDefeated;
        public int bestAct;
        public List<string> unlocked = new List<string>();

        public int Get(MetaCounter counter)
        {
            switch (counter)
            {
                case MetaCounter.RunsStarted: return runsStarted;
                case MetaCounter.RunsWon: return runsWon;
                case MetaCounter.BossesDefeated: return bossesDefeated;
                default: return bestAct;
            }
        }

        /// <summary>Permanent max-health bonus from the hard-capped meta track.</summary>
        public float MetaHealthBonus => Mathf.Min(FlowContent.MetaHealthCap, bossesDefeated * FlowContent.MetaHealthPerBoss);

        /// <summary>Unlocks every achievement whose threshold is met; returns the new ones.</summary>
        public List<AchievementDef> CheckAchievements()
        {
            List<AchievementDef> earned = new List<AchievementDef>();
            foreach (AchievementDef achievement in FlowContent.Achievements)
            {
                if (!unlocked.Contains(achievement.UnlockId) && Get(achievement.Counter) >= achievement.Threshold)
                {
                    unlocked.Add(achievement.UnlockId);
                    earned.Add(achievement);
                }
            }

            return earned;
        }
    }

    public static class MetaSave
    {
        public const string FileName = "evoture_meta.json";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>Loads the save; a missing or corrupt file yields fresh data (a corrupt one is kept as .bak).</summary>
        public static MetaSaveData Load(string path)
        {
            if (!File.Exists(path))
            {
                return new MetaSaveData();
            }

            try
            {
                MetaSaveData data = JsonUtility.FromJson<MetaSaveData>(File.ReadAllText(path));
                if (data == null)
                {
                    throw new InvalidDataException("Empty save file.");
                }

                if (data.unlocked == null)
                {
                    data.unlocked = new List<string>();
                }

                return data;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[RunFlow] Save at {path} is unreadable ({exception.Message}); starting fresh. Old file kept as .bak.");
                try
                {
                    File.Copy(path, path + ".bak", true);
                }
                catch (Exception)
                {
                    // Backup is best effort; the fresh save must still load.
                }

                return new MetaSaveData();
            }
        }

        /// <summary>Writes to a temp file first, then swaps it in, so a crash mid-write never loses the save.</summary>
        public static void Save(MetaSaveData data, string path)
        {
            try
            {
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }
            }
            catch (Exception exception)
            {
                Debug.LogError($"[RunFlow] Could not save progress to {path}: {exception.Message}");
            }
        }
    }
}
