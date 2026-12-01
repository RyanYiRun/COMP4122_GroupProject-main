using System.Collections.Generic;
using COMP4122.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace COMP4122.Flow
{
    /// <summary>
    /// Esc pause menu: Resume, Settings, Restart Run, Quit, plus a run-stats column.
    /// Built in code on its own overlay canvas (sorted above the HUD, shop and evolution
    /// panels) so it needs no prefab and survives the scene setup tool. Added by RunFlowController.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenu : MonoBehaviour
    {
        private static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.65f);
        private static readonly Color PanelColor = new Color32(30, 34, 48, 255);
        private static readonly Color ButtonColor = new Color32(52, 60, 82, 255);
        private static readonly Color DangerColor = new Color32(120, 36, 36, 255);
        private static readonly Color AccentColor = new Color32(240, 192, 96, 255);
        private static readonly Color TextColor = new Color32(235, 235, 240, 255);

        private RunFlowController flow;
        private CoinWallet wallet;
        private PlayerHealth health;
        private PlayerController controller;
        private AutoWeapon weapon;

        private GameObject root;
        private GameObject mainPage;
        private GameObject settingsPage;
        private TMP_Text title;
        private TMP_Text statsText;
        private TMP_Text volumeLabel;
        private TMP_Text fullscreenLabel;
        private TMP_Text resetLabel;
        private Slider volumeSlider;
        private TMP_Dropdown resolutionDropdown;
        private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        private bool fullscreen;
        private bool resetArmed;
        private bool fromMainMenu;

        public bool IsOpen => root != null && root.activeSelf;

        private void Awake()
        {
            flow = GetComponent<RunFlowController>();
            wallet = FindObjectOfType<CoinWallet>();
            health = FindObjectOfType<PlayerHealth>();
            controller = FindObjectOfType<PlayerController>();
            weapon = FindObjectOfType<AutoWeapon>();
            Build();
            root.SetActive(false);
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape) || flow == null)
            {
                return;
            }

            if (!IsOpen)
            {
                Open();
            }
            else if (settingsPage.activeSelf)
            {
                ShowMain();
            }
            else
            {
                Close();
            }
        }

        private void Open()
        {
            if (!flow.SetPaused(true))
            {
                return;
            }

            root.SetActive(true);
            ShowMain();
        }

        /// <summary>Opens only the settings page, from the main menu; Back or Esc closes it.</summary>
        public void OpenSettingsFromMenu()
        {
            fromMainMenu = true;
            root.SetActive(true);
            ShowSettings();
        }

        private void Close()
        {
            root.SetActive(false);
            flow.SetPaused(false);
        }

        private void ShowMain()
        {
            settingsPage.SetActive(false);
            if (fromMainMenu)
            {
                // No run is paused here, so just close back to the main menu.
                fromMainMenu = false;
                root.SetActive(false);
                return;
            }

            title.text = "PAUSED";

            mainPage.SetActive(true);
            statsText.text = BuildStats();
        }

        private void ShowSettings()
        {
            mainPage.SetActive(false);
            settingsPage.SetActive(true);
            title.text = fromMainMenu ? "SETTINGS" : "PAUSED";
            resetArmed = false;
            resetLabel.text = "Reset Progress";
            volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
            UpdateVolumeLabel(GameSettings.Volume);
            fullscreen = GameSettings.Fullscreen;
            fullscreenLabel.text = fullscreen ? "Fullscreen: On" : "Fullscreen: Off";
            FillResolutions();
        }

        private void Restart()
        {
            root.SetActive(false);
            flow.RestartRun();
        }

        private void Quit()
        {
            root.SetActive(false);
            flow.AbandonRun();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ToggleFullscreen()
        {
            fullscreen = !fullscreen;
            GameSettings.SetFullscreen(fullscreen);
            fullscreenLabel.text = fullscreen ? "Fullscreen: On" : "Fullscreen: Off";
        }

        private void HandleReset()
        {
            if (!resetArmed)
            {
                resetArmed = true;
                resetLabel.text = "Click again to erase all progress";
                return;
            }

            flow.ResetMetaProgress();
            resetArmed = false;
            resetLabel.text = "Progress reset";
        }

        private void UpdateVolumeLabel(float volume)
        {
            volumeLabel.text = $"Volume: {Mathf.RoundToInt(volume * 100f)}%";
        }

        private void FillResolutions()
        {
            resolutions.Clear();
            foreach (Resolution r in Screen.resolutions)
            {
                Vector2Int size = new Vector2Int(r.width, r.height);
                if (!resolutions.Contains(size))
                {
                    resolutions.Add(size);
                }
            }

            Vector2Int current = GameSettings.Resolution;
            if (!resolutions.Contains(current))
            {
                resolutions.Add(current);
            }

            resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));

            List<string> labels = new List<string>(resolutions.Count);
            foreach (Vector2Int size in resolutions)
            {
                labels.Add($"{size.x} x {size.y}");
            }

            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(labels);
            resolutionDropdown.SetValueWithoutNotify(resolutions.IndexOf(current));
        }

        private string BuildStats()
        {
            EvolutionDef evolution = FlowContent.FindEvolution(flow.CurrentEvolutionId);
            string row = flow.CurrentRow > 0 ? $"{flow.CurrentRow} / {flow.TotalRows}" : "choosing route";
            string text =
                $"<color=#F0C060>RUN</color>\n" +
                $"Act {flow.Act} / {flow.TotalActs}   Row {row}\n" +
                $"Nodes cleared: {flow.NodesCleared}\n" +
                $"Gold: {(wallet != null ? wallet.Coins : 0)}\n" +
                $"Evolution: {(evolution != null ? evolution.Title : flow.CurrentEvolutionId)}\n\n" +
                $"<color=#F0C060>STATS</color>\n";

            if (health != null)
            {
                text += $"Health: {Mathf.CeilToInt(health.CurrentHealth)} / {Mathf.CeilToInt(health.MaximumHealth)}\n" +
                        $"Damage taken: {Mathf.RoundToInt(health.DamageTakenMultiplier * 100f)}%\n";
            }

            if (weapon != null)
            {
                text += $"Damage: {weapon.Damage:0.#}   Bolts: {weapon.ProjectilesPerShot}\n" +
                        $"Fire rate: {1f / weapon.FireInterval:0.#} / s   Range: {weapon.Range:0.#}\n";
            }

            if (controller != null)
            {
                text += $"Move speed: {controller.MoveSpeed:0.#}\n";
            }

            return text;
        }

        // ---- UI construction ----

        private void Build()
        {
            root = new GameObject("Pause Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Full-screen backdrop also swallows clicks meant for the panels underneath.
            Stretch(NewImage("Backdrop", root.transform, BackdropColor));
            RectTransform panel = NewImage("Panel", root.transform, PanelColor);
            Place(panel, Vector2.zero, new Vector2(960f, 600f));

            title = NewText("Title", panel, "PAUSED", 46f, AccentColor, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0f, 250f), new Vector2(900f, 60f));

            mainPage = NewPage("Main", panel);
            float y = 150f;
            NewButton(mainPage.transform, "Resume", new Vector2(-230f, y), ButtonColor, Close);
            NewButton(mainPage.transform, "Settings", new Vector2(-230f, y -= 90f), ButtonColor, ShowSettings);
            NewButton(mainPage.transform, "Restart Run", new Vector2(-230f, y -= 90f), ButtonColor, Restart);
            NewButton(mainPage.transform, "Quit Game", new Vector2(-230f, y -= 90f), DangerColor, Quit);
            TMP_Text hint = NewText("Hint", mainPage.transform, "Restart and quit end this run as a loss.", 20f,
                new Color(1f, 1f, 1f, 0.5f), TextAlignmentOptions.Center);
            Place(hint.rectTransform, new Vector2(-230f, y - 70f), new Vector2(400f, 30f));

            statsText = NewText("Stats", mainPage.transform, string.Empty, 26f, TextColor, TextAlignmentOptions.TopLeft);
            Place(statsText.rectTransform, new Vector2(240f, -10f), new Vector2(420f, 440f));

            settingsPage = NewPage("Settings", panel);
            y = 160f;
            volumeLabel = NewText("Volume Label", settingsPage.transform, string.Empty, 26f, TextColor, TextAlignmentOptions.Left);
            Place(volumeLabel.rectTransform, new Vector2(-170f, y), new Vector2(300f, 40f));
            volumeSlider = NewSlider(settingsPage.transform, new Vector2(170f, y));
            volumeSlider.onValueChanged.AddListener(value =>
            {
                GameSettings.SetVolume(value);
                UpdateVolumeLabel(value);
            });

            fullscreenLabel = NewButton(settingsPage.transform, string.Empty, new Vector2(0f, y -= 85f), ButtonColor, ToggleFullscreen);

            TMP_Text resolutionLabel = NewText("Resolution Label", settingsPage.transform, "Resolution", 26f, TextColor, TextAlignmentOptions.Left);
            Place(resolutionLabel.rectTransform, new Vector2(-170f, y -= 85f), new Vector2(300f, 40f));
            resolutionDropdown = NewDropdown(settingsPage.transform, new Vector2(170f, y));
            resolutionDropdown.onValueChanged.AddListener(index =>
            {
                if (index >= 0 && index < resolutions.Count)
                {
                    GameSettings.SetResolution(resolutions[index].x, resolutions[index].y);
                }
            });

            resetLabel = NewButton(settingsPage.transform, string.Empty, new Vector2(0f, y -= 95f), DangerColor, HandleReset);
            NewButton(settingsPage.transform, "Back", new Vector2(0f, y - 110f), ButtonColor, ShowMain);
            settingsPage.SetActive(false);
        }

        private static GameObject NewPage(string name, Transform parent)
        {
            GameObject page = new GameObject(name, typeof(RectTransform));
            page.transform.SetParent(parent, false);
            Stretch((RectTransform)page.transform);
            return page;
        }

        private static RectTransform NewImage(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        private static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>Creates a 400x64 button and returns its label so callers can change the text.</summary>
        private static TMP_Text NewButton(Transform parent, string text, Vector2 position, Color color, UnityAction onClick)
        {
            // White image tinted by the button's ColorBlock, so hover and press states show.
            RectTransform rect = NewImage(text + " Button", parent, Color.white);
            Place(rect, position, new Vector2(400f, 64f));
            Button button = rect.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.selectedColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.25f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.25f);
            button.colors = colors;
            button.onClick.AddListener(onClick);

            TMP_Text label = NewText("Label", rect, text, 28f, TextColor, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            return label;
        }

        private static Slider NewSlider(Transform parent, Vector2 position)
        {
            GameObject go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, position, new Vector2(320f, 28f));
            foreach (Image image in go.GetComponentsInChildren<Image>(true))
            {
                image.color = image.name == "Background" ? ButtonColor : image.name == "Fill" ? AccentColor : TextColor;
            }

            Slider slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        private static TMP_Dropdown NewDropdown(Transform parent, Vector2 position)
        {
            GameObject go = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, position, new Vector2(320f, 44f));
            TMP_Dropdown dropdown = go.GetComponent<TMP_Dropdown>();
            dropdown.captionText.fontSize = 24f;
            dropdown.itemText.fontSize = 22f;
            dropdown.captionText.color = TextColor;
            dropdown.itemText.color = TextColor;

            // TMP's default dropdown is white with grey text; recolour it to match the panel.
            foreach (Image image in go.GetComponentsInChildren<Image>(true))
            {
                switch (image.name)
                {
                    case "Arrow":
                    case "Item Checkmark":
                        image.color = AccentColor;
                        break;
                    case "Template":
                        image.color = PanelColor;
                        break;
                    case "Handle":
                        image.color = TextColor;
                        break;
                    default:
                        image.color = ButtonColor;
                        break;
                }
            }

            ((RectTransform)dropdown.template).sizeDelta = new Vector2(0f, 260f);

            // Default rows are 20px, too short for 22pt text at the 1080p reference size.
            RectTransform item = (RectTransform)dropdown.itemText.transform.parent;
            item.sizeDelta = new Vector2(item.sizeDelta.x, 40f);
            return dropdown;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
