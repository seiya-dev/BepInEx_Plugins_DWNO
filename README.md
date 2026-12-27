# BepInEx plugins for Digimon World: Next Order

Personal BepInEx plugins for Digimon World: Next Order

## Plugins

| Plugin | Description |
| --- | --- |
| [BigStats](BigStats/) | Raises the HP and MP caps to 999,999 and the STR, STA, WIS and SPD caps to 99,999. |
| [CriWareFix](CriWareFix/) | Prevents Unity warnings caused by invalid DontDestroyOnLoad calls on child objects. |
| [EvolutionDelay](EvolutionDelay/) | Adds a one-hour in-game cooldown between automatic digivolutions for each partner. |
| [ExtendedStatus](ExtendedStatus/) | Shows hidden stats, bonuses, remaining lifespan, and time until the minimum digivolution age on the Partner Status screen. |
| [FootPrintFix](FootPrintFix/) | Skips invalid footprint effects that cause array index errors during movement. |
| [InstantConstruction](InstantConstruction/) | Finishes town building upgrades immediately. |
| [LanguageSwitcher](LanguageSwitcher/) | Adds a Text Language option to System Settings so you can switch the interface language without restarting. |
| [MaterialStack](MaterialStack/) | Stacks up to 999 identical materials per slot in the material bag. |
| [NoFatigue](NoFatigue/) | Keeps both partners at zero fatigue, including after training and battles. |
| [OfflineDimensionalBox](OfflineDimensionalBox/) | Keeps gifts, prize exchange and daily quests available offline. Prize rotation and daily quests use the local date. |
| [ShaderFix](ShaderFix/) | Removes the empty BB_Toon/Basic Outline shader variant in memory to prevent Unity warnings. |
| [SleepSave](SleepSave/) | Adds Sleep + Save to the Care and Camp menus. A successful sleep saves the game to a separate fourth slot. |
| [TrainingBonus](TrainingBonus/) | Makes every slot on the training roulette a winning slot. |

## Installation

1. Install BepInEx 6 for Unity IL2CPP (Windows x64). Launch the game once to generate the interop assemblies, then close it.
2. Download the DLLs you want from the **Assets** section of the [latest release](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/latest).
3. Remove older versions of the same plugins, then copy the downloaded DLLs into `BepInEx/plugins` in the game folder.

## Building from source

Use PowerShell 7.2 or newer. The build uses the assemblies from your local game and BepInEx installation.

To reuse your game path, create a file named `.env` next to `Build.ps1`. Set `GAME_PATH` to the folder containing `Digimon World Next Order.exe`.

```dotenv
GAME_PATH="C:\Games\SteamLibrary\steamapps\common\Digimon World Next Order"
```

If the file or path is missing or empty, the script prompts for the game folder on every run. Entering a path at the prompt does not save it. Git ignores the local `.env` file.

Run the following command from the repository root.

```powershell
pwsh -File ./Build.ps1
```

The script creates a local `_ReleaseBuild` folder in the repository root and writes all plugin DLLs there. Git ignores this folder. Each filename includes the project version, for example `BigStats-1.0.0.dll`. The build leaves installed plugins unchanged.
