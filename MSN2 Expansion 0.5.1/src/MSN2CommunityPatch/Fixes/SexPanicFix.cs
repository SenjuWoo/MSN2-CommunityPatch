using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.AI;
using Game.Entities;
using Game.Sex;
using HarmonyLib;
using NodeCanvas.Framework;
using UnityEngine;

namespace MSN2CommunityPatch.Fixes
{
    // [Fixes] SexPartnerNoPanic: the partner in a sex scene cannot be alarmed into panicking until the scene is over.
    //
    // SexController pauses the partner's behaviour graph and her hearing (NoiseReceiver) for the scene, but not the rest
    // of her AIAlertController: her eyes (the player is right in front of her), a touch, or noise can still reach
    // StartAlertState, which interrupts her and switches her to the alert graph (Terrified, fleeing); when the police
    // leave, CalmAllNPCs sends her back to her schedule. The scene does not notice. Finishing then calls
    // EndSexAsync(success): it closes the sex UI (and its exit button), sets the "Cum" trigger and awaits her
    // OnAnimationClipFinished event with no timeout. She is not in a sex state any more, so the event never comes:
    // IsInSex stays true, the sex camera and input stay on, and the player is stuck for good.
    //
    // 1. From StartSexAsync until the scene has ended, StartAlertState and NoiseAlertChanged do nothing for the partner,
    //    and her eyes are paused like her hearing; afterwards her eyes are restored and their alert meter reset.
    // 2. Backstop: the wait for her cum animation also ends if her behaviour graph is switched anyway, or after
    //    CumWaitSeconds (the longest cum clip is 4 s).
    public static class SexPanicFix
    {
        private const float CumWaitSeconds = 10f;
        private const float StartWindowSeconds = 10f;   // StartSexAsync awaits (tool switch) before IsInSex turns on
        private static readonly AccessTools.FieldRef<SexController, AIActorEntity> PartnerRef = AccessTools.FieldRefAccess<SexController, AIActorEntity>("_aiEntity");

        private static AIActorEntity _partner;          // shielded actor (scene starting or running)
        private static float _startedAt;
        private static bool _sceneSeen, _eyesWereRunning, _loggedBlock;
        private static Graph _sceneGraph;

        public static void Apply(Harmony h)
        {
            var start = AccessTools.Method(typeof(SexController), nameof(SexController.StartSexAsync));
            var update = AccessTools.Method(typeof(SexController), "Update");
            var anims = AccessTools.Method(typeof(SexController), "EndSexAnimations");
            var alert = AccessTools.Method(typeof(AIAlertController), "StartAlertState");
            var noise = AccessTools.Method(typeof(AIAlertController), "NoiseAlertChanged");
            if (start == null || update == null || anims == null || alert == null || noise == null) { Plugin.Log.LogWarning("[fix] SexPartnerNoPanic: SexController/AIAlertController members not found; skipped"); return; }
            h.Patch(start, prefix: new HarmonyMethod(typeof(SexPanicFix), nameof(StartPrefix)));
            h.Patch(update, postfix: new HarmonyMethod(typeof(SexPanicFix), nameof(UpdatePostfix)));
            h.Patch(anims, postfix: new HarmonyMethod(typeof(SexPanicFix), nameof(AnimsPostfix)));
            h.Patch(alert, prefix: new HarmonyMethod(typeof(SexPanicFix), nameof(AlertPrefix)));
            h.Patch(noise, prefix: new HarmonyMethod(typeof(SexPanicFix), nameof(AlertPrefix)));
            Plugin.Log.LogInfo($"[fix] SexPartnerNoPanic active (partner cannot be alerted during a sex scene; cum wait max {CumWaitSeconds:F0}s)");
        }

        public static string State => _partner ? $"{_partner.ActorID} (scene {(_sceneSeen ? "running" : "starting")})" : "none";

        private static void StartPrefix(SexController __instance, AIActorEntity aiEntity)
        {
            if (__instance.IsInSex || !aiEntity) return;   // vanilla throws "already in sex"
            EndShield();
            _partner = aiEntity;
            _startedAt = Time.unscaledTime;
            _sceneSeen = false;
            _loggedBlock = false;
            if (aiEntity.AIAlertController && aiEntity.AIAlertController.EyesSensor)
            {
                var eyes = aiEntity.AIAlertController.EyesSensor;
                _eyesWereRunning = eyes.IsRunning;
                eyes.IsRunning = false;   // the player stands right in front of her for the whole scene
            }
        }

        private static void UpdatePostfix(SexController __instance)
        {
            try
            {
                if (!_partner) return;
                if (__instance.IsInSex)
                {
                    if (!_sceneSeen)
                    {
                        _sceneSeen = true;
                        var owner = _partner.AiFsmController ? _partner.AiFsmController.FsmOwner : null;
                        _sceneGraph = owner ? owner.graph : null;
                    }
                    return;
                }
                // not in sex: either the scene ended, or StartSexAsync failed before turning it on
                if (_sceneSeen || Time.unscaledTime - _startedAt > StartWindowSeconds) EndShield();
            }
            catch (Exception e) { Plugin.Log.LogError($"[fix] SexPartnerNoPanic: {e.Message}"); }
        }

        private static void EndShield()
        {
            var ai = _partner;
            _partner = null;
            _sceneSeen = false;
            _sceneGraph = null;
            if (!ai || !ai.AIAlertController || !ai.AIAlertController.EyesSensor) return;
            var eyes = ai.AIAlertController.EyesSensor;
            eyes.ResetToDefaults();   // no alert carried over from the scene
            eyes.IsRunning = _eyesWereRunning;
        }

        // StartAlertState(EyeSensorTarget) and NoiseAlertChanged((float, float)): skipped for the shielded partner
        private static bool AlertPrefix(AIAlertController __instance)
        {
            if (!_partner || __instance != _partner.AIAlertController) return true;
            if (__instance.EyesSensor) __instance.EyesSensor.ResetToDefaults();   // keep her eyes able to alert after the scene
            if (!_loggedBlock)
            {
                _loggedBlock = true;
                Plugin.Log.LogInfo($"[fix] SexPartnerNoPanic: alert on {_partner.ActorID} ignored during the sex scene");
            }
            return false;
        }

        private static void AnimsPostfix(SexController __instance, CancellationToken cancellationToken, ref UniTask __result)
        {
            __result = GuardCumWait(__result, PartnerRef(__instance), cancellationToken);
        }

        private static async UniTask Quiet(UniTask t)
        {
            try { await t; }
            catch (OperationCanceledException) { }
        }

        private static bool LeftScene(AIActorEntity ai)
        {
            if (!ai) return true;
            var owner = ai.AiFsmController ? ai.AiFsmController.FsmOwner : null;
            return owner && _sceneGraph != null && owner.graph != _sceneGraph;
        }

        private static async UniTask GuardCumWait(UniTask original, AIActorEntity ai, CancellationToken ct)
        {
            int won;
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                var left = Quiet(UniTask.WaitUntil(() => LeftScene(ai), PlayerLoopTiming.Update, cts.Token));
                var cap = Quiet(UniTask.Delay(TimeSpan.FromSeconds(CumWaitSeconds), DelayType.DeltaTime, PlayerLoopTiming.Update, cts.Token));
                won = await UniTask.WhenAny(original, left, cap);
                cts.Cancel();
            }
            if (won == 0 || ct.IsCancellationRequested) return;
            Plugin.Log.LogWarning($"[fix] SexPartnerNoPanic: {(ai ? ai.ActorID.ToString() : "?")} {(won == 1 ? "left the scene (behaviour switched)" : $"cum animation did not finish in {CumWaitSeconds:F0}s")}; ending the scene anyway");
            if (ai && ai.Animator) ai.Animator.ResetTrigger("Cum");   // not consumed outside a sex state
        }
    }
}
