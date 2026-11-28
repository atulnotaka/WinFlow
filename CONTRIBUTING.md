# Contributing to WinFlow

Thank you for helping make Windows daily life a little smoother! WinFlow is designed so anyone—even first-time open-source contributors—can add useful **Shortcut Recipes** without needing deep systems-programming experience.

## Adding a New Shortcut Recipe

1. **Fork** the repository and create a new branch:
   ```powershell
   git checkout -b feat/my-new-recipe
   ```
2. **Create a JSON file** inside `recipes/` using `kebab-case` (for example, `recipes/stretch-reminder.json`):
   ```json
   {
     "name": "stretch-reminder",
     "title": "Time to Stretch",
     "message": "Stand up and stretch for 60 seconds, {user}!",
     "category": "health",
     "sound": "Default",
     "actions": [
       { "label": "Done", "action": "dismiss" }
     ]
   }
   ```
3. **Supported placeholders** in `title` and `message`:
   - `{user}` — Current Windows username
   - `{computer}` — Machine name
   - `{time}` — Current local time (`HH:mm`)
   - `{date}` — Current date (`yyyy-MM-dd`)
   - `{battery}` — Current battery percentage (or `N/A` on desktop PCs)
4. **Validate your recipe** by running the test suite:
   ```powershell
   .\tests\test-winflow.ps1
   ```
5. **Open a Pull Request** describing what your recipe does and when it's useful.

## Code Style & Guidelines

- Keep recipes safe, offline, and free of any external tracking or network calls.
- Follow `kebab-case` for recipe filenames and `name` fields.
- Keep `title` under 60 characters and `message` concise so it reads cleanly in Windows Action Center.
