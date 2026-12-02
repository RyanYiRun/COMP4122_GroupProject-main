using COMP4122.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace COMP4122.UI
{
    public sealed class MainMenuPresenter : MonoBehaviour
    {
        [SerializeField] private Button startGameButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button settingsButton;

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

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(HandleSettingsClicked);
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

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveListener(HandleSettingsClicked);
            }
        }

        private void HandleSettingsClicked()
        {
            // RunFlowController adds the PauseMenu in its own Awake, so look it up on click.
            PauseMenu pauseMenu = runFlow != null ? runFlow.GetComponent<PauseMenu>() : null;
            if (pauseMenu == null)
            {
                Debug.LogError("MainMenuPresenter could not find the PauseMenu that owns the settings page.", this);
                return;
            }

            pauseMenu.OpenSettingsFromMenu();
        }

        private void HandleStartGameClicked()
        {
            COMP4122.Combat.GameAudio.Play(COMP4122.Combat.GameAudio.Sfx.Click);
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
