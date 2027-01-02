# BepInEx plugins for Digimon World: Next Order

Personal BepInEx plugins for Digimon World: Next Order

## Plugins

| Plugin |  | Description |
| --- | --- | --- |
| [AgumonGigaShop](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/AgumonGigaShop-1.0.3.dll) | 1.0.3 | Makes all items in Agumon's expanded shop available year-round in Floatia. |
| [BigStats](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/BigStats-1.2.1.dll) | 1.2.1 | Raises the HP and MP caps to 999,999 and the STR, STA, WIS and SPD caps to 99,999. |
| [BlackGatomonFastTrade](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/BlackGatomonFastTrade-1.0.2.dll) | 1.0.2 | BlackGatomon buys complete pirate sets in batches and takes the entire stack when you select an individual item. The dialogue shows the total Bit earned. |
| [ControllerIcons](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/ControllerIcons-1.1.1.dll) | 1.1.1 | Set Icons to playstation (default), switch or xbox in BepInEx/config/ControllerIcons.cfg. Enable SwapConfirmCancel to confirm with Circle on PlayStation or A on Switch. Restart the game after changing settings. |
| [DWNOFixes](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/DWNOFixes-1.0.3.dll) | 1.0.3 | Corrects collision detection settings for attack effects and fixes negative BoxCollider widths on Bony Resort walls and the Celestial Chestnut pickup. Fixes partner navigation, footprint effects, audio and shader errors. Removes broken script references from light probes and prevents UI and audio warnings during scene changes. Keeps the mouse cursor visible and unlocked when the game is out of focus. |
| [EvolutionDelay](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/EvolutionDelay-1.0.0.dll) | 1.0.0 | Adds a one-hour in-game cooldown between automatic digivolutions for each partner. |
| [ExtendedStatus](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/ExtendedStatus-1.0.4.dll) | 1.0.4 | Shows hidden stats, bonuses, remaining lifespan, and time until the minimum digivolution age on the Partner Status screen. |
| [FieldGuidePlus](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/FieldGuidePlus-1.0.0.dll) | 1.0.0 | Shows defeated Digimon you have yet to raise in grayscale in the Field Guide. |
| [GameProgress](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/GameProgress-1.0.0.dll) | 1.0.0 | Adds Game Progress to the Tamer menu. Track story and side quests, town development and rewards, collections, map exploration and battle records. Use L/R to switch pages and up/down to browse details. |
| [InstantConstruction](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/InstantConstruction-1.0.0.dll) | 1.0.0 | Finishes town building upgrades immediately. |
| [LanguageSwitcher](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/LanguageSwitcher-1.0.6.dll) | 1.0.6 | Adds a Text Language option to System Settings so you can switch the interface language without restarting. Japanese is available in the language list. |
| [MaterialStack](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/MaterialStack-1.0.2.dll) | 1.0.2 | Stacks up to 999 identical materials per slot in the material bag. |
| [NoFatigue](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/NoFatigue-1.0.1.dll) | 1.0.1 | Keeps both partners at zero fatigue, including after training and battles. |
| [OfflineDimensionalBox](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/OfflineDimensionalBox-1.0.5.dll) | 1.0.5 | Keeps gifts, prize exchange and daily quests available offline. Prize rotation and daily quests use the local date. |
| [SleepSave](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/SleepSave-1.0.1.dll) | 1.0.1 | Adds Sleep + Save to the Care and Camp menus. A successful sleep saves the game to a separate fourth slot. |
| [TrainingBonus](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/TrainingBonus-1.0.0.dll) | 1.0.0 | Makes every slot on the training roulette a winning slot. |
| [TrainingGearExp](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/TrainingGearExp-1.0.0.dll) | 1.0.0 | Replaces training equipment progress bars with current and required EXP. Shows MAX at the highest level. |
| [UnifiedInventory](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/download/latest/UnifiedInventory-1.0.2.dll) | 1.0.2 | Shows Normal, Ingredient and Digivolution together in Items. Keeps separate Ingredient, Material and Valuable tabs. |

## Installation

1. Install BepInEx 6 for Unity IL2CPP (Windows x64). Launch the game once to generate the interop assemblies, then close it.
2. Download the DLLs you want from the **Assets** section of the [latest release](https://github.com/seiya-dev/BepInEx_Plugins_DWNO/releases/latest).
3. Remove older versions of the same plugins, then copy the downloaded DLLs into `BepInEx/plugins` in the game folder.

DWNOFixes replaces CriWareFix, FootPrintFix, PhysicsFix and ShaderFix. Remove their standalone DLLs before installing DWNOFixes.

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
