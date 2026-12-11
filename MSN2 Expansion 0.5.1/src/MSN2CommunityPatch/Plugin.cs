using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using MSN2CommunityPatch.Controls;
using MSN2CommunityPatch.Fixes;
using MSN2CommunityPatch.Graphics;
using UnityEngine;

namespace MSN2CommunityPatch
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "senjuwoo.msn2.communitypatch";
        public const string Name = "MSN2 Community Patch";
        public const string Version = "0.5.1";

        internal static ManualLogSource Log;
        internal static Harmony Harmony;
        internal static ConfigEntry<bool> VerboseLog;
        internal static ConfigEntry<bool> AgentBridgeEnabled;
        internal static ConfigEntry<float> HitchThresholdMs;
        internal static ConfigEntry<bool> LoopTiming;
        internal static ConfigEntry<float> InterruptTimeoutSeconds;
        internal static ConfigEntry<bool> TheftSpots;
        internal static ConfigFile Cfg;

        private void Awake()
        {
            Log = Logger;
            Cfg = Config;
            VerboseLog = Config.Bind("Debug", "VerboseLog", false, "Log resolved config, state changes and hitches in detail.");
            AgentBridgeEnabled = Config.Bind("Debug", "AgentBridge", false, "Poll BepInEx/MSN2/agent/cmd.txt for diagnostic/test commands (local file only).");
            LoopTiming = Config.Bind("Debug", "PlayerLoopTiming", false, "Time every engine player-loop phase; with VerboseLog, hitches name the slow phase. Small CPU cost.");
            HitchThresholdMs = Config.Bind("Debug", "HitchThresholdMs", 100f, "Frames slower than this are logged as hitches when VerboseLog is on.");
            var houseHud = Config.Bind("Fixes", "HouseHudExceptionSpam", true, "Fix the per-frame 'CurrentHouseDataSO is null' exception and wrong resident portraits.");
            var interrupt = Config.Bind("Fixes", "NpcInterruptTimeout", true, "Stop NPCs freezing forever when an action ignores an interrupt (traps, police, sex).");
            var wardrobe = Config.Bind("Fixes", "WardrobeTween", true, "Fix hiding in / leaving a wardrobe throwing the player across the map at low frame rates.");
            TheftSpots = Config.Bind("Fixes", "TheftSpots", true, "Keep theft tasks and Expansion souvenirs off the 12 spawn points that sit inside furniture and can never be reached.");
            var controls = Config.Bind("Fixes", "KeyRemapping", true, "Makes Settings > Controls rebindable (click a key, press the new one) (saved in config/senjuwoo.msn2.bindings.json).");
            var sleepingEyes = Config.Bind("Fixes", "SleepingEyes", true, "A sleeping girl keeps her eyes closed in every animation (e.g. sex while she sleeps), closes them while lying down and opens them while getting up (those two animations' face curves point at a mesh name the girls do not have).");
            var faceAliases = Config.Bind("Fixes", "SleepingEyesMeshNames", "Catara Mesh.002", "Misnamed face-animation targets redirected to the girl's own face, comma separated. 'Catara Mesh.002' = the bed animations (and standing up from a chair front-on). Adding 'Catara Mesh' also brings back the facial expressions of 18 more animations (toilet, undressing, workouts, scared, some sex scenes; their eyes already work); not tested yet.");
            var sexNoPanic = Config.Bind("Fixes", "SexPartnerNoPanic", true, "Your partner in a sex scene cannot be alarmed into panicking until the scene is over (a panic mid-scene left the player stuck in the scene forever).");
            InterruptTimeoutSeconds = Config.Bind("Fixes", "NpcInterruptTimeoutSeconds", 8f, new ConfigDescription("Seconds to wait for an NPC action to acknowledge an interrupt.", new AcceptableValueRange<float>(2f, 60f)));
            GraphicsTuner.Bind(Config);
            PerfTweaks.Bind(Config);

            Log.LogInfo($"{Name} {Version} | Unity {Application.unityVersion} | {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} | {SystemInfo.processorType}");
            Harmony = new Harmony(Guid);
            TryApply("HouseHud", houseHud.Value, () => HouseHudFix.Apply(Harmony));
            TryApply("InterruptTimeout", interrupt.Value, () => InterruptTimeoutFix.Apply(Harmony));
            TryApply("WardrobeTween", wardrobe.Value, () => WardrobeTweenFix.Apply(Harmony));
            TryApply("KeyRemapping", controls.Value, () => { KeyBindings.Apply(Harmony); ControlsPage.Apply(Harmony); });
            TryApply("SleepingEyes", sleepingEyes.Value, () => FaceCurveFix.Apply(Harmony, faceAliases.Value));
            TryApply("SexPartnerNoPanic", sexNoPanic.Value, () => SexPanicFix.Apply(Harmony));
            if (VerboseLog.Value)
                foreach (var kv in Config) Log.LogInfo($"[cfg] {kv.Key.Section}.{kv.Key.Key} = {kv.Value.BoxedValue}");

            var go = new GameObject("MSN2CommunityPatch");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<FrameMonitor>();
            go.AddComponent<GraphicsTuner>();
            go.AddComponent<SceneRuntime>();
            if (AgentBridgeEnabled.Value) { go.AddComponent<AgentBridge>(); AgentWorld.Register(); AgentAI.Register(); AgentProbes.Register(); }
        }

        private static void TryApply(string name, bool enabled, Action apply)
        {
            if (!enabled) { Log.LogInfo($"[fix] {name} disabled in config"); return; }
            try { apply(); }
            catch (Exception e) { Log.LogError($"[fix] {name} failed to apply, vanilla behaviour kept: {e}"); }
        }
    }
}
