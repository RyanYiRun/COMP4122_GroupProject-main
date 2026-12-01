using UnityEngine;
using UnityEngine.EventSystems;

namespace COMP4122.Combat
{
    /// <summary>
    /// Guarantees a UI EventSystem exists so uGUI buttons (shop, evolution, map) receive
    /// clicks. The merged scene had none, which made every panel unclickable.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiEventSystemBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            if (FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
            Debug.Log("[UI] Created a missing EventSystem for uGUI input.");
        }
    }
}
