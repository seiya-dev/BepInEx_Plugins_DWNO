using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace DWNOFixes;

[BepInPlugin(Id, "DWNOFixes", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
[BepInDependency(CriWare, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(FootPrint, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(Physics, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(Shader, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.DWNOFixes";
    const string CriWare = "SeiyaDev.DWNO.CriWareFix";
    const string FootPrint = "SeiyaDev.DWNO.FootPrintFix";
    const string Physics = "SeiyaDev.DWNO.PhysicsFix";
    const string Shader = "SeiyaDev.DWNO.ShaderFix";

    public override void Load()
    {
        Install(CriWare, CriWareFix.Patches.Install);
        Install(FootPrint, FootPrintFix.Patches.Install);
        Install(Physics, PhysicsFix.Patches.Install);
        Install(Shader, ShaderFix.Patches.Install);
    }

    // Load standalone plugins first so an old DLL cannot double-patch a method.
    void Install(string legacyId, Action<Harmony, BasePlugin> install)
    {
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(legacyId))
        {
            Log.LogWarning($"Skipping {legacyId} because its standalone plugin is loaded.");
            return;
        }

        try
        {
            install(new Harmony(legacyId), this);
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to initialize {legacyId}. {ex}");
        }
    }
}
