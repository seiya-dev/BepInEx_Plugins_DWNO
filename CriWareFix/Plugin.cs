using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CriWareFix;

[BepInPlugin(Id, "CriWareFix", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
[HarmonyPatch(typeof(Object), nameof(Object.DontDestroyOnLoad), new System.Type[] { typeof(Object) })]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.CriWareFix";

    public override void Load()
    {
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        Log.LogInfo("CRIWARE child object guard ready.");
    }

    [HarmonyPrefix]
    static bool AllowPersistence(Object __0)
    {
        // Unity rejects these two calls on children. Leave the lifetime of the
        // parent and the separate CRIWARE manager entirely under game control.
        if (!__0) return true;
        var target = __0.TryCast<GameObject>();
        if (!target) return true;
        var name = target.name;
        if (name != "CriWareErrorHandler" && name != "CriWareLibraryInitializer")
            return true;

        var parent = target.transform.parent;
        return !parent || parent.name != "CRI(Clone)" || parent.parent != null;
    }
}
