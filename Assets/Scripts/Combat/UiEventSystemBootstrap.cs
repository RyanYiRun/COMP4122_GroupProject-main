using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace COMP4122.Combat
{
    /// <summary>
    /// Safety net for uGUI input. The scene setup tool creates one EventSystem; C's prefabs used
    /// to ship their own, which left the merged scene with several and no working pointer. This
    /// keeps the first valid EventSystem (creating one only when the scene has none) and re-enables
    /// raycasts on any button graphic that still has it switched off in its prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiEventSystemBootstrap : MonoBehaviour
    {
        private const string RuntimeName = "EventSystem (Runtime)";

        private void Awake()
        {
            EventSystem[] existing = FindObjectsOfType<EventSystem>(true);
            EventSystem keep = null;

            foreach (EventSystem eventSystem in existing)
            {
                if (eventSystem.gameObject.name == RuntimeName)
                {
                    continue;
                }

                if (keep == null && eventSystem.enabled && eventSystem.GetComponent<BaseInputModule>() != null)
                {
                    keep = eventSystem;
                    continue;
                }

                eventSystem.enabled = false;
                BaseInputModule[] modules = eventSystem.GetComponents<BaseInputModule>();
                foreach (BaseInputModule module in modules)
                {
                    module.enabled = false;
                }
            }

            if (existing.Length > 1)
            {
                Debug.Log($"[UI] Kept one of {existing.Length} EventSystem(s); disabled the duplicates.");
            }

            if (keep == null)
            {
                GameObject go = new GameObject(RuntimeName);
                go.AddComponent<EventSystem>();
                go.AddComponent<StandaloneInputModule>();
            }

            EnableButtonRaycasts();
        }

        /// <summary>
        /// C's prefabs were authored with m_RaycastTarget = 0 on every Graphic, so uGUI
        /// buttons never receive pointer events. Re-enable it on each button's target graphic.
        /// </summary>
        private static void EnableButtonRaycasts()
        {
            Button[] buttons = FindObjectsOfType<Button>(true);
            int fixedCount = 0;
            foreach (Button button in buttons)
            {
                if (button.targetGraphic != null && !button.targetGraphic.raycastTarget)
                {
                    button.targetGraphic.raycastTarget = true;
                    fixedCount++;
                }
            }

            if (fixedCount > 0)
            {
                Debug.Log($"[UI] Re-enabled raycastTarget on {fixedCount} button graphic(s).");
            }
        }
    }
}
