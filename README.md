# UITestForge

<table>
<tr>
<td><img src="Doc/UITestForge_logo.png" alt="UITestForge logo" width="600"></td>
<td><b><i>Put your MAUI app on autopilot.</i></b></br></br>
UITestForge is a cross-platform <a href="https://learn.microsoft.com/dotnet/maui/">.NET MAUI</a> companion app that lets you drive, inspect, and test another running MAUI app in real time. Using <a href="https://www.nuget.org/packages/Microsoft.Maui.DevFlow.Agent">Microsoft.Maui.DevFlow.Agent</a>, UITestForge connects to your app, taps and fills controls, navigates Shell routes, captures screenshots, and runs simple scripts you write yourself — no recompiling, no attaching a debugger, no writing UI test infrastructure.</td>
</tr>
</table>

> ⚠️ **Under construction** — APIs, script syntax, and UI are subject to change.

---

## Table of Contents

- [Features](#features)
- [Screenshots](#screenshots)
- [Script editor documentation](#script-editor-documentation)
- [How it works](#how-it-works)
- [Install](#install)
  - [Build from source](#build-from-source)
- [Getting Started](#getting-started)
  - [1. Add DevFlow to your MAUI app](#1-add-devflow-to-your-maui-app)
  - [2. Install the DevFlow CLI](#2-install-the-devflow-cli)
  - [3. Run your app and connect UITestForge](#3-run-your-app-and-connect-uitestforge)
  - [No app at hand? Use TestDummy](#no-app-at-hand-use-testdummy)
- [Script Language](#script-language)
  - [`tap <automationId>`](#tap-automationid)
  - [`fill <automationId> <text>`](#fill-automationid-text)
  - [`clear <automationId>`](#clear-automationid)
  - [`focus <automationId>`](#focus-automationid)
  - [`screenshot [native] [path]`](#screenshot-native-path)
  - [`navigate <route>`](#navigate-route)
  - [`scroll down|up [px]`](#scroll-downup-px)
  - [`scroll <automationId>`](#scroll-automationid)
  - [`swipeback`](#swipeback)
  - [`set <name> <value>` / `unset <name>`](#set-name-value--unset-name)
  - [`call <script-filename>`](#call-script-filename)
  - [`print <text>`](#print-text)
  - [`checkpage <pageName> [label]`](#checkpage-pagename-label)
  - [`checknpage <pageName> [label]`](#checknpage-pagename-label)
  - [`isvisible <automationId> [label]`](#isvisible-automationid-label)
  - [`isnvisible <automationId> [label]`](#isnvisible-automationid-label)
  - [`goto <label>`](#goto-label)
  - [`wait <seconds>`](#wait-seconds)
  - [`create-pptx [filename] [title]`](#create-pptx-filename-title)
  - [`add-report-page [title]`](#add-report-page-title)
  - [`addsummary [title]`](#addsummary-title)
  - [`exit`](#exit)
  - [Labels](#labels)
  - [Comments](#comments)
- [Example: Login Flow](#example-login-flow)
- [Example: Conditional Navigation with Auto-Refreshing Page Checks](#example-conditional-navigation-with-auto-refreshing-page-checks)
- [Example: Reusable Login via `call`](#example-reusable-login-via-call)
- [CLI Equivalents](#cli-equivalents)
- [Restrictions and next steps](#restrictions-and-next-steps)
- [Contributing](#contributing)
- [License](#license)

---

## Features

- **Live UI automation**
- **Visual tree inspector** — browse the live page/element tree of the target app to find automation IDs.
- **Script editor** — write, save, and run repeatable test scripts using a simple line-based DSL.
- **Syntax highlighting** — the editor colorizes commands, labels, `goto`/`call` targets, quoted arguments, numbers, and comments as you type.
- **"Run script" context menu command** — right-click (or long-press) in the script editor and choose **Run script** to execute the selected text, or the current line when nothing is selected.
- **Flow control** — labels, `goto`, and conditional page checks (`checkpage` / `checknpage`) let you branch scripts based on the app's current state.
- **Script composition** — the `call` command lets you reuse scripts as building blocks for larger flows.
- **Script variables** — declare values once with `set NAME value`, reuse them anywhere via `${NAME}`, and drop them again with `unset NAME`. Variables are shared with nested `call`ed scripts, so credentials, routes, or file names live in a single place.
- **Screenshot capture** — grab screenshots at any point during a run for visual verification.
- **Native screenshots** — `screenshot native` captures the real device frame through `adb` (Android emulator) or `xcrun simctl` (iOS simulator), including native dialogs, pickers, and status bar that the in-app renderer cannot see.
- **ADB console** — run commands such as `adb version` and stream output into a read-only ScriptPad. Use **Refresh devices** to select a device and see its state; explicit ADB transport options override the selection. Stderr is marked, nonzero exit codes are highlighted, and **Stop** ends a long-running command. Clear, copy, or save the displayed output and toggle auto-scroll. The console retains the latest 200,000 characters, so copied or saved output may be truncated. ADB is found via the Android SDK environment variables, common SDK locations, or PATH; enter its full executable path in the optional field for another location.
- **Shell navigation** — jump directly to any registered route.
- **Click-to-select on screenshot** — click a control on the screenshot to select the matching node in the visual tree (ancestors are expanded automatically).
- **Selection highlight** — selecting a node in the visual tree draws a red rectangle around the corresponding control on the screenshot.
- **Scroll support** — scroll the page by a pixel amount or scroll a specific element into view.
- **Native back gesture** — `swipeback` triggers the platform back navigation on the Android emulator and iOS simulator.
- **Automatic PowerPoint reporting** — generate a `.pptx` report from a script run with before/after screenshots and the full execution log via `create-pptx`.
- **Report composition** — append extra slides mid-run with `add-report-page`, and close the deck with an `addsummary` slide listing step counts, pass/fail totals, elapsed time, and every checked page.
- **Auto-refreshing page checks** — `checkpage` / `checknpage` always re-read the live visual tree before comparing, so checks reflect the app's true current state.
- **Streaming execution log** — watch each script step run and report success/failure line by line.

---

## Screenshots

| Connect & inspect | Script editor |
|---|---|
| ![UITestForge connected to a running app, showing the visual tree inspector](Screenshots/Screenshot01.png) | ![UITestForge script editor running a test script with a streaming execution log](Screenshots/Screenshot02.png) |
| | ![UITestForge visual tree and inspector](Screenshots/Screenshot03.png) |

---

## Script editor documentation

- [ScriptPad – User Guide](UITestForge/Documentation/ScriptPad-USER-GUIDE.md) — full walkthrough of the ScriptPad editor: writing, saving, and running scripts, syntax highlighting, flow control, and reporting.

The editor also adds a custom context menu entry, **Run script** (right-click on desktop, long-press on touch):

- With text selected, only the selection is executed.
- With nothing selected, the current line is executed.

This makes it easy to try out a single command or a small block without running the whole script.

---

## How it works

UITestForge talks to your target app through the DevFlow broker/agent, then drives it using the same commands available from the CLI (`ui tap`, `ui fill`, `ui navigate`, etc.). Scripts in the editor are just a friendlier, file-based way to sequence those same commands.

<p align="center">
Human</br>
↓</br>
UITestForge UI</br>
↓</br>
Automation / Script Layer</br>
↓</br>
DevFlow</br>
↓</br>
Running MAUI Application</br>
<P>
&nbsp;

## Install

Download the latest release from the [Releases](https://github.com/ZeProgramFactory/UITestForge/releases) page.

### Build from source

Requirements:

- .NET 11 SDK
- .NET MAUI workload
- Windows 10 build 19041 or later for the Windows target
- Visual Studio 2026 or the `dotnet` CLI

From the repository root:

```powershell
dotnet workload restore
dotnet restore UITestForge.slnx
dotnet build UITestForge.slnx
dotnet test UITestForge.slnx
```

The solution contains:

- `UITestForge.Core` — shared script runner, DevFlow, and report helpers
- `UITestForge` — the .NET MAUI desktop application
- `UITestForge.Tests` — MSTest unit tests
- `UITF` — the unattended command-line script runner

## Getting Started

### 1. Add DevFlow to your MAUI app

**Project file `.csproj`**
```xml
<PackageReference Include="Microsoft.Maui.DevFlow.Agent" Version="0.1.0-preview.12.26368.2" Condition="'$(Configuration)' == 'Debug'" />
```

**`MauiProgram.cs`**
```csharp
#if DEBUG
using Microsoft.Maui.DevFlow.Agent;
#endif

// ...

#if DEBUG
builder.AddMauiDevFlowAgent();
#endif
```

### 2. Install the DevFlow CLI

```powershell
dotnet tool install -g Microsoft.Maui.Cli --prerelease
```

Reboot your machine after installing the tool for the first time.

### 3. Run your app and connect UITestForge

Launch your instrumented MAUI app in debug mode, then open UITestForge and connect to it. From there you can inspect the visual tree, run commands ad-hoc, or execute a script.

### No app at hand? Use TestDummy

[TestDummy](https://github.com/ZeProgFactory/TestDummy) is a ready-to-go .NET MAUI test app with DevFlow already wired up and automation IDs set on its controls. Clone it, run it in Debug, and connect UITestForge to try out the inspector and the sample scripts without touching your own app.

```powershell
git clone https://github.com/ZeProgFactory/TestDummy
```

### Command line: UITF

`UITF` is a console runner for unattended runs (CI, scheduled tests). It takes a script name, connects to the **first** DevFlow agent reported by the broker, executes the script without any user interaction and writes the test log to the console.

```powershell
dotnet run --project UITF -- my_script.df
UITF C:\tests\login_check          # .df, .devflow and .txt are tried when no extension is given
```

Exit codes: `0` success, `1` a step failed (a `✗` line in the log) or the script threw, `2` usage error, script not found, broker unreachable or no agent connected.

Relative `create-pptx` filenames are saved next to the script. The run logic lives in `UITestForge.Core` (`ScriptRunnerCli`, `ScriptEditorHelper`, `DevFlowCliHelper`, `DevFlowBrokerClient`, PPTX helpers) and is shared with the UITestForge app; unit tests are in `UITestForge.Tests/ScriptRunnerCliTests.cs`.

---

## Script Language

Scripts are plain text files (`.df`) made up of simple, line-based commands: `command [args]`. Blank lines and lines starting with `#` are ignored.

The built-in script editor highlights this syntax while you type:

| Token | Styling |
|---|---|
| Known commands (`tap`, `fill`, `goto`, …) | Keyword color, **bold** |
| Unknown / misspelled commands | Underlined in the emphasis color, so typos stand out |
| Label definitions (`login:`) | Heading color, **bold** |
| `goto` / `call` targets | Link color, underlined |
| Quoted arguments (`"Counter Test Demo"`) | String color |
| Numeric arguments (`wait 2`, `scroll down 400`) | Number color |
| Comments (`# …`, including trailing comments) | Comment color, *italic* |

Colors follow the active editor theme (dark or light), so highlighting stays readable in both.

| Command | Description |
|---|---|
| `tap` | Tap a control by automation ID |
| `fill` | Enter text into a control |
| `clear` | Clear a control's text |
| `focus` | Give focus to a control |
| `screenshot` | Capture a screenshot |
| `navigate` | Navigate to a Shell route |
| `scroll` | Scroll the page or an element into view |
| `set` / `unset` | Define or remove shared script variables |
| `print` | Write a message to the execution log |
| `call` | Run another script file inline |
| `checkpage` | Check the current page (optionally branch if it matches) |
| `checknpage` | Check the current page (optionally branch if it does *not* match) |
| `isvisible` / `isnvisible` | Check whether an element is visible and optionally branch |
| `goto` | Jump to a label |
| `wait` | Pause execution |
| `swipeback` | Swipe from the left edge to go back (Android emulator / iOS simulator only) |
| `create-pptx` | Generate a PowerPoint report of the run |
| `add-report-page` | Add a before/log/after report page to the current PPTX |
| `addsummary` | Add an execution summary page (steps, pass/fail, duration, checked pages) to the current PPTX |
| `exit` | Stop script execution |
| `# comment` | Ignored |
| `label:` | Defines a jump target for `goto` / `checkpage` / `checknpage` |

### `tap <automationId>`
Taps the control with the given `AutomationId`.
```
tap LoginBtn
```

### `fill <automationId> <text>`
Sets the text of an entry/editor control.
```
fill UsernameEntry admin@test.com
```

### `clear <automationId>`
Clears the text of a control.
```
clear UsernameEntry
```

### `focus <automationId>`
Gives keyboard focus to a control.
```
focus PasswordEntry
```

### `screenshot [native] [path]`
Captures a screenshot. If no path is given, a temporary file is generated automatically.

With `native`, the screenshot is taken by the platform tooling instead of DevFlow (includes system UI and native dialogs).

> **Restrictions for `native`:** Android emulator and iOS simulator only.
> - Android uses `adb -s emulator-5554 shell screencap` + `adb pull` (requires the emulator to be `emulator-5554`).
> - iOS uses `xcrun simctl io booted screenshot` (requires macOS with a booted simulator).
```
screenshot
screenshot before-login.png
screenshot native
screenshot native native-login.png
```

### `navigate <route>`
Navigates to a registered Shell route.
```
navigate //home
navigate //MainPage09
```

### `scroll down|up [px]`
Scrolls the page vertically by a pixel amount (default `300`).
```
scroll down
scroll up 500
```

### `scroll <automationId>`
Scrolls a specific element into view.
```
scroll SubmitBtn
```

### `swipeback`
Performs a swipe-back gesture from the left screen edge.

> **Restrictions:** Android emulator and iOS simulator only. Not supported on physical devices.
> - Android runs `adb -s emulator-5554 shell input swipe 10 500 300 500` (requires the emulator to be `emulator-5554`).
> - iOS runs `xcrun simctl io booted swipe 5 300 300 300` (requires macOS with a booted simulator).
```
swipeback
```

### `set <name> <value>` / `unset <name>`
Declares a script variable and expands it anywhere later in the script with `${NAME}`.
- Names may contain letters, digits and `_`, and must not start with a digit. Lookup is case-insensitive.
- Everything after the name is the value; surrounding double quotes are optional and stripped.
- Variables are shared with scripts started via `call`, so a value set in the parent is visible in the child.
- Unknown placeholders are left as-is in the log, which makes typos easy to spot.
- `unset` removes a variable again.
```
set USER admin
set PWD "s3cr3t!"
set HOME_ROUTE //main/home

fill UsernameEntry ${USER}
fill PasswordEntry ${PWD}
navigate ${HOME_ROUTE}

unset PWD
```

### `call <script-filename>`
Executes another script file, then resumes with the next line of the current script.
```
call common_login.df
```

### `print <text>`
Writes a message to the execution log. Useful for adding notes or debugging context to a script run without performing any UI action.
```
print Starting login flow
```

### `checkpage <pageName> [label]`
If the app's current page matches `pageName`, jumps to `label`. If `label` is omitted, this just checks and records the page (no branching) — useful when you only want the page to show up in the `addsummary` report.
```
checkpage SettingsPage onSettings
checkpage SettingsPage
```

### `checknpage <pageName> [label]`
If the app's current page does **not** match `pageName`, jumps to `label`. If `label` is omitted, this just checks and records the page (no branching).
```
checknpage SettingsPage afterSettings
checknpage SettingsPage
```

### `isvisible <automationId> [label]`
If the element identified by `automationId` is currently visible, jumps to `label`. If `label` is omitted, this just checks the element's visibility (no branching). An element that cannot be found is treated as not visible.
```
isvisible SaveBtn onSaveVisible
isvisible SaveBtn
```

### `isnvisible <automationId> [label]`
If the element identified by `automationId` is **not** currently visible (or cannot be found), jumps to `label`. If `label` is omitted, this just checks the element's visibility (no branching).
```
isnvisible ErrorBanner onNoError
isnvisible ErrorBanner
```

### `goto <label>`
Unconditionally jumps to a label defined elsewhere in the script.
```
goto retryLogin
```

### `wait <seconds>`
Pauses script execution for the given number of seconds.
```
wait 2
```

### `create-pptx [filename] [title]`
Generates a PowerPoint report from the run, combining the first and last screenshots captured, the execution log, and the script text into a single slide.
- If `filename` is omitted, a timestamped name is generated (`report_yyyyMMdd_HHmmss.pptx`).
- If `title` is omitted, it defaults to `"Test Report"`.
```
create-pptx
create-pptx my_test_report.pptx "Counter Button Test"
```

### `add-report-page [title]`
Appends an extra slide to the PowerPoint report created by `create-pptx`, using the screenshots and log collected since the previous report page.
```
add-report-page
add-report-page "Checkout Flow"
```

### `addsummary [title]`
Appends an execution-summary slide with the total step count, pass/fail totals, elapsed time, and every page verified by `checkpage` / `checknpage`. Counts include steps run inside `call`ed scripts.
- If `title` is omitted, it defaults to `"Execution Summary"`.
```
addsummary
addsummary "Regression Run - Build 42"
```

### `exit`
Stops script execution immediately.
```
exit
```

### Labels
A label is a line consisting only of a name followed by a colon. Used as a target for `goto`, `checkpage`, `checknpage`, `isvisible`, and `isnvisible`.
```
retryLogin:
tap LoginBtn
```

### Comments
Lines starting with `#` (and blank lines) are ignored.
```
# This line does nothing
```

---

## Example: Login Flow

```
# Login flow
tap UsernameEntry
fill UsernameEntry admin@test.com
tap PasswordEntry
fill PasswordEntry secret123
tap LoginBtn
screenshot
```

## Example: Conditional Navigation with Auto-Refreshing Page Checks

```
screenshot start.png

# Navigate to a different page
tap NavigateToSettingsBtn
wait 2

# checkpage always re-reads the live page before comparing
checkpage SettingsPage onSettings

# Skipped if we jumped to onSettings
tap SomeOtherButton
exit

onSettings:
screenshot confirmed_on_settings.png
fill SettingEntry NewValue
tap BackButton
wait 2

checknpage SettingsPage afterSettings
tap AnotherSettingsButton
exit

afterSettings:
screenshot back_to_main.png
create-pptx auto_refresh_demo.pptx "Auto-Refresh Page Check Demo"
```

## Example: Reusable Login via `call`

```
call common_login.df
navigate //dashboard
screenshot dashboard.png
```

More runnable samples are available under [`UITestForge/SampleScripts`](UITestForge/SampleScripts).

---

## CLI Equivalents

Every script command maps to an equivalent DevFlow CLI invocation, so you can prototype commands directly from a terminal before adding them to a script:

```powershell
ui tap --automationId "LoginBtn"
ui fill --automationId "UsernameEntry" --text "admin@test.com"
ui clear --automationId "UsernameEntry"
ui focus --automationId "PasswordEntry"
ui screenshot --output "screenshot.png" --overwrite
ui navigate //home
ui scroll --dy 300
ui scroll --element "SubmitBtn"
ui swipeback
```

---

## Restrictions and next steps

- Communication with DevFlow is currently based on the CLI. Implementing a dedicated API is one of the next steps.
- Expand UITF with richer CI reporting and configuration options.
- Check and adapt UITestForge for macOS.
- Enhance the UI overall.
- …

---

## Contributing

Issues and pull requests are welcome! This project is under active development, so expect breaking changes to the script syntax and CLI as it matures.

### Running unit tests

Run `dotnet test UITestForge.slnx` from the repository root, or run the `UITestForge.Tests` project from Visual Studio Test Explorer. The MSTest suite covers script command translation and highlighting, plus visual-tree model and item behavior.

## License

See [LICENSE](LICENSE) for details.
