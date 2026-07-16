using BepInEx;
using BepInEx.Configuration;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace HexDevTools
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    public class Plugin : BaseUnityPlugin
    {
        private const string PluginGuid = "hex.devtools";
        private const string PluginName = "HexDevTools";
        private const string PluginVersion = "1.2.0";

        private ConfigEntry<KeyboardShortcut> _toggleKey;

        private bool _uiVisible;
        private bool _devCommandsEnabled;
        private GameObject _uiRoot;
        private GameObject _clickOutsideBackground;
        private GameObject _mainPanel;
        private GameObject _devCommandPanel;
        private GameObject _devCommandButtonArea;
        private GameObject _spawnPanel;
        private Button _enableDevCommandsButton;

        internal static Plugin Instance { get; private set; }

        private void Awake()
        {
            Instance = this;

            _toggleKey = Config.Bind(
                "General",
                "ToggleKey",
                new KeyboardShortcut(KeyCode.F8),
                "Toggle Dev Tools UI");

            _toggleKey.SettingChanged += (_, __) =>
            {
                Jotunn.Logger.LogInfo("Toggle key changed to: " + _toggleKey.Value);
            };

            GUIManager.OnCustomGUIAvailable += OnCustomGUIAvailable;

            Jotunn.Logger.LogInfo(PluginName + " loaded.");
        }

        private void Update()
        {
            if (_toggleKey != null && _toggleKey.Value.IsDown())
            {
                SetPanelVisible(!_uiVisible);
                return;
            }

            if (_uiVisible && UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            {
                SetPanelVisible(false);
            }
        }

        private void OnDestroy()
        {
            GUIManager.OnCustomGUIAvailable -= OnCustomGUIAvailable;
            GUIManager.BlockInput(false);

            Instance = null;
        }

        private void OnCustomGUIAvailable()
        {
            CreateUiRoot();
            CreateClickOutsideBackground();
            CreateMainPanel();
            CreateHeader();
            CreateEnableDevCommandsButton();
            CreateDevCommandPanel();
            CreateSpawnPanel();
            CreateCloseButton();

            ResetDevCommandUiState();

            _uiVisible = false;
            _uiRoot.SetActive(false);
        }

        private void CreateUiRoot()
        {
            _uiRoot = new GameObject("HexDevToolsRoot");
            _uiRoot.transform.SetParent(GUIManager.CustomGUIFront.transform, false);

            RectTransform rectTransform = _uiRoot.AddComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private void CreateClickOutsideBackground()
        {
            _clickOutsideBackground = new GameObject("ClickOutsideBackground");
            _clickOutsideBackground.transform.SetParent(_uiRoot.transform, false);

            RectTransform rectTransform = _clickOutsideBackground.AddComponent<RectTransform>();

            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            Image image = _clickOutsideBackground.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.001f);
            image.raycastTarget = true;

            Button button = _clickOutsideBackground.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => SetPanelVisible(false));
        }

        private void CreateMainPanel()
        {
            _mainPanel = GUIManager.Instance.CreateWoodpanel(
                parent: _uiRoot.transform,
                anchorMin: new Vector2(0.5f, 0.5f),
                anchorMax: new Vector2(0.5f, 0.5f),
                position: Vector2.zero,
                width: 430f,
                height: 620f,
                draggable: true);

            _mainPanel.transform.SetAsLastSibling();
        }

        private void CreateHeader()
        {
            GUIManager.Instance.CreateText(
                text: Constants.HexDevToolsGuiText.Title,
                parent: _mainPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -45f),
                font: GUIManager.Instance.AveriaSerifBold,
                fontSize: 30,
                color: GUIManager.Instance.ValheimOrange,
                outline: true,
                outlineColor: Color.black,
                width: 300f,
                height: 40f,
                addContentSizeFitter: false);
        }

        private void CreateEnableDevCommandsButton()
        {
            GameObject buttonObject = GUIManager.Instance.CreateButton(
                text: Constants.HexDevToolsGuiText.EnableDevCommands,
                parent: _mainPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -95f),
                width: 180f,
                height: 30f);

            Button button = buttonObject.GetComponent<Button>();
            _enableDevCommandsButton = button;

            button.onClick.AddListener(() =>
            {
                if (_devCommandsEnabled)
                {
                    return;
                }

                RunConsoleCommand(Constants.DevCommands.EnableDevCommands);
                RunConsoleCommand(Constants.DevCommands.EnableDebugMode);

                _devCommandsEnabled = true;
                button.interactable = false;

                ShowHudMessage("Devcommands enabled.");

                _devCommandPanel.SetActive(true);
                _spawnPanel.SetActive(true);
            });
        }

        private void CreateDevCommandPanel()
        {
            _devCommandPanel = GUIManager.Instance.CreateWoodpanel(
                parent: _mainPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -260f),
                width: 330f,
                height: 290f,
                draggable: false);

            GUIManager.Instance.CreateText(
                text: Constants.HexDevToolsGuiText.DevCommands,
                parent: _devCommandPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -25f),
                font: GUIManager.Instance.AveriaSerifBold,
                fontSize: 16,
                color: GUIManager.Instance.ValheimOrange,
                outline: true,
                outlineColor: Color.black,
                width: 200f,
                height: 30f,
                addContentSizeFitter: false);

            CreateDevCommandButtonArea();

            CreateDevCommandButton(Constants.HexDevToolsGuiText.NoBuildCost, Constants.DevCommands.NoBuildCost);
            CreateDevCommandButton(Constants.HexDevToolsGuiText.Fly, Constants.DevCommands.Fly);
            CreateDevCommandButton(Constants.HexDevToolsGuiText.FreeFly, Constants.DevCommands.FreeFly);
            CreateDevCommandButton(Constants.HexDevToolsGuiText.God, Constants.DevCommands.God);
            CreateDevCommandButton(Constants.HexDevToolsGuiText.DayTime, Constants.DevCommands.DayTime);
            CreateDevCommandButton(Constants.HexDevToolsGuiText.NightTime, Constants.DevCommands.NightTime);
            CreateDevCommandButton(Constants.HexDevToolsGuiText.ResetTimeOfDayToDefault, Constants.DevCommands.ResetTimeOfDayToDefault);
        }

        private void CreateDevCommandButtonArea()
        {
            _devCommandButtonArea = new GameObject("HexDevToolsDevCommandButtonArea");
            _devCommandButtonArea.transform.SetParent(_devCommandPanel.transform, false);

            RectTransform rectTransform = _devCommandButtonArea.AddComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.5f, 1f);
            rectTransform.anchorMax = new Vector2(0.5f, 1f);
            rectTransform.anchoredPosition = new Vector2(0f, -150f);
            rectTransform.sizeDelta = new Vector2(260f, 220f);

            VerticalLayoutGroup layout = _devCommandButtonArea.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 6f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private void CreateDevCommandButton(string text, string command)
        {
            GameObject buttonObject = GUIManager.Instance.CreateButton(
                text: text,
                parent: _devCommandButtonArea.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: Vector2.zero,
                width: 180f,
                height: 28f);

            Button button = buttonObject.GetComponent<Button>();
            button.onClick.AddListener(() =>
            {
                RunConsoleCommand(command);
            });
        }

        private void CreateSpawnPanel()
        {
            _spawnPanel = GUIManager.Instance.CreateWoodpanel(
                parent: _mainPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -510f),
                width: 330f,
                height: 115f,
                draggable: false);

            GUIManager.Instance.CreateText(
                text: Constants.HexDevToolsGuiText.Spawn,
                parent: _spawnPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -25f),
                font: GUIManager.Instance.AveriaSerifBold,
                fontSize: 16,
                color: GUIManager.Instance.ValheimOrange,
                outline: true,
                outlineColor: Color.black,
                width: 200f,
                height: 25f,
                addContentSizeFitter: false);

            GameObject inputObject = GUIManager.Instance.CreateInputField(
                parent: _spawnPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(-45f, -70f),
                contentType: InputField.ContentType.Standard,
                placeholderText: Constants.HexDevToolsGuiText.SpawnPlaceholder,
                fontSize: 14,
                width: 200f,
                height: 30f);

            InputField inputField = inputObject.GetComponent<InputField>();

            GameObject buttonObject = GUIManager.Instance.CreateButton(
                text: Constants.HexDevToolsGuiText.Spawn,
                parent: _spawnPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(105f, -70f),
                width: 80f,
                height: 30f);

            Button button = buttonObject.GetComponent<Button>();
            button.onClick.AddListener(() =>
            {
                ExecuteSpawnInput(inputField);
            });
        }

        private void CreateCloseButton()
        {
            GameObject buttonObject = GUIManager.Instance.CreateButton(
                text: Constants.HexDevToolsGuiText.Close,
                parent: _mainPanel.transform,
                anchorMin: new Vector2(0.5f, 0f),
                anchorMax: new Vector2(0.5f, 0f),
                position: new Vector2(0f, 35f),
                width: 140f,
                height: 30f);

            Button button = buttonObject.GetComponent<Button>();

            button.onClick.AddListener(() =>
            {
                SetPanelVisible(false);
                Jotunn.Logger.LogInfo("Dev panel closed via button.");
            });
        }

        private void ResetDevCommandUiState()
        {
            if (_enableDevCommandsButton != null)
            {
                _enableDevCommandsButton.interactable = !_devCommandsEnabled;
            }

            bool showDevCommandPanels = _devCommandsEnabled;

            if (_devCommandPanel != null)
            {
                _devCommandPanel.SetActive(showDevCommandPanels);
            }

            if (_spawnPanel != null)
            {
                _spawnPanel.SetActive(showDevCommandPanels);
            }
        }

        private void SetPanelVisible(bool visible)
        {
            _uiVisible = visible;

            if (_uiRoot != null)
            {
                _uiRoot.SetActive(visible);
                GUIManager.BlockInput(visible);
            }
        }

        private static void ExecuteSpawnInput(InputField spawnInput)
        {
            if (spawnInput == null)
            {
                Jotunn.Logger.LogWarning("Spawn input field is null.");
                return;
            }

            string value = spawnInput.text;

            if (string.IsNullOrEmpty(value))
            {
                ShowHudMessage("Enter a prefab name and optional spawn arguments.");
                return;
            }

            value = value.Trim();

            if (string.IsNullOrEmpty(value))
            {
                ShowHudMessage("Enter a prefab name and optional spawn arguments.");
                return;
            }

            string command = Constants.DevCommands.Spawn + " " + value;

            RunConsoleCommand(command);
        }

        private static void ShowHudMessage(string message)
        {
            if (Player.m_localPlayer == null)
            {
                Jotunn.Logger.LogWarning("Player.m_localPlayer is null. Could not show HUD message: " + message);
                return;
            }

            Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, message);
        }

        private static void RunConsoleCommand(string command)
        {
            if (Console.instance == null)
            {
                Jotunn.Logger.LogWarning("Console.instance is null. Could not run command: " + command);
                return;
            }

            Console.instance.TryRunCommand(command);
            Jotunn.Logger.LogInfo("Ran command: " + command);
        }
    }
}