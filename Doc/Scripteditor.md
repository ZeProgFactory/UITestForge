# Script Editor

## Syntax

Script syntax is line-based: `command [args]`. Blank lines and comments beginning with `#` are ignored.

Supported commands:

- `tap <automationId>`
- `fill <automationId> <text>`
- `clear <automationId>`
- `focus <automationId>`
- `navigate <route>`
- `scroll down|up [px]` or `scroll <automationId>`
- `swipeback`
- `screenshot [native] [path]`
- `set <name> <value>` / `unset <name>`
- `print <text>`
- `checkpage <pageName> [label]` / `checknpage <pageName> [label]`
- `isvisible <automationId> [label]` / `isnvisible <automationId> [label]`
- `goto <label>`
- `call <script-filename>`
- `wait <seconds>`
- `create-pptx [filename] [title]`
- `add-report-page [title]`
- `addsummary [title]`
- `exit`

Labels use `name:` syntax. Variables use `${NAME}` placeholders and are shared across `call`ed scripts.

CLI equivalents follow existing DevFlow patterns, for example:

- `ui tap --automationId "id"`
- `ui fill --automationId "id" --text --automationId "Entry" "value"`
- `ui clear --automationId "id"`
- `ui focus --automationId "id"`
- `ui screenshot --output "path" --overwrite`

Run executes scripts line by line and streams each result to the output area. The script editor is available on supported platforms; Android does not run the `ScriptEditorHelper` execution path.
