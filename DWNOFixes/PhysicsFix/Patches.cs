using System;
using System.Collections.Generic;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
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
        harmony.PatchAll(typeof(BundleColliders));
        plugin.AddComponent<PartnerRecovery>();
        harmony.PatchAll(typeof(Navigation));
        log.LogInfo("NavMesh stop, ResetPath and partner placement guards ready.");
#if DEBUG_LOGS
        harmony.PatchAll(typeof(NavigationTrace));
        harmony.PatchAll(typeof(DarkSpiritTrace));
        log.LogInfo("Dark Spirit lifecycle diagnostics enabled.");
#endif
    }

    // Fix serialized sizes before Unity creates the physics shapes.
    static class BundleColliders
    {
        [HarmonyPrefix, HarmonyPatch(typeof(AssetBundle), nameof(AssetBundle.LoadFromMemoryAsync),
            new Type[] { typeof(Il2CppStructArray<byte>) })]
        static void BeforeLoad(Il2CppStructArray<byte> __0)
        {
            if (__0 == null) return;
            try
            {
                var asset = BoxColliderFix.Apply(__0.AsSpan());
#if DEBUG_LOGS
                if (asset != null)
                    log.LogInfo($"Corrected negative BoxCollider sizes in {asset}.");
#endif
            }
            catch (Exception ex) { Report(ex); }
        }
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
    // OnDestroy clears m_rigidBody. Keep only IDs so a disabled or destroyed
    // projectile can still be matched to the Rigidbody setter logs.
    static class DarkSpiritTrace
    {
        static readonly Dictionary<int, int> bodies = new();
        static bool traceWarned;

        [HarmonyPostfix, HarmonyPatch(typeof(DigimonCollision), "OnEnable")]
        static void Enabled(DigimonCollision __instance) => Record(__instance, "OnEnable");

        [HarmonyPrefix, HarmonyPatch(typeof(DigimonCollision), "OnCollisionEnter")]
        static void Hit(DigimonCollision __instance, Collision __0) => Record(__instance, "OnCollisionEnter", __0);

        [HarmonyPrefix, HarmonyPatch(typeof(DigimonCollision), "Disappearance")]
        static void Vanishing(DigimonCollision __instance) => Record(__instance, "Disappearance");

        [HarmonyPrefix, HarmonyPatch(typeof(DigimonCollision), "OnDisable")]
        static void Disabled(DigimonCollision __instance) => Record(__instance, "OnDisable");

        [HarmonyPrefix, HarmonyPatch(typeof(DigimonCollision), "OnDestroy")]
        static void Destroyed(DigimonCollision __instance) => Record(__instance, "OnDestroy");

        static void Record(DigimonCollision effect, string action, Collision hit = null)
        {
            try
            {
                int component = effect.GetInstanceID();
                if (action == "OnEnable")
                {
                    var rb = effect.m_rigidBody;
                    if (!rb || !rb.name.StartsWith("Dark Spirit", StringComparison.Ordinal)) return;
                    bodies[component] = rb.GetInstanceID();
                }
                if (!bodies.TryGetValue(component, out int id)) return;
                if (action == "OnDestroy") bodies.Remove(component);

                var body = effect.m_rigidBody;
                string state = body
                    ? $"kinematic={body.isKinematic} mode={body.collisionDetectionMode} pending={switched.Exists(entry => entry.body == body)}"
                    : "body=gone";
                string target = hit != null && hit.gameObject ? $" hit={hit.gameObject.name}" : "";
                log.LogInfo($"Dark Spirit id={id} {action} frame={Time.frameCount} {state} " +
                    $"delay={effect.m_enableTime:F3} life={effect.m_life:F3}{target}");
            }
            catch (Exception ex)
            {
                if (traceWarned) return;
                traceWarned = true;
                log.LogWarning($"Dark Spirit trace failed on {action}: {ex.Message}");
            }
        }
    }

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
            log.LogInfo($"{__instance.name} id={__instance.GetInstanceID()} before kinematic: {mode} -> {__instance.collisionDetectionMode} frame={Time.frameCount}");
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
            log.LogInfo($"{__instance.name} id={__instance.GetInstanceID()} dynamic: {__instance.collisionDetectionMode} frame={Time.frameCount}");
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
