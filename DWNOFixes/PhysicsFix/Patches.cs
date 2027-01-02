using System;
using System.Collections.Generic;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.AI;

namespace DWNOFixes.PhysicsFix;

[HarmonyPatch(typeof(Rigidbody), "set_isKinematic", new Type[] { typeof(bool) })]
public static class Patches
{
    static readonly List<(Rigidbody body, CollisionDetectionMode original)> switched = new();
    static ManualLogSource log;
    static bool warned;

    internal static void Install(Harmony harmony, BasePlugin plugin)
    {
        log = plugin.Log;
        harmony.PatchAll(typeof(Patches));
        log.LogInfo("Attack collision fix ready.");
        plugin.AddComponent<PartnerRecovery>();
        harmony.PatchAll(typeof(Navigation));
        log.LogInfo("NavMesh stop, ResetPath and partner placement guards ready.");
#if DEBUG_LOGS
        harmony.PatchAll(typeof(NavigationTrace));
#endif
    }

    // Only retry enables that we deferred. Let the game keep full control
    // of agents it disables for obstacles, scripted poses or scene changes.
    public sealed class PartnerRecovery : MonoBehaviour
    {
        static readonly List<CharacterMove> waiting = new();
        float nextCheck;

        public PartnerRecovery(IntPtr ptr) : base(ptr) { }

        internal static void Cancel(CharacterMove move)
        {
            if (waiting.Count > 0) waiting.RemoveAll(m => !m || m == move);
        }

        internal static void Defer(CharacterMove move)
        {
            Cancel(move);
            var obstacle = move.m_obstacle;
            if (move.isActiveAndEnabled && (!obstacle || !obstacle.enabled))
                waiting.Add(move);
        }

        public void Update()
        {
            if (waiting.Count == 0 || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.25f;
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var move = waiting[i];
                try
                {
                    if (move && move.isActiveAndEnabled && move.m_agent && !move.m_agent.enabled &&
                        (!move.m_obstacle || !move.m_obstacle.enabled) && move.m_Transform)
                    {
                        // Only resume at the current position. Never warp back
                        // to an old target after the player changes locations.
                        var pos = move.m_Transform.position;
                        if (!NavMesh.SamplePosition(pos, out _, 0.25f, NavMesh.AllAreas)) continue;
                        move.m_agent.enabled = true;
                        move.m_OnNavMesh = move.m_agent.isOnNavMesh;
#if DEBUG_LOGS
                        NavigationTrace.Describe(move.m_agent, "Retried partner enable");
#endif
                    }
                }
                catch (Exception ex) { Report(ex); }
                waiting.RemoveAt(i);
            }
        }
    }

    static class Navigation
    {
        // enabled alone does not guarantee that the agent has joined the mesh.
        [HarmonyPrefix, HarmonyPatch(typeof(NavMeshAgent), "set_isStopped", new Type[] { typeof(bool) })]
        static bool BeforeStop(NavMeshAgent __instance, bool __0) =>
            !__0 || CanUsePath(__instance, "Skipped stop");

        [HarmonyPrefix, HarmonyPatch(typeof(NavMeshAgent), nameof(NavMeshAgent.ResetPath))]
        static bool BeforeReset(NavMeshAgent __instance) =>
            CanUsePath(__instance, "Skipped ResetPath");

        static bool CanUsePath(NavMeshAgent agent, string operation)
        {
            try
            {
                if (!agent) return false;
                if (agent.isActiveAndEnabled && agent.isOnNavMesh) return true;
            }
            catch (Exception ex) { Report(ex); return true; }
#if DEBUG_LOGS
            NavigationTrace.Describe(agent, operation);
#endif
            return false;
        }

        // Restrict off-mesh handling to initialized field partners. Never
        // snap a scripted position to a different ledge or another floor.
        static bool IsPartner(CharacterMove move)
        {
            var t = move.m_Transform;
            return t && t.name == "PartnerPrefab" && t.parent && t.parent.name == "Partners"
                && move.m_agent;
        }

        static bool HasMesh(Vector3 position) =>
            NavMesh.SamplePosition(position, out _, 3f, NavMesh.AllAreas);

        [HarmonyPrefix, HarmonyPatch(typeof(CharacterMove), "OnDisable")]
        static void BeforeDisable(CharacterMove __instance) => PartnerRecovery.Cancel(__instance);

        [HarmonyPrefix, HarmonyPatch(typeof(CharacterMove), nameof(CharacterMove.SetPositionForce))]
        static void BeforeForcedPlacement(CharacterMove __instance) => PartnerRecovery.Cancel(__instance);

        [HarmonyPrefix, HarmonyPatch(typeof(CharacterMove), nameof(CharacterMove.WarpPosition))]
        static bool BeforeWarp(CharacterMove __instance, Vector3 __0)
        {
            try
            {
                PartnerRecovery.Cancel(__instance);
                if (!IsPartner(__instance) || HasMesh(__0)) return true;
                // The game's off-mesh placement preserves the requested point,
                // resets knockback and stops the agent before moving the transform.
                __instance.SetPositionForce(__0);
                PartnerRecovery.Defer(__instance);
#if DEBUG_LOGS
                NavigationTrace.Describe(__instance.m_agent, "Off-mesh SetPositionForce");
#endif
                return false;
            }
            catch (Exception ex) { Report(ex); return true; }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(CharacterMove), "OnEnable")]
        static bool BeforeEnable(CharacterMove __instance)
        {
            try
            {
                if (!IsPartner(__instance)) return true;
                var obstacle = __instance.m_obstacle;
                if (obstacle && obstacle.enabled) return true; // Game already leaves the agent disabled.
                var t = __instance.m_Transform;
                if (HasMesh(t.position) || t.childCount == 0) return true;
                // Preserve OnEnable's child cache but defer the invalid enable.
                __instance.m_TransformChild = t.GetChild(0);
                __instance.m_agent.enabled = false;
                __instance.m_OnNavMesh = false;
                PartnerRecovery.Defer(__instance);
#if DEBUG_LOGS
                NavigationTrace.Describe(__instance.m_agent, "Deferred off-mesh enable");
#endif
                return false;
            }
            catch (Exception ex) { Report(ex); return true; }
        }
    }

#if DEBUG_LOGS
    static class NavigationTrace
    {
        static int samples;

        [HarmonyPostfix, HarmonyPatch(typeof(CharacterMove), "OnEnable")]
        static void AfterEnable(CharacterMove __instance) => Check(__instance, "OnEnable");

        [HarmonyPostfix, HarmonyPatch(typeof(CharacterMove), "WarpPosition")]
        static void AfterWarp(CharacterMove __instance) => Check(__instance, "WarpPosition");

        static void Check(CharacterMove __instance, string operation)
        {
            try
            {
                var agent = __instance.m_agent;
                if (agent && agent.isActiveAndEnabled && !agent.isOnNavMesh)
                    Describe(agent, operation);
            }
            catch (Exception ex) { Report(ex); }
        }

        internal static void Describe(NavMeshAgent agent, string operation)
        {
            if (samples >= 40) return;
            try
            {
                var t = agent.transform;
                var position = t.position;
                var path = t.name;
                while (t.parent) { t = t.parent; path = t.name + "/" + path; }
                var nearby = NavMesh.SamplePosition(position, out var hit, 3f, NavMesh.AllAreas)
                    ? $"{hit.distance:F2} at {hit.position}" : "none within 3 units";
                samples++;
                log.LogInfo($"NavMesh frame={Time.frameCount} {operation} {agent.gameObject.scene.name}/{path} " +
                    $"id={agent.GetInstanceID()} active={agent.isActiveAndEnabled} position={position} nearest={nearby}");
            }
            catch (Exception ex) { Report(ex); }
        }
    }
#endif

    // DigimonCollision.OnEnable switches to kinematic before Update releases
    // the projectile. Continuous must be replaced before Unity sees that flag.
    [HarmonyPrefix]
    static void Before(Rigidbody __instance, bool __0)
    {
        if (!__0) return;
        try
        {
            if (!__instance) return;
            var mode = __instance.collisionDetectionMode;
            if (mode != CollisionDetectionMode.Continuous &&
                mode != CollisionDetectionMode.ContinuousDynamic) return;
            var parent = __instance.transform.parent;
            if (!parent || parent.name != "DamageEffects")
            {
#if DEBUG_LOGS
                log.LogInfo($"Outside DamageEffects: {parent?.name}/{__instance.name} mode={mode}");
#endif
                return;
            }

            switched.RemoveAll(entry => !entry.body || entry.body == __instance);
            __instance.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            switched.Add((__instance, mode));
#if DEBUG_LOGS
            log.LogInfo($"{__instance.name} id={__instance.GetInstanceID()} before kinematic: {mode} -> {__instance.collisionDetectionMode}");
#endif
        }
        catch (Exception ex) { Report(ex); }
    }

    // Restore only bodies changed by this plugin and only once dynamic again.
    [HarmonyPostfix]
    static void After(Rigidbody __instance, bool __0)
    {
        if (__0 || switched.Count == 0) return;
        try
        {
            if (!__instance || __instance.isKinematic) return;
            int index = switched.FindIndex(entry => entry.body == __instance);
            if (index < 0) return;
            var mode = switched[index].original;
            switched.RemoveAt(index);
            if (__instance.collisionDetectionMode != CollisionDetectionMode.ContinuousSpeculative) return;
            __instance.collisionDetectionMode = mode;
#if DEBUG_LOGS
            log.LogInfo($"{__instance.name} id={__instance.GetInstanceID()} dynamic: {__instance.collisionDetectionMode}");
#endif
        }
        catch (Exception ex) { Report(ex); }
    }

    static void Report(Exception ex)
    {
        if (warned) return;
        warned = true;
        log.LogWarning(ex.Message);
    }
}
