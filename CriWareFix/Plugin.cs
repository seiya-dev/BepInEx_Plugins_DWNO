using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CriWareFix;

[BepInPlugin(Id, "CriWareFix", "1.0.1")]
[BepInProcess("Digimon World Next Order.exe")]
[HarmonyPatch(typeof(Object), nameof(Object.DontDestroyOnLoad), new System.Type[] { typeof(Object) })]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.CriWareFix";

    public override void Load()
    {
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        Log.LogInfo("DontDestroyOnLoad guard ready.");
    }

    [HarmonyPrefix]
    static bool AllowPersistence(Object __0)
    {
        if (!__0) return true;
        var target = __0.TryCast<GameObject>();
        if (!target) return true;

        // Only skip calls Unity rejects on these direct children of scene roots.
        var expectedRoot = target.name switch
        {
            "CriWareErrorHandler" or "CriWareLibraryInitializer" => "CRI(Clone)",
            "Item_Window" => "UI Root",
            _ => null
        };
        if (expectedRoot == null) return true;
        var parent = target.transform.parent;
        return !parent || parent.parent != null || parent.name != expectedRoot;
    }
}
