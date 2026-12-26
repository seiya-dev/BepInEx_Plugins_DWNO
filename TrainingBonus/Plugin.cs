using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Slot = ParameterTrainingData.TrainingRouletteIndex;

namespace TrainingBonus;

[BepInPlugin(Id, "TrainingBonus", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.TrainingBonus";

    public override void Load()
    {
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        Log.LogInfo("Training bonus roulette ready.");
    }

    // The game shuffles this list before assigning icons and hit flags.
    [HarmonyPatch(typeof(uTrainingPanelBonus), "GetPlaceDataList")]
    [HarmonyPostfix]
    static void FillBonusSlots(Il2CppSystem.Collections.Generic.List<int> __result)
    {
        if (__result == null) return;
        int count = __result.Count;
        for (int i = 0; i < count; i++)
        {
            if (__result[i] == (int)Slot.Lose)
                __result[i] = (int)Slot.Win;
        }
    }
}
