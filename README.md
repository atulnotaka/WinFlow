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

1. **Clone the repository:**
   ```powershell
   git clone https://github.com/<your-username>/WinFlow.git
   cd WinFlow
   ```

2. **List available shortcut recipes:**
   ```powershell
   .\src\winflow.ps1 list
   ```

3. **Run a recipe:**
   ```powershell
   .\src\winflow.ps1 run eye-break-20-20-20
   ```

4. **Send a quick custom notification:**
   ```powershell
   .\src\winflow.ps1 notify -Title "Build Complete" -Message "Your project finished compiling!"
   ```

5. **Preview without firing a Windows toast (`-DryRun`):**
   ```powershell
   .\src\winflow.ps1 run morning-briefing -DryRun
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
