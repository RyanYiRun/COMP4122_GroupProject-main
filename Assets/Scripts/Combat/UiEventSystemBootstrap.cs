using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace COMP4122.Combat
{
    /// <summary>
    /// The three UI prefabs (Hud, Shop, Evolution) each ship their own EventSystem, so the
    /// merged scene ended up with three of them and uGUI input stopped working. This keeps
    /// exactly one runtime EventSystem and disables the prefab ones (components only, so the
    /// panels themselves stay visible).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiEventSystemBootstrap : MonoBehaviour
    {
        private const string RuntimeName = "EventSystem (Runtime)";

        private void Awake()
        {
            EventSystem[] existing = FindObjectsOfType<EventSystem>(true);
            List<EventSystem> duplicates = new List<EventSystem>();

            foreach (EventSystem eventSystem in existing)
            {
                if (eventSystem.gameObject.name == RuntimeName)
                {
                    duplicates.Add(eventSystem);
                    continue;
                }

                eventSystem.enabled = false;
                BaseInputModule[] modules = eventSystem.GetComponents<BaseInputModule>();
                foreach (BaseInputModule module in modules)
                {
                    module.enabled = false;
                }

                duplicates.Add(eventSystem);
            }

            if (existing.Length > 0)
            {
                Debug.Log($"[UI] Disabled {existing.Length} prefab EventSystem(s); keeping one runtime EventSystem.");
            }

            GameObject go = new GameObject(RuntimeName);
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();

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
