# HexDevTools

HexDevTools adds an in-game developer tools panel to Valheim, providing quick access to common developer commands through a simple UI.

## Features

- Toggle the DevTools panel with a configurable hotkey (default: `F8`)
- Enable `devcommands` and `debugmode`
- Quick access to common developer commands:
  - No Build Cost
  - Fly
  - Free Fly
  - God Mode
  - Day Time
  - Night Time
  - Reset Time of Day
- Spawn prefabs with autocomplete
- Close the panel with the **Close** button, `F8`, `Esc`, or by clicking outside the panel
- Uses Valheim-style UI through Jötunn

![Alt Text](https://raw.githubusercontent.com/guillenjgg/valheim-hex-mod-images/main/hexdevtools/hexdevtools_1.png)

![Alt Text](https://raw.githubusercontent.com/guillenjgg/valheim-hex-mod-images/main/hexdevtools/hexdevtools_2.png)

## Dedicated Servers

Valheim restricts many developer commands on dedicated servers.

To use HexDevTools on a dedicated server, install **Server Devcommands** by JereKuusela on both the server and client, and ensure your Steam ID / PlayFab ID is listed in the server's `adminlist.txt` file.

https://thunderstore.io/c/valheim/p/JereKuusela/Server_devcommands/

HexDevTools provides a UI for developer commands but does not bypass Valheim's built-in server restrictions.

## Default Hotkey

```text
F8
```

The hotkey can be changed in the configuration file.

## Configuration

Configuration file:

```text
BepInEx/config/hex.devtools.cfg
```

Example:

```ini
[General]

## Toggle Dev Tools UI
# Setting type: KeyboardShortcut
# Default value: F8
ToggleKey = F8
```

Modifier keys are also supported:

```ini
ToggleKey = LeftControl + F8
```

## Usage

1. Press `F8` to open the DevTools panel.
2. Click **Enable Dev Commands**.
3. Use the available developer command buttons.
4. Enter a prefab name (and optional arguments) in the spawn box.

Example:

```text
LoxPie 10
```

Runs:

```text
spawn LoxPie 10
```

## Installation

Install with a mod manager or copy the DLL into:

```text
BepInEx/plugins/
```

## Dependencies

- BepInExPack Valheim
- Jötunn

## Feedback & Support

Report bugs, request features, or provide feedback on Discord:

https://discord.gg/wU2FXD94v4

## Source Code

https://github.com/guillenjgg/valheim-hex-dev-tools