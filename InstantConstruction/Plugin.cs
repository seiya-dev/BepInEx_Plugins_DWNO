using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace InstantConstruction;

[BepInPlugin(GUID, PluginName, PluginVersion)]
[BepInProcess("Digimon World Next Order.exe")]
public class Plugin : BasePlugin
{
    internal const string GUID = "SeiyaDev.DWNO.InstantConstruction";
    internal const string PluginName = "InstantConstruction";
    internal const string PluginVersion = "1.0.0";

    public override void Load()
    {
        Harmony.CreateAndPatchAll(typeof(Plugin), GUID);
        Log.LogInfo($"{PluginName} {PluginVersion} loaded");
    }

    [HarmonyPatch(typeof(uConstructionPanelGradeUp.ConstructionTerm), "SetTerm")]
    [HarmonyPrefix]
    public static void SetTerm_Prefix(ref int day, ref float time)
    {
        day = 0;
        time = 0f;
    }

    // Only change the duration sent to the original construction order.
    [HarmonyPatch(typeof(uConstructionPanel), "SetGradeUpData")]
    [HarmonyPrefix]
    public static void SetGradeUpData_Prefix(ref float gradeUpTime)
    {
        if (gradeUpTime > 0f)
            gradeUpTime = 0f;
    }

    // Include pending orders from saves. Keep the native eligibility checks,
    // level change and completion event in the town loading sequence.
    [HarmonyPatch(typeof(MainGameManager), "IsStartTownGradeUpEvent")]
    [HarmonyPrefix]
    public static void IsStartTownGradeUpEvent_Prefix()
    {
        var order = StorageData.m_gradeUpData?.GetGradeUpDuringData();
        if (order != null && order.m_next_grade > order.m_current_grade_imp &&
            order.m_grade_up_time > 0f)
            order.m_grade_up_time = 0f;
    }
}
