using COMP4122.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace COMP4122.UI
{
    public sealed class MainMenuPresenter : MonoBehaviour
    {
        [SerializeField] private Button startGameButton;
        [SerializeField] private Button quitButton;

        private RunFlowController runFlow;

        private void Awake()
        {
            runFlow = FindObjectOfType<RunFlowController>();

            if (startGameButton == null || quitButton == null)
            {
                Debug.LogError("MainMenuPresenter requires Start Game and Quit button references.", this);
            }

            if (runFlow == null)
            {
                Debug.LogError("MainMenuPresenter could not find a RunFlowController in the scene.", this);
            }
        }

        private void OnEnable()
        {
            if (startGameButton != null)
            {
                startGameButton.onClick.AddListener(HandleStartGameClicked);
            }

            if (quitButton != null)
            {
                quitButton.onClick.AddListener(HandleQuitClicked);
            }
        }

        private void OnDisable()
        {
            if (startGameButton != null)
            {
                startGameButton.onClick.RemoveListener(HandleStartGameClicked);
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveListener(HandleQuitClicked);
            }
        }

        private void HandleStartGameClicked()
        {
            if (runFlow == null)
            {
                Debug.LogError("MainMenuPresenter has no RunFlowController.", this);
                return;
            }

            startGameButton.interactable = false;
            if (runFlow.BeginRunFromMenu())
            {
                gameObject.SetActive(false);
                return;
            }

            startGameButton.interactable = true;
        }

        private void HandleQuitClicked()
        {
#if UNITY_EDITOR
            // Application.Quit is ignored in the editor; stop Play mode instead.
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
