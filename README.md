<p align="center">
  <img src="assets/winflow.png" width="96" alt="WinFlow logo" />
</p>

# WinFlow

> An open-source, Apple Shortcuts-style custom notification and micro-automation tool for Windows.

Create, share, and run interactive Windows Toast notifications and daily micro-automations using simple JSON recipe files — **zero external dependencies**, 100% local, and privacy-first.

---

## Why WinFlow?

On macOS and iOS, **Apple Shortcuts** makes it effortless to build quick daily automations and pop up clean notifications. On Windows, creating a custom Toast notification normally requires writing verbose WinRT XML or PowerShell boilerplate.

**WinFlow** turns those notifications into simple, shareable **Shortcut Recipes** (`recipes/*.json`) that anyone can run, customize, or contribute.

## Features

- **Zero Dependencies:** Runs natively on Windows 10 & 11 using PowerShell and built-in WinRT Toast APIs.
- **Simple JSON Recipes:** Define title, message, sound, action buttons, and dynamic placeholders (`{user}`, `{battery}`, `{time}`, `{date}`, `{computer}`).
- **Starter Shortcut Gallery:** Ready-to-use recipes for battery health, eye breaks, hydration, and morning briefings.
- **Privacy-First:** Runs 100% locally with no telemetry, ads, or cloud accounts.
- **Open-Source Friendly:** Anyone can contribute a new recipe in minutes via a single JSON file.

## Quick Start

### Option 1: Windows Desktop App (`WinFlow.exe`)

1. **Download** `WinFlow-windows.zip` from [Releases](https://github.com/atulnotaka/WinFlow/releases) (or build locally with `.\build.ps1`).
2. **Extract & Run** `WinFlow.exe` directly, or run `install.ps1` to install it to `%LOCALAPPDATA%\WinFlow` and add a **Start Menu** shortcut:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\install.ps1
   ```
3. **Features in the App:**
   - **System Tray Companion:** Runs quietly in the tray with 1-click access to all your recipes.
   - **Visual Recipe Builder:** Create, delete, and schedule recurring recipes without editing JSON.
   - **Quick Notification Tab:** Send custom Windows Toast notifications anytime.
   - **Run at Startup:** Toggle automatic startup with Windows.

### Option 2: Build From Source (Zero External Dependencies)

```powershell
git clone https://github.com/atulnotaka/WinFlow.git
cd WinFlow
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This compiles `dist\WinFlow\WinFlow.exe` using Windows' built-in .NET Framework C# compiler and packages `dist\WinFlow-windows.zip`.

### Option 3: CLI Usage (PowerShell)

1. **List available shortcut recipes:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\src\winflow.ps1 list
   ```

2. **Run a recipe:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\src\winflow.ps1 run eye-break-20-20-20
   ```

3. **Send a quick custom notification:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\src\winflow.ps1 notify -Title "Build Complete" -Message "Your project finished compiling!"
   ```

## Starter Recipes

| Recipe | Description |
| --- | --- |
| [`battery-health-guard`](recipes/battery-health-guard.json) | Alerts you when battery reaches a healthy threshold so you can unplug. |
| [`eye-break-20-20-20`](recipes/eye-break-20-20-20.json) | 20-20-20 rule reminder to rest your eyes every 20 minutes. |
| [`hydration-reminder`](recipes/hydration-reminder.json) | Gentle hourly reminder to drink water. |
| [`morning-briefing`](recipes/morning-briefing.json) | Quick login summary with current time, user, and battery level. |

## Recipe Format

Each recipe in `recipes/` is a plain JSON file:

```json
{
  "name": "eye-break-20-20-20",
  "title": "20-20-20 Eye Break",
  "message": "Look at something 20 feet away for 20 seconds, {user}.",
  "category": "health",
  "sound": "Default",
  "actions": [
    { "label": "Done", "action": "dismiss" }
  ]
}
```

## Contributing

Contributions are welcome — especially new **Shortcut Recipes**! See [CONTRIBUTING.md](CONTRIBUTING.md) to get started.

## License

MIT License — see [LICENSE](LICENSE) for details.
