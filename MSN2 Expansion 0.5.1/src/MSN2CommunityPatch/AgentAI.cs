using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Game.Entities;
using HarmonyLib;
using UnityEngine;

namespace MSN2CommunityPatch
{
    // NPC/trap inspection and repro helpers for the agent bridge.
    public static class AgentAI
    {
        public static EntitiesController Entities() => Object.FindFirstObjectByType<EntitiesController>();

        public static object Describe(AIActorEntity a) => new
        {
            actor = a.ActorID.ToString(),
            pos = a.transform.position.ToString("F1"),
            room = Object.FindFirstObjectByType<Game.Zones.ZonesController>() is var z && z && z.IsPointInSubZone(a.transform.position, out var sz) && sz ? sz.SubZoneType.ToString() : null,
            fsm = a.AiFsmController?.FsmOwner?.behaviour ? a.AiFsmController.FsmOwner.behaviour.name : null,
            rootState = a.AiFsmController?.FsmOwner?.currentRootStateName,
            deepState = a.AiFsmController?.FsmOwner?.currentDeepStateName,
            timeTableRunning = a.TimeTableController ? a.TimeTableController.IsRunning : (bool?)null,
            interval = a.TimeTableController?.CurrentInterval?.ToString(),
            interactingWith = a.Data?.CurrentlyInteractingWith?.ToString(),
            interactType = a.Data?.InteractType.ToString(),
            alert = a.AIAlertController ? a.AIAlertController.AlertStatus.ToString() : null,
            active = a.gameObject.activeInHierarchy,
        };

        private static TrapEntity[] Traps() => Object.FindObjectsByType<TrapEntity>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID);

        public static void Register()
        {
            AgentBridge.Register("npcs", (id, a) => AgentBridge.Done(id, Entities()?.GetAllAiActors().Select(Describe).ToArray()));
            AgentBridge.Register("traps", (id, a) => AgentBridge.Done(id, Traps().Select((t, i) => new
            {
                i, t.name, type = t.TrapType.ToString(), entity = t.EntityID?.ToString(), installed = t.Data.IsInstalled, busy = t.Data.IsBusy,
                house = t.HouseZone ? t.HouseZone.name : null, sub = t.SubZone ? t.SubZone.name : null, pos = t.transform.position.ToString("F1"),
                fsm = t.FSMToSwitch?.ToString()
            }).ToArray()));
            AgentBridge.Register("trapinstall", (id, a) =>
            {
                var t = Traps()[int.Parse(a[0])];
                t.Data.IsInstalled = true;
                return AgentBridge.Done(id, new { ok = true, t.name });
            });
            // faces [Actor] [seconds] [step]: SleepingEyes fix state; with seconds, samples clip + eye blink weights over time.
            AgentBridge.Register("faces", Faces);
            // faceplay <Actor> <Base Layer state> [seconds] [off] [hold]: cross-fade her Animator into the state and sample the
            // eyes; "off" pauses the SleepingEyes fix on her for the run (vanilla A/B in one session), "hold" pauses her FSM meanwhile.
            AgentBridge.Register("faceplay", FacePlay);
            // timetable <Actor> on|off: stop her daily schedule from switching FSMs (keeps a forced FSM, e.g. Chloe_Sleep, running)
            AgentBridge.Register("timetable", (id, a) =>
            {
                var npc = Entities()?.GetAllAiActors().FirstOrDefault(x => a.Length > 0 && x.ActorID.ToString().Equals(a[0], System.StringComparison.OrdinalIgnoreCase));
                if (!npc || !npc.TimeTableController) return AgentBridge.Done(id, new { ok = false, error = "usage: timetable <Actor> on|off" });
                npc.TimeTableController.IsRunning = !(a.Length > 1 && a[1].Equals("off", System.StringComparison.OrdinalIgnoreCase));
                return AgentBridge.Done(id, new { ok = true, running = npc.TimeTableController.IsRunning });
            });
            // facefix <Actor|all> on|off: switch the SleepingEyes fix on one girl at runtime (A/B in one session)
            AgentBridge.Register("facefix", (id, a) =>
            {
                bool on = a.Length < 2 || !a[1].Equals("off", System.StringComparison.OrdinalIgnoreCase);
                var hit = Fixes.FaceCurveFix.Faces.Where(f => f && (a.Length == 0 || a[0] == "all" || f.Actor.ActorID.ToString().Equals(a[0], System.StringComparison.OrdinalIgnoreCase))).ToArray();
                foreach (var f in hit) f.enabled = on;
                return AgentBridge.Done(id, new { ok = hit.Length > 0, on, actors = hit.Select(f => f.Actor.ActorID.ToString()).ToArray() });
            });
            // panic <Actor> [touch]: alert her through AIAlertController.StartAlertState (what her eyes, noise or the police
            // reach); "touch" uses AlertOnTouch (bumping into her) instead
            AgentBridge.Register("panic", (id, a) =>
            {
                var npc = Entities()?.GetAllAiActors().FirstOrDefault(x => a.Length > 0 && x.ActorID.ToString().Equals(a[0], System.StringComparison.OrdinalIgnoreCase));
                if (!npc || !npc.AIAlertController) return AgentBridge.Done(id, new { ok = false, error = "usage: panic <Actor> [touch]" });
                if (a.Contains("touch")) npc.AIAlertController.AlertOnTouch();
                else AccessTools.Method(typeof(Game.AI.AIAlertController), "StartAlertState").Invoke(npc.AIAlertController, new object[] { null });
                return AgentBridge.Done(id, new { ok = true, alert = npc.AIAlertController.AlertStatus.ToString(), npc = Describe(npc) });
            });
            // sexbegin <Actor>: start a scene on the bed nearest to her (no minigame); sexfinish: play the minigame to the end
            AgentBridge.Register("sexbegin", (id, a) =>
            {
                var npc = Entities()?.GetAllAiActors().FirstOrDefault(x => a.Length > 0 && x.ActorID.ToString().Equals(a[0], System.StringComparison.OrdinalIgnoreCase));
                var sc = Object.FindFirstObjectByType<Game.Sex.SexController>();
                var bed = npc ? Object.FindObjectsByType<BedEntity>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID).OrderBy(b => Vector3.Distance(b.transform.position, npc.transform.position)).FirstOrDefault() : null;
                if (!npc || !sc || !bed) return AgentBridge.Done(id, new { ok = false, error = "usage: sexbegin <Actor> (needs a bed)" });
                npc.Data.CurrentlyInteractingWith = bed.EntityID;
                Cysharp.Threading.Tasks.UniTaskExtensions.Forget(sc.StartSexAsync(bed, npc, CancellationToken.None));
                return AgentBridge.Done(id, new { ok = true, bed = bed.name });
            });
            AgentBridge.Register("sexfinish", SexFinish);
            // sexstate: SexController scene flags and the SexPartnerNoPanic shield
            AgentBridge.Register("sexstate", (id, a) =>
            {
                var sc = Object.FindFirstObjectByType<Game.Sex.SexController>();
                return AgentBridge.Done(id, new { ok = sc, inSex = sc && sc.IsInSex, progress = sc ? sc.Progress : 0f, shield = Fixes.SexPanicFix.State, cam = Camera.main ? Camera.main.transform.position.ToString("F1") : null });
            });
            // Same path as the trap's trigger collider: TrapEntity.SwitchFSMAsync(npc).
            AgentBridge.Register("traptrigger", (id, a) =>
            {
                var t = Traps()[int.Parse(a[0])];
                var npc = Entities().GetAllAiActors().FirstOrDefault(n => n.ActorID.ToString() == a[1]);
                if (npc == null) return AgentBridge.Done(id, new { ok = false, error = "actor not found " + a[1] });
                AccessTools.Method(typeof(TrapEntity), "SwitchFSMAsync").Invoke(t, new object[] { npc, CancellationToken.None });
                return AgentBridge.Done(id, new { ok = true, trap = t.name, npc = Describe(npc) });
            });
        }

        private const string BlinkL = "facs_cbs_EyeBlinkLeft_div2";

        private static float Weight(SkinnedMeshRenderer r, string shape)
        {
            int i = r && r.sharedMesh ? r.sharedMesh.GetBlendShapeIndex(shape) : -1;
            return i >= 0 ? r.GetBlendShapeWeight(i) : float.NaN;
        }

        private static object FaceSample(AIActorEntity a)
        {
            var body = Fixes.FaceCurveFix.Body(a);
            var face = Fixes.FaceCurveFix.Faces.FirstOrDefault(f => f && f.Actor == a);
            var anim = a.Animator;
            string Clips(AnimatorClipInfo[] c) => string.Join("+", c.Select(x => $"{(x.clip ? x.clip.name : "?")}:{x.weight:F2}"));
            return new
            {
                actor = a.ActorID.ToString(),
                body = body ? body.name : null,
                visible = body && body.isVisible,
                clip = anim ? Clips(anim.GetCurrentAnimatorClipInfo(0)) : null,
                next = anim && anim.IsInTransition(0) ? Clips(anim.GetNextAnimatorClipInfo(0)) : null,
                faceBlink = Weight(body, BlinkL),
                interact = a.Data?.InteractType.ToString(),
                phase = face ? face.Phase.ToString() : null,
                holding = face && face.HoldingEyes,
                sleepPose = face && face.HasSleepPose,
                culling = anim ? anim.cullingMode.ToString() : null,
                sharedPose = Fixes.ActorFace.SharedPoseBones,
                eyeBones = face ? face.EyeBones.Length : 0,
                lidL = face ? face.EyeBones.Where(t => t && t.name == "eyelidUpper.L").Select(t => t.localEulerAngles.ToString("F1")).FirstOrDefault() : null,
                standIns = face ? face.Relays.Select(r => new { r.StandIn.name, pairs = r.Pairs, blink = Weight(r.StandIn, BlinkL) }).ToArray() : null,
            };
        }

        private static IEnumerator Faces(string id, string[] a)
        {
            var actors = Entities()?.GetAllAiActors().Where(x => a.Length == 0 || x.ActorID.ToString().Equals(a[0], System.StringComparison.OrdinalIgnoreCase)).ToArray() ?? new AIActorEntity[0];
            float secs = a.Length > 1 && float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var s) ? s : 0f;
            float step = a.Length > 2 && float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var st) ? st : 0.1f;
            if (secs <= 0f) { AgentBridge.Write(id, new { aliases = Fixes.FaceCurveFix.Aliases, faces = Fixes.FaceCurveFix.Faces.Count, actors = actors.Select(FaceSample).ToArray() }); yield break; }
            var samples = new List<object>();
            float end = Time.time + secs;
            while (Time.time < end)
            {
                yield return new WaitForEndOfFrame();   // after LateUpdate: the weights that get rendered
                samples.Add(new { t = Time.time.ToString("F2"), s = actors.Select(FaceSample).ToArray() });
                yield return new WaitForSeconds(step);
            }
            AgentBridge.Write(id, new { aliases = Fixes.FaceCurveFix.Aliases, samples });
        }

        private static IEnumerator SexFinish(string id, string[] a)
        {
            var sc = Object.FindFirstObjectByType<Game.Sex.SexController>();
            if (!sc || !sc.IsInSex) { AgentBridge.Write(id, new { ok = false, error = "not in a sex scene" }); yield break; }
            int hits = 0, tries = 0;
            while (sc.IsInSex && sc.Progress < 1f && tries < 30)
            {
                sc.StartMinigameSlide();
                float s0 = Time.realtimeSinceStartup;
                while (sc.SliderValue < 0.72f && Time.realtimeSinceStartup - s0 < 1.5f) yield return null;
                if (sc.InterruptSlideAndGetResult(0.6f, 1f) == Game.Sex.SexController.SexMinigameResult.Success) hits++;
                tries++;
                yield return new WaitForSecondsRealtime(0.4f);
            }
            float t0 = Time.realtimeSinceStartup;
            while (sc.IsInSex && Time.realtimeSinceStartup - t0 < 25f) yield return null;
            AgentBridge.Write(id, new { ok = !sc.IsInSex, hits, tries, inSex = sc.IsInSex, waited = (Time.realtimeSinceStartup - t0).ToString("F1") });
        }

        private static IEnumerator FacePlay(string id, string[] a)
        {
            if (a.Length < 2) { AgentBridge.Write(id, new { ok = false, error = "usage: faceplay <Actor> <state> [seconds] [off] [hold]" }); yield break; }
            var actor = Entities()?.GetAllAiActors().FirstOrDefault(x => x.ActorID.ToString().Equals(a[0], System.StringComparison.OrdinalIgnoreCase));
            if (!actor || !actor.Animator) { AgentBridge.Write(id, new { ok = false, error = "actor/animator not found " + a[0] }); yield break; }
            float secs = a.Length > 2 && float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var s) ? s : 4f;
            bool off = a.Contains("off");
            int hash = Animator.StringToHash("Base Layer." + a[1]);
            if (!actor.Animator.HasState(0, hash)) { AgentBridge.Write(id, new { ok = false, error = "no state Base Layer." + a[1] }); yield break; }
            var face = Fixes.FaceCurveFix.Faces.FirstOrDefault(f => f && f.Actor == actor);
            // hold: pause her behaviour graph so her routine does not cross-fade away from the test state
            var owner = a.Contains("hold") ? actor.AiFsmController?.FsmOwner : null;
            bool paused = false;
            if (owner && owner.isRunning && !owner.isPaused) { owner.PauseBehaviour(); paused = true; }
            if (face) face.enabled = !off;
            actor.Animator.CrossFadeInFixedTime(hash, 0.1f, 0);
            var samples = new List<object>();
            float end = Time.time + secs;
            try
            {
                while (Time.time < end)
                {
                    yield return new WaitForEndOfFrame();
                    samples.Add(new { t = Time.time.ToString("F2"), s = FaceSample(actor) });
                    yield return new WaitForSeconds(0.1f);
                }
            }
            finally
            {
                if (face) face.enabled = true;
                if (paused && owner) owner.StartBehaviour();   // resumes the paused graph
            }
            AgentBridge.Write(id, new { ok = true, relaysOff = off, held = paused, state = a[1], samples });
        }
    }
}
