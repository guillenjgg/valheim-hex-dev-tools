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
        private const string PluginVersion = "1.0.0";

        private ConfigEntry<KeyboardShortcut> _toggleKey;
        private bool _uiVisible;
        private GameObject _panel;
        private GameObject _devCommandContainer;
        private bool _devCommandsEnabled;

        internal static Plugin Instance { get; private set; }

        private void Awake()
        {
            Instance = this;

            _toggleKey = Config.Bind(
                "General",
                "ToggleKey",
                new KeyboardShortcut(KeyCode.F8),
                "Toggle Dev Tools UI"
            );

            _toggleKey.SettingChanged += (_, __) =>
            {
                Jotunn.Logger.LogInfo($"Toggle key changed to: {_toggleKey.Value}");
            };

            GUIManager.OnCustomGUIAvailable += OnCustomGUIAvailable;

            Jotunn.Logger.LogInfo($"{PluginName} loaded.");
        }

        private void Update()
        {
            if (_toggleKey != null && _toggleKey.Value.IsDown())
            {
                _uiVisible = !_uiVisible;

                if (_panel != null)
                {
                    _panel.SetActive(_uiVisible);
                    GUIManager.BlockInput(_uiVisible);
                }

                Jotunn.Logger.LogInfo("UI Visible: " + _uiVisible);
            }
        }

        private void OnDestroy()
        {
            GUIManager.OnCustomGUIAvailable -= OnCustomGUIAvailable;
            GUIManager.BlockInput(false);

            Instance = null;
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

        private void OnCustomGUIAvailable()
        {
            Jotunn.Logger.LogInfo("Custom GUI is available.");

            if (GUIManager.Instance == null)
            {
                Jotunn.Logger.LogError("GUIManager instance is null.");
                return;
            }

            if (GUIManager.CustomGUIFront == null)
            {
                Jotunn.Logger.LogError("CustomGUIFront is null.");
                return;
            }

            _panel = GUIManager.Instance.CreateWoodpanel(
                parent: GUIManager.CustomGUIFront.transform,
                anchorMin: new Vector2(0.5f, 0.5f),
                anchorMax: new Vector2(0.5f, 0.5f),
                position: new Vector2(0f, 0f),
                width: 400f,
                height: 430f,
                draggable: true);

            _panel.SetActive(false);

            GUIManager.Instance.CreateText(
                text: "Dev Tools",
                parent: _panel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -35f),
                font: GUIManager.Instance.AveriaSerifBold,
                fontSize: 30,
                color: GUIManager.Instance.ValheimOrange,
                outline: true,
                outlineColor: Color.black,
                width: 300f,
                height: 40f,
                addContentSizeFitter: false);

            GameObject devDebugButtonObject = GUIManager.Instance.CreateButton(
                text: "Enable Devcommands",
                parent: _panel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -80f),
                width: 180f,
                height: 30f);

            Button devDebugButton = devDebugButtonObject.GetComponent<Button>();

            _devCommandContainer = GUIManager.Instance.CreateWoodpanel(
                parent: _panel.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: new Vector2(0f, -190f),
                width: 300f,
                height: 250f,
                draggable: false);

            GUIManager.Instance.CreateText(
                text: "Dev Commands",
                parent: _devCommandContainer.transform,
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

            VerticalLayoutGroup layout = _devCommandContainer.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 6f;
            layout.padding = new RectOffset(0, 0, 50, 0);
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            devDebugButton.onClick.AddListener(() =>
            {
                if (_devCommandsEnabled)
                {
                    return;
                }

                RunConsoleCommand(Constants.DevCommands.EnableDevCommands);
                RunConsoleCommand(Constants.DevCommands.EnableDebugMode);

                _devCommandsEnabled = true;
                devDebugButton.interactable = false;

                ShowHudMessage("Devcommands enabled.");

                if (_devCommandContainer != null)
                {
                    _devCommandContainer.SetActive(true);
                }
            });

            GameObject noCostButtonObject = CreateDevCommandButton(Constants.GuiText.NoBuildCost);
            Button noCostButton = noCostButtonObject.GetComponent<Button>();
            noCostButton.onClick.AddListener(() =>
            {
                RunConsoleCommand(Constants.DevCommands.NoBuildCost);
            });

            GameObject flyButtonObject = CreateDevCommandButton(Constants.GuiText.Fly);
            Button flyButton = flyButtonObject.GetComponent<Button>();
            flyButton.onClick.AddListener(() =>
            {
                RunConsoleCommand(Constants.DevCommands.Fly);
            });

            GameObject dayTimeButtonObject = CreateDevCommandButton(Constants.GuiText.DayTime);
            Button dayTimeButton = dayTimeButtonObject.GetComponent<Button>();
            dayTimeButton.onClick.AddListener(() =>
            {
                RunConsoleCommand(Constants.DevCommands.DayTime);
            });

            GameObject nightTimeButtonObject = CreateDevCommandButton(Constants.GuiText.NightTime);
            Button nightTimeButton = nightTimeButtonObject.GetComponent<Button>();
            nightTimeButton.onClick.AddListener(() =>
            {
                RunConsoleCommand(Constants.DevCommands.NightTime);
            });

            _devCommandContainer.SetActive(false);

            GameObject closeButtonObject = GUIManager.Instance.CreateButton(
                text: "Close",
                parent: _panel.transform,
                anchorMin: new Vector2(0.5f, 0f),
                anchorMax: new Vector2(0.5f, 0f),
                position: new Vector2(0f, 35f),
                width: 140f,
                height: 30f);

            Button closeButton = closeButtonObject.GetComponent<Button>();

            closeButton.onClick.AddListener(() =>
            {
                _uiVisible = false;

                if (_panel != null)
                {
                    _panel.SetActive(false);
                    GUIManager.BlockInput(false);
                }

                Jotunn.Logger.LogInfo("Dev panel closed via button.");
            });
        }

        private GameObject CreateDevCommandButton(string text)
        {
            return GUIManager.Instance.CreateButton(
                text: text,
                parent: _devCommandContainer.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                position: Vector2.zero,
                width: 180f,
                height: 30f);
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