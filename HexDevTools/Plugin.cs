using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Managers;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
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
        private const string PluginVersion = "1.3.2";

        private static readonly FieldInfo CheatEnabledField = AccessTools.Field(typeof(Terminal), "m_cheat");

        private readonly PrefabSearchService _prefabSearchService = new PrefabSearchService();

        private ConfigEntry<KeyboardShortcut> _toggleKey;

        private bool _uiVisible;
        private bool _devCommandsEnabled;

        private Coroutine _devCommandsCoroutine;

        private GameObject _uiRoot;
        private GameObject _clickOutsideBackground;
        private GameObject _mainPanel;
        private GameObject _devCommandPanel;
        private GameObject _devCommandButtonArea;
        private GameObject _spawnPanel;

        private Button _enableDevCommandsButton;
        private InputField _spawnInputField;
        private Text _spawnSuggestionsText;

        private List<string> _spawnMatches = new List<string>();
        private int _spawnMatchIndex = -1;
        private bool _spawnPrefabSelected;

        internal static Plugin Instance { get; private set; }

        private void Awake()
        {
            Instance = this;

            _toggleKey = Config.Bind(
                "General",
                "ToggleKey",
                new KeyboardShortcut(KeyCode.F8),
                "Toggle Dev Tools UI");

            GUIManager.OnCustomGUIAvailable += OnCustomGUIAvailable;
        }

        private void Update()
        {
            if (_toggleKey != null && _toggleKey.Value.IsDown())
            {
                SetPanelVisible(!_uiVisible);
                return;
            }

            if (_uiVisible && Input.GetKeyDown(KeyCode.Escape))
            {
                SetPanelVisible(false);
                return;
            }

            if (_spawnInputField != null &&
                _spawnInputField.isFocused &&
                !_spawnPrefabSelected &&
                Input.GetKeyDown(KeyCode.Tab))
            {
                bool reverse = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);

                CycleSpawnSuggestion(reverse);
            }
        }

        private void OnDestroy()
        {
            GUIManager.OnCustomGUIAvailable -= OnCustomGUIAvailable;
            GUIManager.BlockInput(false);

            if (_devCommandsCoroutine != null)
            {
                StopCoroutine(_devCommandsCoroutine);
                _devCommandsCoroutine = null;
            }

            Instance = null;
        }

        private void OnCustomGUIAvailable()
        {
            _prefabSearchService.CachePrefabNames();

            CreateUiRoot();

            _uiVisible = false;
            _uiRoot.SetActive(false);

            CreateClickOutsideBackground();
            CreateMainPanel();
            CreateHeader();
            CreateEnableDevCommandsButton();
            CreateDevCommandPanel();
            CreateSpawnPanel();
            CreateCloseButton();

            ResetDevCommandUiState();
            ResetSpawnAutocomplete();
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
                height: 680f,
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

            _enableDevCommandsButton = buttonObject.GetComponent<Button>();
            _enableDevCommandsButton.onClick.AddListener(OnEnableDevCommandsClicked);
        }

        private void OnEnableDevCommandsClicked()
        {
            if (_devCommandsCoroutine != null)
            {
                return;
            }

            if (_devCommandsEnabled)
            {
                _devCommandsCoroutine = StartCoroutine(DisableDevCommandsCoroutine());
                return;
            }

            _devCommandsCoroutine = StartCoroutine(EnableDevCommandsCoroutine());
        }

        private IEnumerator EnableDevCommandsCoroutine()
        {
            if (_enableDevCommandsButton != null)
            {
                _enableDevCommandsButton.interactable = false;
            }

            if (Console.instance == null)
            {
                ShowHudMessage("Console is not available.");
                ResetDevCommandsAttempt();
                yield break;
            }

            if (Player.m_localPlayer == null)
            {
                ResetDevCommandsAttempt();
                yield break;
            }

            /*
             * Enable order:
             *
             * 1. devcommands
             * 2. debugmode
             */
            if (!AreDevCommandsEnabled())
            {
                RunConsoleCommand(Constants.DevCommands.DevCommand);

                float timeoutAt = Time.realtimeSinceStartup + 5f;

                while (!AreDevCommandsEnabled() && Time.realtimeSinceStartup < timeoutAt)
                {
                    yield return null;
                }
            }

            if (!AreDevCommandsEnabled())
            {
                ShowHudMessage("Devcommands authorization failed.");
                ResetDevCommandsAttempt();
                yield break;
            }

            if (!Player.m_debugMode)
            {
                RunConsoleCommand(Constants.DevCommands.DebugMode);

                float timeoutAt = Time.realtimeSinceStartup + 2f;

                while (!Player.m_debugMode && Time.realtimeSinceStartup < timeoutAt)
                {
                    yield return null;
                }
            }

            if (!Player.m_debugMode)
            {
                ShowHudMessage("Debugmode was not authorized.");
                ResetDevCommandsAttempt();
                yield break;
            }

            _devCommandsCoroutine = null;

            ResetDevCommandUiState();

            ShowHudMessage("Devcommands and debugmode enabled.");
        }

        private IEnumerator DisableDevCommandsCoroutine()
        {
            if (_enableDevCommandsButton != null)
            {
                _enableDevCommandsButton.interactable = false;
            }

            if (Console.instance == null)
            {
                ShowHudMessage("Console is not available.");
                ResetDevCommandsAttempt();
                yield break;
            }

            if (Player.m_localPlayer == null)
            {
                ResetDevCommandsAttempt();
                yield break;
            }

            /*
             * Disable order:
             *
             * 1. debugmode
             * 2. devcommands
             */
            if (Player.m_debugMode)
            {
                RunConsoleCommand(Constants.DevCommands.DebugMode);

                float timeoutAt = Time.realtimeSinceStartup + 2f;

                while (Player.m_debugMode && Time.realtimeSinceStartup < timeoutAt)
                {
                    yield return null;
                }
            }

            if (Player.m_debugMode)
            {
                ShowHudMessage("Debugmode could not be disabled.");
                ResetDevCommandsAttempt();
                yield break;
            }

            if (AreDevCommandsEnabled())
            {
                RunConsoleCommand(Constants.DevCommands.DevCommand);

                float timeoutAt = Time.realtimeSinceStartup + 5f;

                while (AreDevCommandsEnabled() && Time.realtimeSinceStartup < timeoutAt)
                {
                    yield return null;
                }
            }

            if (AreDevCommandsEnabled())
            {
                ShowHudMessage("Devcommands could not be disabled.");
                ResetDevCommandsAttempt();
                yield break;
            }

            _devCommandsCoroutine = null;

            ResetDevCommandUiState();

            ShowHudMessage("Devcommands and debugmode disabled.");
        }

        private void ResetDevCommandsAttempt()
        {
            _devCommandsCoroutine = null;

            ResetDevCommandUiState();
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

            button.onClick.AddListener(() => RunConsoleCommand(command));
        }

        private void CreateSpawnPanel()
        {
            _spawnPanel = GUIManager.Instance.CreateWoodpanel(
                parent: _mainPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -535f),
                width: 330f,
                height: 175f,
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

            GameObject helpTextObject = GUIManager.Instance.CreateText(
                text: "Tab Key: Select/Cycle Prefabs\r\nEnter Key: Spawn",
                parent: _spawnPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -48f),
                font: GUIManager.Instance.AveriaSerif,
                fontSize: 11,
                color: Color.white,
                outline: true,
                outlineColor: Color.black,
                width: 280f,
                height: 40f,
                addContentSizeFitter: false);

            Text helpText = helpTextObject.GetComponent<Text>();

            helpText.alignment = TextAnchor.UpperCenter;
            helpText.raycastTarget = false;

            GameObject inputObject = GUIManager.Instance.CreateInputField(
                parent: _spawnPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(-45f, -82f),
                contentType: InputField.ContentType.Standard,
                placeholderText: Constants.HexDevToolsGuiText.SpawnPlaceholder,
                fontSize: 14,
                width: 200f,
                height: 30f);

            _spawnInputField = inputObject.GetComponent<InputField>();

            _spawnInputField.onEndEdit.AddListener(value =>
            {
                bool enterPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

                if (enterPressed)
                {
                    ExecuteSpawn();
                }
            });

            GameObject buttonObject = GUIManager.Instance.CreateButton(
                text: Constants.HexDevToolsGuiText.Spawn,
                parent: _spawnPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(105f, -82f),
                width: 80f,
                height: 30f);

            GameObject suggestionsObject = GUIManager.Instance.CreateText(
                text: string.Empty,
                parent: _spawnPanel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -137f),
                font: GUIManager.Instance.AveriaSerif,
                fontSize: 11,
                color: Color.white,
                outline: true,
                outlineColor: Color.black,
                width: 300f,
                height: 60f,
                addContentSizeFitter: false);

            _spawnSuggestionsText = suggestionsObject.GetComponent<Text>();
            _spawnSuggestionsText.alignment = TextAnchor.UpperLeft;
            _spawnSuggestionsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _spawnSuggestionsText.verticalOverflow = VerticalWrapMode.Truncate;
            _spawnSuggestionsText.raycastTarget = false;

            _spawnInputField.onValueChanged.AddListener(HandleSpawnInputChanged);

            Button button = buttonObject.GetComponent<Button>();

            button.onClick.AddListener(ExecuteSpawn);
        }

        private void HandleSpawnInputChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                ResetSpawnAutocomplete();
                return;
            }

            // Space commits the prefab and starts the argument section.
            if (value.IndexOf(' ') >= 0)
            {
                _spawnPrefabSelected = true;
                ClearSpawnSuggestions();
                return;
            }

            _spawnPrefabSelected = false;
            _spawnMatchIndex = -1;
            _spawnMatches = _prefabSearchService.FindMatches(value, maxResults: 10);

            UpdateSpawnSuggestions();
        }

        private void CycleSpawnSuggestion(bool reverse)
        {
            if (_spawnInputField == null ||
                _spawnMatches == null ||
                _spawnMatches.Count == 0)
            {
                return;
            }

            if (reverse)
            {
                _spawnMatchIndex--;

                if (_spawnMatchIndex < 0)
                {
                    _spawnMatchIndex = _spawnMatches.Count - 1;
                }
            }
            else
            {
                _spawnMatchIndex++;

                if (_spawnMatchIndex >= _spawnMatches.Count)
                {
                    _spawnMatchIndex = 0;
                }
            }

            string selectedPrefab = _spawnMatches[_spawnMatchIndex];

            // Do not fire onValueChanged, because we want to retain
            // the original search result list while cycling.
            _spawnInputField.SetTextWithoutNotify(selectedPrefab);

            int caretPosition = selectedPrefab.Length;

            _spawnInputField.caretPosition = caretPosition;
            _spawnInputField.selectionAnchorPosition = caretPosition;
            _spawnInputField.selectionFocusPosition = caretPosition;
            _spawnInputField.ActivateInputField();

            UpdateSpawnSuggestions();
        }

        private void UpdateSpawnSuggestions()
        {
            if (_spawnSuggestionsText == null)
            {
                return;
            }

            if (_spawnMatches == null || _spawnMatches.Count == 0)
            {
                _spawnSuggestionsText.text = string.Empty;
                return;
            }

            List<string> displayNames = new List<string>();

            for (int index = 0; index < _spawnMatches.Count; index++)
            {
                string prefabName = _spawnMatches[index];

                if (index == _spawnMatchIndex)
                {
                    displayNames.Add("> " + prefabName + " <");
                }
                else
                {
                    displayNames.Add(prefabName);
                }
            }

            _spawnSuggestionsText.text = string.Join("   ", displayNames);
        }

        private void ResetSpawnAutocomplete()
        {
            _spawnMatches.Clear();
            _spawnMatchIndex = -1;
            _spawnPrefabSelected = false;

            ClearSpawnSuggestions();
        }

        private void ClearSpawnSuggestions()
        {
            if (_spawnSuggestionsText != null)
            {
                _spawnSuggestionsText.text = string.Empty;
            }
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

            button.onClick.AddListener(() => SetPanelVisible(false));
        }

        private void ResetDevCommandUiState()
        {
            bool devCommandsEnabled = AreDevCommandsEnabled();
            bool debugModeEnabled = Player.m_localPlayer != null && Player.m_debugMode;

            _devCommandsEnabled = devCommandsEnabled && debugModeEnabled;

            if (_enableDevCommandsButton != null)
            {
                _enableDevCommandsButton.interactable = _devCommandsCoroutine == null;

                Text buttonText = _enableDevCommandsButton.GetComponentInChildren<Text>();

                if (buttonText != null)
                {
                    buttonText.text = _devCommandsEnabled
                        ? Constants.HexDevToolsGuiText.DisableDevCommands
                        : Constants.HexDevToolsGuiText.EnableDevCommands;
                }
            }

            if (_devCommandPanel != null)
            {
                _devCommandPanel.SetActive(_devCommandsEnabled);
            }

            if (_spawnPanel != null)
            {
                _spawnPanel.SetActive(_devCommandsEnabled);
            }
        }

        private void SetPanelVisible(bool visible)
        {
            _uiVisible = visible;

            if (visible)
            {
                ResetDevCommandUiState();
            }

            if (_uiRoot != null)
            {
                _uiRoot.SetActive(visible);
                GUIManager.BlockInput(visible);
            }

            if (!visible)
            {
                ResetSpawnAutocomplete();

                if (_spawnInputField != null)
                {
                    _spawnInputField.SetTextWithoutNotify(string.Empty);
                }
            }
        }

        private void ExecuteSpawn()
        {
            if (_spawnInputField == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_spawnInputField.text))
            {
                ShowHudMessage("Enter a prefab name and optional spawn arguments.");
                return;
            }

            ExecuteSpawnInput(_spawnInputField);

            _spawnInputField.SetTextWithoutNotify(string.Empty);
            ResetSpawnAutocomplete();

            StartCoroutine(RefocusSpawnInput());
        }

        private static void ExecuteSpawnInput(InputField spawnInput)
        {
            if (spawnInput == null)
            {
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
                return;
            }

            Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, message);
        }

        private static void RunConsoleCommand(string command)
        {
            if (Console.instance == null)
            {
                return;
            }

            Console.instance.TryRunCommand(command);
        }

        private IEnumerator RefocusSpawnInput()
        {
            yield return null;

            if (_spawnInputField != null && _uiVisible && _spawnInputField.gameObject.activeInHierarchy)
            {
                _spawnInputField.ActivateInputField();
                _spawnInputField.Select();
            }
        }

        private static bool AreDevCommandsEnabled()
        {
            if (CheatEnabledField == null)
            {
                return false;
            }

            object value = CheatEnabledField.GetValue(null);

            return value is bool && (bool)value;
        }
    }
}