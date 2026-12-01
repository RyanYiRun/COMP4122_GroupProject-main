using COMP4122.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace COMP4122.Flow.EditorTools
{
    /// <summary>
    /// Editor-only: adds the run flow and UI prefabs to the open scene. Idempotent. A's
    /// "Build Prototype Scene" only rebuilds Player/Systems/Hud, so these roots survive it.
    /// </summary>
    public static class FlowSceneSetup
    {
        private const string MainMenuPrefabPath = "Assets/Prefabs/UI/MainMenu.prefab";
        private const string RouteMapPrefabPath = "Assets/Prefabs/UI/RouteMap.prefab";
        private const string ShopPrefabPath = "Assets/Prefabs/UI/Shop.prefab";
        private const string EvolutionPrefabPath = "Assets/Prefabs/UI/Evolution.prefab";

        [MenuItem("Tools/Flow/Add Run Flow To Scene")]
        public static void AddRunFlowToScene()
        {
            Scene scene = SceneManager.GetActiveScene();

            DestroyRoot(scene, "RunFlow");
            DestroyRoot(scene, "MainMenu");
            DestroyRoot(scene, "RouteMap");
            DestroyRoot(scene, "Shop");
            DestroyRoot(scene, "Evolution");

            InstantiateUi(scene, MainMenuPrefabPath, "MainMenu");
            InstantiateUi(scene, RouteMapPrefabPath, "RouteMap");
            InstantiateUi(scene, ShopPrefabPath, "Shop");
            InstantiateUi(scene, EvolutionPrefabPath, "Evolution");

            KeepSingleEventSystem(scene);

            GameObject flow = new GameObject("RunFlow", typeof(RunFlowController));
            SceneManager.MoveGameObjectToScene(flow, scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Flow] Run flow added to {scene.path}: MainMenu, RouteMap, RunFlow, Shop, Evolution.");
        }

        private static void InstantiateUi(Scene scene, string path, string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError($"[Flow] {path} not found; the run flow has no {name} panel.");
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = name;

            // C's prefabs ship with a preview harness that fakes data on Play; B supplies real data.
            foreach (UiPrefabPreviewHarness harness in instance.GetComponentsInChildren<UiPrefabPreviewHarness>(true))
            {
                SerializedObject serialized = new SerializedObject(harness);
                serialized.FindProperty("previewOnPlay").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Each UI prefab carries its own EventSystem; Unity needs exactly one, so the first
        // enabled one (normally the HUD's) stays and the others are disabled in the scene only.
        private static void KeepSingleEventSystem(Scene scene)
        {
            EventSystem keep = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (EventSystem eventSystem in root.GetComponentsInChildren<EventSystem>(true))
                {
                    if (keep == null && eventSystem.enabled)
                    {
                        keep = eventSystem;
                        continue;
                    }

                    eventSystem.enabled = false;
                    foreach (BaseInputModule module in eventSystem.GetComponents<BaseInputModule>())
                    {
                        module.enabled = false;
                    }
                }
            }

            if (keep == null)
            {
                GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                SceneManager.MoveGameObjectToScene(eventSystem, scene);
            }
        }

        private static void DestroyRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }
    }
}
