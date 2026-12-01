using System.IO;
using COMP4122.Combat;
using COMP4122.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace COMP4122.Combat.EditorTools
{
    /// <summary>
    /// Builds the playable prototype: placeholder sprites, the four gameplay prefabs and
    /// the main scene (camera, player, systems, HUD). Editor-only, safe to re-run.
    /// </summary>
    internal static class CombatSceneSetup
    {
        private const string SpriteFolder = "Assets/Sprites/Combat";
        private const string PrefabFolder = "Assets/Prefabs/Combat";
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        private static readonly Vector2 PlayfieldHalfExtents = new Vector2(9.6f, 5.4f);

        [MenuItem("Tools/Combat/Build Prototype Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Combat] Stop Play mode before building the prototype scene.");
                return;
            }

            EnsureFolder("Assets", "Sprites");
            EnsureFolder("Assets/Sprites", "Combat");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Combat");

            Sprite playerSprite = EnsureSprite(SpriteFolder + "/PlayerSquare.png", 64,
                new Color32(79, 168, 255, 255), new Color32(30, 111, 184, 255));
            Sprite enemySprite = EnsureSprite(SpriteFolder + "/EnemyWhiteSquare.png", 64,
                new Color32(255, 255, 255, 255), new Color32(186, 186, 186, 255));
            Sprite projectileSprite = EnsureSprite(SpriteFolder + "/ProjectileSquare.png", 32,
                new Color32(255, 224, 102, 255), new Color32(184, 160, 46, 255));
            Sprite coinSprite = EnsureSprite(SpriteFolder + "/CoinSquare.png", 32,
                new Color32(255, 212, 71, 255), new Color32(184, 142, 30, 255));

            GameObject projectilePrefab = EnsurePrefab(PrefabFolder + "/Projectile.prefab",
                () => BuildProjectile(projectileSprite));
            GameObject coinPrefab = EnsurePrefab(PrefabFolder + "/Coin.prefab",
                () => BuildCoin(coinSprite));
            GameObject enemyPrefab = EnsurePrefab(PrefabFolder + "/Enemy.prefab",
                () => BuildEnemy(enemySprite));
            GameObject playerPrefab = EnsurePrefab(PrefabFolder + "/Player.prefab",
                () => BuildPlayer(playerSprite, projectilePrefab));

            BuildScene(playerPrefab, enemyPrefab, coinPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Combat] Prototype scene built: camera, player, systems, HUD.");
        }

        private static void BuildScene(GameObject playerPrefab, GameObject enemyPrefab, GameObject coinPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Camera camera = ConfigureCamera(scene);

            DestroyRoot(scene, "Player");
            DestroyRoot(scene, "Systems");
            DestroyRoot(scene, "Hud");

            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.name = "Player";
            player.transform.position = Vector3.zero;

            PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
            PlayerController playerController = player.GetComponent<PlayerController>();

            GameObject systems = new GameObject("Systems");
            CoinWallet wallet = systems.AddComponent<CoinWallet>();
            WaveDirector waves = systems.AddComponent<WaveDirector>();
            RunHudSource hudSource = systems.AddComponent<RunHudSource>();
            systems.AddComponent<EnemySeparation>();
            systems.AddComponent<UiEventSystemBootstrap>();
            RunDeathHandler deathHandler = systems.AddComponent<RunDeathHandler>();
            SetReference(deathHandler, "playerHealth", playerHealth);
            SetReference(deathHandler, "playerController", playerController);

            SetReference(waves, "enemyPrefab", enemyPrefab);
            SetReference(waves, "coinPrefab", coinPrefab);
            SetReference(waves, "playerHealth", playerHealth);
            SetReference(waves, "wallet", wallet);
            SetVector2(waves, "playfieldHalfExtents", PlayfieldHalfExtents);

            SetReference(hudSource, "playerHealth", playerHealth);
            SetReference(hudSource, "wallet", wallet);
            SetReference(hudSource, "waveDirector", waves);

            SetEnemyTypes(waves);

            if (playerController != null)
            {
                SetVector2(playerController, "playfieldHalfExtents", PlayfieldHalfExtents);
            }

            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Hud.prefab");
            if (hudPrefab != null)
            {
                GameObject hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
                hud.name = "Hud";

                UiPrefabPreviewHarness harness = hud.GetComponentInChildren<UiPrefabPreviewHarness>(true);
                if (harness != null)
                {
                    SetBool(harness, "previewOnPlay", false);
                }

                HudPresenter presenter = hud.GetComponentInChildren<HudPresenter>(true);
                if (presenter != null)
                {
                    HudBinder binder = hud.AddComponent<HudBinder>();
                    SetReference(binder, "presenter", presenter);
                }

                TMP_Text waveValue = FindChildText(hud, "Wave Value");
                if (waveValue != null)
                {
                    waveValue.enableAutoSizing = true;
                    waveValue.fontSizeMin = 8f;
                }
            }
            else
            {
                Debug.LogWarning("[Combat] Hud.prefab was not found; the scene has no HUD.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EnsureInBuildSettings();
            Debug.Log($"[Combat] Scene saved: {scene.path}, camera ortho={camera.orthographicSize}.");
        }

        private static void SetEnemyTypes(WaveDirector waves)
        {
            SerializedObject serialized = new SerializedObject(waves);
            SerializedProperty array = serialized.FindProperty("enemyTypes");
            if (array == null)
            {
                return;
            }

            array.arraySize = 3;

            SetEnemyType(array.GetArrayElementAtIndex(0), "grunt", 3f, 2.4f, 5f, 0.8f, 0.3f, 0.6f,
                new Color32(232, 93, 93, 255), 1, 1, 1f);
            SetEnemyType(array.GetArrayElementAtIndex(1), "runner", 1f, 3.8f, 3f, 0.7f, 0.24f, 0.45f,
                new Color32(242, 169, 59, 255), 1, 1, 0.7f);
            SetEnemyType(array.GetArrayElementAtIndex(2), "brute", 8f, 1.5f, 9f, 1.1f, 0.45f, 1f,
                new Color32(162, 75, 201, 255), 3, 2, 0.35f);

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnemyType(SerializedProperty element, string id, float health, float speed,
            float contactDamage, float attackInterval, float radius, float scale, Color tint, int coinReward,
            int minWave, float spawnWeight)
        {
            element.FindPropertyRelative("id").stringValue = id;
            element.FindPropertyRelative("maxHealth").floatValue = health;
            element.FindPropertyRelative("moveSpeed").floatValue = speed;
            element.FindPropertyRelative("contactDamage").floatValue = contactDamage;
            element.FindPropertyRelative("contactRange").floatValue = Mathf.Max(0.75f, radius + 0.45f);
            element.FindPropertyRelative("attackInterval").floatValue = attackInterval;
            element.FindPropertyRelative("knockbackResistance").floatValue = 0f;
            element.FindPropertyRelative("knockbackDamping").floatValue = 14f;
            element.FindPropertyRelative("coinReward").intValue = coinReward;
            element.FindPropertyRelative("bodyRadius").floatValue = radius;
            element.FindPropertyRelative("visualScale").floatValue = scale;
            element.FindPropertyRelative("tint").colorValue = tint;
            element.FindPropertyRelative("minWave").intValue = minWave;
            element.FindPropertyRelative("spawnWeight").floatValue = spawnWeight;
        }

        private static Camera ConfigureCamera(Scene scene)
        {
            GameObject cameraObject = FindRoot(scene, "Main Camera");
            if (cameraObject == null)
            {
                cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                cameraObject.AddComponent<AudioListener>();
            }

            Camera camera = cameraObject.GetComponent<Camera>();
            if (camera == null)
            {
                camera = cameraObject.AddComponent<Camera>();
            }

            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.065f, 0.09f, 1f);
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 100f;

            return camera;
        }

        private static GameObject BuildPlayer(Sprite sprite, GameObject projectilePrefab)
        {
            GameObject root = new GameObject("Player");
            root.transform.localScale = new Vector3(0.8f, 0.8f, 1f);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 10;

            PlayerController controller = root.AddComponent<PlayerController>();
            SetFloat(controller, "moveSpeed", 6f);
            SetVector2(controller, "playfieldHalfExtents", PlayfieldHalfExtents);
            SetFloat(controller, "bodyHalfExtent", 0.4f);

            PlayerHealth health = root.AddComponent<PlayerHealth>();
            SetFloat(health, "maximumHealth", 100f);
            SetFloat(health, "invulnerabilityDuration", 0.5f);

            AutoWeapon weapon = root.AddComponent<AutoWeapon>();
            SetReference(weapon, "projectilePrefab", projectilePrefab);
            SetFloat(weapon, "range", 9f);
            SetFloat(weapon, "fireInterval", 0.35f);
            SetFloat(weapon, "projectileSpeed", 15f);
            SetFloat(weapon, "damage", 2f);
            SetFloat(weapon, "knockback", 4f);

            return root;
        }

        private static GameObject BuildEnemy(Sprite sprite)
        {
            GameObject root = new GameObject("Enemy");
            root.transform.localScale = new Vector3(0.6f, 0.6f, 1f);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 5;

            Enemy enemy = root.AddComponent<Enemy>();
            SetReference(enemy, "bodyRenderer", renderer);
            SetFloat(enemy, "defaultStats.maxHealth", 3f);
            SetFloat(enemy, "defaultStats.moveSpeed", 2.4f);
            SetFloat(enemy, "defaultStats.contactDamage", 6f);
            SetFloat(enemy, "defaultStats.contactRange", 0.75f);
            SetFloat(enemy, "defaultStats.attackInterval", 0.8f);
            SetFloat(enemy, "defaultStats.knockbackDamping", 14f);
            SetInt(enemy, "defaultStats.coinReward", 1);

            return root;
        }

        private static GameObject BuildProjectile(Sprite sprite)
        {
            GameObject root = new GameObject("Projectile");
            root.transform.localScale = new Vector3(0.18f, 0.18f, 1f);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 20;

            Projectile projectile = root.AddComponent<Projectile>();
            SetFloat(projectile, "hitRadius", 0.18f);

            return root;
        }

        private static GameObject BuildCoin(Sprite sprite)
        {
            GameObject root = new GameObject("Coin");
            root.transform.localScale = new Vector3(0.25f, 0.25f, 1f);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 15;

            Coin coin = root.AddComponent<Coin>();
            SetFloat(coin, "magnetRange", 2.4f);
            SetFloat(coin, "pickupRange", 0.4f);
            SetFloat(coin, "moveSpeed", 9f);
            SetFloat(coin, "lifetime", 60f);

            return root;
        }

        private static TMP_Text FindChildText(GameObject root, string childName)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == childName)
                {
                    return child.GetComponent<TMP_Text>();
                }
            }

            return null;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static Sprite EnsureSprite(string path, int size, Color32 fill, Color32 border)
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
            {
                return existing;
            }

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            int borderWidth = Mathf.Max(2, size / 16);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool edge = x < borderWidth || y < borderWidth ||
                                x >= size - borderWidth || y >= size - borderWidth;
                    pixels[(y * size) + x] = edge ? border : fill;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = size;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject EnsurePrefab(string path, System.Func<GameObject> build)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            GameObject root = build();
            try
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static void DestroyRoot(Scene scene, string name)
        {
            GameObject root = FindRoot(scene, name);
            if (root != null)
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
        }

        private static void EnsureInBuildSettings()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == ScenePath)
                {
                    return;
                }
            }

            EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[scenes.Length + 1];
            scenes.CopyTo(updated, 0);
            updated[updated.Length - 1] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = updated;
        }

        private static SerializedProperty Find(Object target, string path)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property == null)
            {
                Debug.LogWarning($"[Combat] Serialized field '{path}' was not found on {target.GetType().Name}.");
            }

            return property;
        }

        private static void SetReference(Object target, string path, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null)
            {
                property.objectReferenceValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetFloat(Object target, string path, float value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null)
            {
                property.floatValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetInt(Object target, string path, int value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null)
            {
                property.intValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetBool(Object target, string path, bool value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null)
            {
                property.boolValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetVector2(Object target, string path, Vector2 value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null)
            {
                property.vector2Value = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
