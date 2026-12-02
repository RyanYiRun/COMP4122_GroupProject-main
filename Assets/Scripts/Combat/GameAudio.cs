using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Small audio front end. The clips live in Resources/Audio, are loaded once, and are
    /// played through a tiny pool of AudioSources so a burst of bolts never allocates.
    /// Effects are rate limited per sound: fifty bolts a second should read as a rhythm,
    /// not as a single buzzing noise.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        public enum Sfx
        {
            Shoot,
            Hit,
            EnemyDie,
            PlayerHurt,
            Coin,
            Click,
            Slam,
            Charge
        }

        private static GameAudio instance;

        private const int SourceCount = 8;
        private const float SfxVolume = 0.55f;

        // Per-effect gain. The current mix is deliberately minimal: the wand and the music only.
        // Set any other entry back to 0.3-1.0 to bring that effect back.
        private static readonly float[] Gain =
        {
            0.20f, // Shoot
            0f,    // Hit
            0f,    // EnemyDie
            0f,    // PlayerHurt
            0f,    // Coin
            0f,    // Click
            0f,    // Slam
            0f     // Charge
        };
        private const float MusicVolume = 0.16f;

        private readonly float[] nextAllowed = new float[8];
        private AudioSource[] sources;
        private AudioSource musicSource;
        private AudioClip[] clips;
        private AudioClip[] shootClips;
        private int nextSource;

        /// <summary>Creates the one audio host object; safe to call from any Awake.</summary>
        public static void EnsureExists()
        {
            if (instance != null)
            {
                return;
            }

            GameObject host = new GameObject("[Game Audio]");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<GameAudio>();
            instance.Initialize();
        }

        /// <summary>Plays one effect. Silently does nothing before the first EnsureExists.</summary>
        public static void Play(Sfx sfx)
        {
            if (instance == null)
            {
                return;
            }

            instance.PlayInternal((int)sfx);
        }

        private void Initialize()
        {
            clips = new AudioClip[8];
            // The wand rotates through a few soft pops so a 0.4 s fire rate never grates.
            shootClips = new[]
            {
                Resources.Load<AudioClip>("Audio/sfx_shoot_1"),
                Resources.Load<AudioClip>("Audio/sfx_shoot_2"),
                Resources.Load<AudioClip>("Audio/sfx_shoot_3")
            };
            clips[(int)Sfx.Hit] = Resources.Load<AudioClip>("Audio/sfx_hit");
            clips[(int)Sfx.EnemyDie] = Resources.Load<AudioClip>("Audio/sfx_enemy_die");
            clips[(int)Sfx.PlayerHurt] = Resources.Load<AudioClip>("Audio/sfx_player_hurt");
            clips[(int)Sfx.Coin] = Resources.Load<AudioClip>("Audio/sfx_coin");
            clips[(int)Sfx.Click] = Resources.Load<AudioClip>("Audio/sfx_click");
            clips[(int)Sfx.Slam] = Resources.Load<AudioClip>("Audio/sfx_slam");
            clips[(int)Sfx.Charge] = Resources.Load<AudioClip>("Audio/sfx_charge");

            // Per-effect minimum gap, in seconds.
            nextAllowed[(int)Sfx.Shoot] = 0.06f;
            nextAllowed[(int)Sfx.Hit] = 0.05f;
            nextAllowed[(int)Sfx.Coin] = 0.03f;

            sources = new AudioSource[SourceCount];
            for (int i = 0; i < SourceCount; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.volume = 1f;
                sources[i] = source;
            }

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = MusicVolume;
            musicSource.spatialBlend = 0f;
            musicSource.clip = Resources.Load<AudioClip>("Audio/music_loop");
            if (musicSource.clip != null)
            {
                musicSource.Play();
            }
        }

        private void PlayInternal(int index)
        {
            AudioClip clip = clips[index];
            if (index == (int)Sfx.Shoot && shootClips != null && shootClips.Length > 0)
            {
                clip = shootClips[Random.Range(0, shootClips.Length)];
            }

            if (clip == null)
            {
                return;
            }

            float gap = nextAllowed[index];
            if (gap > 0f)
            {
                float now = Time.unscaledTime;
                if (now < lastPlayed[index] + gap)
                {
                    return;
                }

                lastPlayed[index] = now;
            }

            AudioSource source = sources[nextSource];
            nextSource = (nextSource + 1) % sources.Length;
            source.PlayOneShot(clip, Gain[index]);
        }

        private readonly float[] lastPlayed = new float[8];
    }
}
