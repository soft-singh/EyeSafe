# EyeSafe

Rests your eyes on a schedule. EyeSafe sits in the Windows system tray and, at the interval you choose,
covers every monitor with a short eye-training animation, then gets out of the way.
Inspired by the discontinued EyeDefender; written from scratch in C#, WPF and .NET 9 for Windows 10 and 11.

## Using it

- **Start:** run `EyeSafe.exe`. It registers itself to start with Windows (you can switch this off in Settings).
- **Tray icon:** right-click for the menu, double-click for Settings.
- **During a break:** the keyboard is blocked. `Space` moves to the next exercise.
- **Leave a break early:** double-click very quickly in the centre of the screen. Both clicks must land within
  150 ms (a normal double-click is too slow), inside a circle about a third of the screen height wide.
- `Ctrl+Alt+Del` always works: Windows does not let any program block it.

Settings are stored in `%AppData%\EyeSafe\settings.json`.

| Argument | Effect |
| --- | --- |
| `--silent` | Start in the tray without opening Settings (used at Windows start-up) |
| `--break` | Start a break now, also when EyeSafe is already running |

## Building

Needs the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) or later, not Visual Studio.
Double-click a `.cmd` file, or right-click a `.ps1` file and choose *Run with PowerShell*.

| Script in `Scripts` | What it does |
| --- | --- |
| `Publish` | Raises the version and compiles a stand-alone `EyeSafe.exe` into `Publish` |
| `PullAndPublish` | Pulls `main`, publishes, commits and tags the version, pushes, removes obsolete files |
| `RemoveObsoleteFiles` | Deletes `bin`, `obj`, `.vs` and everything listed in `ObsoleteFiles.txt` |

Each successful build raises the minor version (1.4 → 1.5). Add `-Major` for a major version (1.4 → 2.0),
and `-NoPause` to skip "Press any key to exit".

Run the tests with `dotnet test Sources/EyeSafe.Tests`.

## Folders

- `EyeSafe.sln`: solution
- `Sources`: application, tests and the version number (`Directory.Build.props`)
- `Scripts`: build scripts
- `Publish`: build output, created by the `Publish` script and not part of Git

Vibe Coded by Softsingh
