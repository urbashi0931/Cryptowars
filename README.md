# CryptoWars

CryptoWars is a single-player C# console game built with .NET 8. The four campaign missions cover hash collisions, the birthday paradox, digital signatures, and blockchain verification. You can also run experiments or practice against a computer opponent without changing your campaign XP.

## Quick start

Install the **.NET 8 SDK**. If you downloaded a ZIP, extract it first. Open a terminal in the folder containing `CryptoWars.csproj` and `CryptoWars.sln`.

| Task | Command |
| --- | --- |
| Check installed SDKs | `dotnet --list-sdks` |
| Build the game | `dotnet build CryptoWars.sln` |
| Start the game | `dotnet run --project CryptoWars.csproj` |
| Run all automated checks | `dotnet run --project CryptoWars.csproj -- --self-test` |

The run commands build the project automatically. You can skip the separate build step.

## Run the game

### Visual Studio on Windows

1. Open Visual Studio and select **File → Open → Project/Solution**.
2. Select `CryptoWars.sln`.
3. Press **Ctrl + F5** to run without debugging.
4. At the main menu, type `1` and press **Enter** to open the campaign. Choose `1` again to start Hash Collision Hunter.

### Terminal or PowerShell

Run this command from the project folder.

```sh
dotnet run --project CryptoWars.csproj
```

Enter a menu number and press **Enter**. Complete each mission to unlock the next one. Enter `0` at the main menu to save and exit.

| Option | Action |
| --- | --- |
| 1 | Play the four campaign missions |
| 2 | Run a birthday experiment in the Experiment Lab |
| 3 | View XP, rank, and completed missions |
| 4 | Read the cryptography field notes |
| 5 | Practice against the computer on Easy, Medium, or Hard |
| 6 | Start a new game after confirming the progress reset |
| 0 | Save and exit |

## Run the automated tests

Exit the game first. In Visual Studio, open **View → Terminal**, or use a separate terminal in the project folder.

```sh
dotnet run --project CryptoWars.csproj -- --self-test
```

The first `--` passes the remaining argument to CryptoWars. The `--self-test` flag starts the built-in test runner in `BattleSelfTests.cs`. It runs automatically without player input. No additional test framework is required.

### Read the results

Each check prints `[PASS]` or `[FAIL]`. A successful run of this version includes these two summary lines at different points in the output.

```text
Isolated integration: 6 passed, 0 failed.
26 passed, 0 failed.
```

The six integration checks run in a temporary copy of the game. The main runner counts that group as one of its 26 checks. The suite covers campaign logic, blockchain validation, computer-controlled defense, player profiles, XP reset, and CSV logging.

If a check fails, look for the first `[FAIL]` line and its error message. The runner returns exit code `0` on success and `1` on test failure. In PowerShell, run `$LASTEXITCODE` immediately after the test command to see the result.

## Saved progress

The game stores data beside the compiled application. A default Debug run uses these paths relative to the project folder.

| File | Contents |
| --- | --- |
| `bin/Debug/net8.0/Data/player.json` | Campaign XP and completed missions |
| `bin/Debug/net8.0/Data/experiments.csv` | Experiment and practice history |

**Resetting progress** clears XP and completed missions after confirmation. It keeps the experiment log. The automated tests use temporary files and leave your saved progress and history unchanged.

## Troubleshooting

| Problem | What to do |
| --- | --- |
| The terminal cannot find `dotnet` | Install the .NET 8 SDK, reopen the terminal, and run `dotnet --list-sdks`. |
| The project file cannot be found | Open the folder containing `CryptoWars.csproj`. In PowerShell, use `Get-ChildItem *.csproj` to confirm you are in the right folder. |
| Visual Studio shows “Select Startup Item” | Open `CryptoWars.sln`. If needed, right-click **CryptoWars** in Solution Explorer and choose **Set as Startup Project**. |
| The build reports that CryptoWars is in use | Exit the running game or stop debugging with **Shift + F5**, then retry. |
| The game menu opens instead of the tests | Copy the full test command, including the space between `--` and `--self-test`. |
