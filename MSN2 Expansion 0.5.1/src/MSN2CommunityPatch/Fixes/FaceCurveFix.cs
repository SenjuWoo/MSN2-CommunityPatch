using System;
using System.Collections.Generic;
using System.Linq;
using Game.Entities;
using Game.Interactables;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace MSN2CommunityPatch.Fixes
{
    // [Fixes] SleepingEyes: a sleeping girl keeps her eyes closed, whatever animation plays on her.
    //
    // 1. Misnamed face curves. Unity binds animation curves by the renderer's path under the Animator. The girls'
    //    face/body renderer is "Catara Mesh.001", but some of their clips key the face blend shapes on other names left
    //    over from the export (asset audit of build 21130045, TEST_RESULTS 0.5.1):
    //      "Catara Mesh.002": Lying_Idle_to_Lying (eyes close 0 -> 100), Lying_Lying_to_Idle (100 -> 0), Sit_Front_Sitting_to_Idle
    //      "Catara Mesh":     18 clips (toilet, undressing, workouts, Terrified, some sex clips): their facial
    //                         expression never plays (the eyelid bones still animate); not in the default
    //    Those curves bind to nothing: the girl lay down with open eyes, they snapped shut at the sleep loop and open on
    //    getting up. Each girl gets a disabled stand-in SkinnedMeshRenderer under the alias name, sharing her body mesh so
    //    the clips' blendShape.<name> curves resolve; after the Animator has written (LateUpdate) the stand-in's facs_*
    //    weights are added onto her real face. The stand-in rests at 0, so outside those clips it adds nothing, and during a
    //    cross-fade the Animator has already weighted both renderers. Body correctives (pJCM*) are left alone.
    //
    // 2. Asleep = Data.InteractType == Sleep (set by BedEntity LayOnBed, cleared by StandUpFromBed; the nightly Sleep FSMs
    //    and the sleeping-pill FSMs both run "Use Bed ActionFSM"). It stays set through sex with a sleeping girl, whose sex
    //    clips key the eyes open (eyelid bones and face shapes). While she is asleep her sleeping eye pose (eyelid/eye
    //    bones + eye shapes, captured from the sleep loop) is held, except during the lie-down and get-up animations,
    //    which close / open the eyes themselves (bones directly, shapes via 1.). The hold starts once a lie-down
    //    or sleep-loop state is seen and ends when a get-up state starts, so the frames between reaching the bed and
    //    lying down, or between getting up and StandUpFromBed, keep the animation's own eyes.
    public static class FaceCurveFix
    {
        internal static string[] Aliases = new string[0];
        internal static readonly List<ActorFace> Faces = new List<ActorFace>();
        private const string FemaleBodyPrefix = "Catara Mesh";

        public static void Apply(Harmony h, string aliases)
        {
            Aliases = (aliases ?? "").Split(',').Select(s => s.Trim()).Where(s => s.Length > 0 && s.IndexOf('/') < 0).Distinct().ToArray();
            var m = AccessTools.Method(typeof(AIActorEntity), "Awake");
            if (m == null) { Plugin.Log.LogWarning("[fix] SleepingEyes: AIActorEntity.Awake not found; skipped"); return; }
            // Awake of the actor root runs before its Animator (a child) is enabled and bound, so no animation state is lost.
            h.Patch(m, prefix: new HarmonyMethod(typeof(FaceCurveFix), nameof(AwakePrefix)));
            Plugin.Log.LogInfo($"[fix] SleepingEyes active (eyes held closed while asleep; face curves on {(Aliases.Length == 0 ? "<none>" : string.Join(", ", Aliases.Select(a => "'" + a + "'")))} -> the girl's own face)");
        }

        private static void AwakePrefix(AIActorEntity __instance)
        {
            try
            {
                var face = Attach(__instance);
                if (face && Plugin.VerboseLog.Value) Plugin.Log.LogInfo($"[fix] SleepingEyes: {__instance.name} ({face.Relays.Count} stand-in(s))");
            }
            catch (Exception e) { Plugin.Log.LogError($"[fix] SleepingEyes: {__instance?.name} left vanilla ({e.Message})"); }
        }

        internal static SkinnedMeshRenderer Body(AIActorEntity actor)
        {
            var amr = actor.ActorMeshRenderer;
            if (amr && amr.ActorSkinnedMeshRenderer) return amr.ActorSkinnedMeshRenderer;
            var animator = actor.Animator;
            if (!animator) return null;
            foreach (Transform t in animator.transform)
                if (t.name.StartsWith(FemaleBodyPrefix, StringComparison.Ordinal) && t.TryGetComponent<SkinnedMeshRenderer>(out var smr)) return smr;
            return null;
        }

        internal static ActorFace Attach(AIActorEntity actor)
        {
            var animator = actor ? actor.Animator : null;
            var body = actor ? Body(actor) : null;
            if (!animator || !body || !body.sharedMesh) return null;
            var root = animator.transform;
            // the female rig only (the male rig's clips use their own path and its sleep clips already close the eyes),
            // with the body directly under the Animator as the clips expect
            if (body.transform.parent != root || !body.name.StartsWith(FemaleBodyPrefix, StringComparison.Ordinal)) return null;
            if (root.TryGetComponent<ActorFace>(out var existing)) return existing;
            var face = root.gameObject.AddComponent<ActorFace>();
            face.Init(actor, animator, body);
            foreach (var alias in Aliases)
            {
                if (alias == body.name || root.Find(alias)) continue;
                var go = new GameObject(alias);
                go.transform.SetParent(root, false);
                go.layer = body.gameObject.layer;
                var standIn = go.AddComponent<SkinnedMeshRenderer>();
                standIn.sharedMesh = body.sharedMesh;
                standIn.bones = body.bones;
                standIn.rootBone = body.rootBone;
                standIn.shadowCastingMode = ShadowCastingMode.Off;
                standIn.forceRenderingOff = true;
                standIn.enabled = false;   // never drawn or skinned; outlines skip it (renderer.isVisible stays false)
                face.Relays.Add(new FaceCurveRelay(standIn, body));
            }
            if (face.Relays.Count > 0 && animator.isInitialized) animator.Rebind();
            Faces.Add(face);
            return face;
        }
    }

    // Adds one stand-in's face weights onto the real face. Idempotent when the Animator does not rewrite the face in a
    // frame (culled, or a state without those curves): the weight it found before our last write is reused.
    public class FaceCurveRelay
    {
        public SkinnedMeshRenderer StandIn { get; }
        public SkinnedMeshRenderer Face { get; }
        private Mesh _srcMesh, _dstMesh;
        private int[] _src = new int[0], _dst = new int[0];
        private float[] _base = new float[0], _written = new float[0];
        private bool[] _active = new bool[0];

        public int Pairs => _src.Length;

        public FaceCurveRelay(SkinnedMeshRenderer standIn, SkinnedMeshRenderer face)
        {
            StandIn = standIn;
            Face = face;
            Remap();
        }

        private void Remap()
        {
            _srcMesh = StandIn.sharedMesh;
            _dstMesh = Face.sharedMesh;
            var s = new List<int>();
            var d = new List<int>();
            if (_srcMesh && _dstMesh)
                for (int i = 0; i < _srcMesh.blendShapeCount; i++)
                {
                    var n = _srcMesh.GetBlendShapeName(i);
                    if (!n.StartsWith("facs_", StringComparison.Ordinal)) continue;
                    int j = _dstMesh.GetBlendShapeIndex(n);   // a skin pack's body mesh may not have it: then nothing is relayed
                    if (j >= 0) { s.Add(i); d.Add(j); }
                }
            _src = s.ToArray();
            _dst = d.ToArray();
            _base = new float[_src.Length];
            _written = new float[_src.Length];
            _active = new bool[_src.Length];
        }

        internal void Step()
        {
            if (!StandIn || !Face) return;
            if (StandIn.sharedMesh != _srcMesh || Face.sharedMesh != _dstMesh) Remap();
            for (int k = 0; k < _src.Length; k++)
            {
                float add = StandIn.GetBlendShapeWeight(_src[k]);
                float cur = Face.GetBlendShapeWeight(_dst[k]);
                bool ours = _active[k] && cur == _written[k];   // nobody wrote since our last write
                float baseW = ours ? _base[k] : cur;
                if (add < 0.01f && add > -0.01f)
                {
                    if (ours) Face.SetBlendShapeWeight(_dst[k], baseW);   // take our addition back out
                    _active[k] = false;
                    continue;
                }
                float v = Mathf.Min(baseW + add, Mathf.Max(100f, baseW));
                Face.SetBlendShapeWeight(_dst[k], v);
                _base[k] = baseW;
                _written[k] = v;
                _active[k] = true;
            }
        }
    }

    // One per girl, on her Animator's GameObject: runs the stand-in relays, then the asleep eye hold.
    //
    // The eyelids are closed mainly by bones (eyelidUpper/Lower/Inner/Outer.L/R and eye.L/R under Head, keyed by every
    // girl clip); facs_cbs_EyeBlink* is only the corrective shape on top. So the hold copies her whole sleeping eye pose:
    // while the sleep loop plays (Lying_Lying, eyes closed by the clip) the eye bones' local poses and the eye-region face
    // shapes are captured each visible frame; while she is asleep in any other state they are written back after the
    // Animator. Before a first capture (e.g. sex started during the lie-down) only the blink/wide shapes are held.
    public class ActorFace : MonoBehaviour
    {
        public enum SleepPhase { Awake, Asleep, Waking }

        private static readonly int[] LieDown = Hashes("Lying_Idle_to_Lying", "Lying_Idle_to_Lying_x3");
        private static readonly int[] Loop = Hashes("Lying_Lying");
        private static readonly int[] GetUp = Hashes("Lying_Lying_to_Idle", "Lying_Lying_to_Idle_x3");
        private static readonly string[] Closed = { "facs_cbs_EyeBlinkLeft_div2", "facs_cbs_EyeBlinkRight_div2" };
        private static readonly string[] Open = { "facs_cbs_EyesWideLeft_div2", "facs_cbs_EyesWideRight_div2" };

        public AIActorEntity Actor { get; private set; }
        public Animator Animator { get; private set; }
        public SkinnedMeshRenderer Face { get; private set; }
        public readonly List<FaceCurveRelay> Relays = new List<FaceCurveRelay>();
        public SleepPhase Phase { get; private set; }
        public bool HoldingEyes { get; private set; }
        public bool HasSleepPose => _poseCaptured;
        public static int SharedPoseBones => SharedPose.Count;
        public Transform[] EyeBones { get; private set; } = new Transform[0];
        private Mesh _eyeMesh;
        private int[] _closed = new int[0], _open = new int[0], _eyeShapes = new int[0];
        private Vector3[] _bonePos = new Vector3[0];
        private Quaternion[] _boneRot = new Quaternion[0];
        private float[] _shapeW = new float[0];
        private bool _poseCaptured, _shapesCaptured, _forcedCulling;
        private AnimatorCullingMode _savedCulling;
        // last sleeping eye-bone pose seen on any girl, by bone name: the sleep loop keys these bones with absolute local
        // values (generic curves, not retargeted), so it is the same pose for every girl on this rig
        private static readonly Dictionary<string, (Vector3 pos, Quaternion rot)> SharedPose = new Dictionary<string, (Vector3, Quaternion)>();

        private static int[] Hashes(params string[] states) => states.Select(Animator.StringToHash).ToArray();

        internal void Init(AIActorEntity actor, Animator animator, SkinnedMeshRenderer face)
        {
            Actor = actor;
            Animator = animator;
            Face = face;
            var head = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (!head) head = animator.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Head");
            EyeBones = head
                ? head.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("eyelid", StringComparison.Ordinal) || t.name == "eye.L" || t.name == "eye.R").ToArray()
                : new Transform[0];
            _bonePos = new Vector3[EyeBones.Length];
            _boneRot = new Quaternion[EyeBones.Length];
        }

        private bool InLoopOnly()
        {
            if (!Animator || !Animator.isActiveAndEnabled || !Animator.isInitialized || Animator.IsInTransition(0)) return false;
            return Array.IndexOf(Loop, Animator.GetCurrentAnimatorStateInfo(0).shortNameHash) >= 0;
        }

        private void RefreshEyeMesh()
        {
            if (Face.sharedMesh == _eyeMesh) return;
            _eyeMesh = Face.sharedMesh;
            _closed = _eyeMesh ? Indices(_eyeMesh, Closed) : new int[0];   // a skin pack's mesh may name them differently: then no shape hold
            _open = _eyeMesh ? Indices(_eyeMesh, Open) : new int[0];
            var eye = new List<int>();
            if (_eyeMesh)
                for (int i = 0; i < _eyeMesh.blendShapeCount; i++)
                {
                    var n = _eyeMesh.GetBlendShapeName(i);
                    if (n.StartsWith("facs_", StringComparison.Ordinal) && n.IndexOf("Eye", StringComparison.Ordinal) >= 0) eye.Add(i);
                }
            _eyeShapes = eye.ToArray();
            _shapeW = new float[_eyeShapes.Length];
            _shapesCaptured = false;   // new mesh: capture its sleeping shapes again
        }

        private void Capture()
        {
            for (int i = 0; i < EyeBones.Length; i++)
                if (EyeBones[i])
                {
                    _bonePos[i] = EyeBones[i].localPosition;
                    _boneRot[i] = EyeBones[i].localRotation;
                    SharedPose[EyeBones[i].name] = (_bonePos[i], _boneRot[i]);
                }
            _poseCaptured = EyeBones.Length > 0;
            for (int i = 0; i < _eyeShapes.Length; i++) _shapeW[i] = Face.GetBlendShapeWeight(_eyeShapes[i]);
            _shapesCaptured = true;
        }

        private void Hold()
        {
            for (int b = 0; b < EyeBones.Length; b++)
            {
                if (!EyeBones[b]) continue;
                if (_poseCaptured) EyeBones[b].SetLocalPositionAndRotation(_bonePos[b], _boneRot[b]);
                else if (SharedPose.TryGetValue(EyeBones[b].name, out var p)) EyeBones[b].SetLocalPositionAndRotation(p.pos, p.rot);
            }
            if (_shapesCaptured)
                for (int i = 0; i < _eyeShapes.Length; i++) Face.SetBlendShapeWeight(_eyeShapes[i], _shapeW[i]);
            else
            {
                foreach (var i in _closed) Face.SetBlendShapeWeight(i, 100f);
                foreach (var i in _open) Face.SetBlendShapeWeight(i, 0f);
            }
        }

        private bool In(int[] states)
        {
            if (!Animator || !Animator.isActiveAndEnabled || !Animator.isInitialized) return false;
            if (Array.IndexOf(states, Animator.GetCurrentAnimatorStateInfo(0).shortNameHash) >= 0) return true;
            return Animator.IsInTransition(0) && Array.IndexOf(states, Animator.GetNextAnimatorStateInfo(0).shortNameHash) >= 0;
        }

        private static int[] Indices(Mesh m, string[] names) => names.Select(m.GetBlendShapeIndex).Where(i => i >= 0).ToArray();

        private void LateUpdate()
        {
            HoldingEyes = false;
            if (!Face || !Actor) { enabled = false; return; }

            bool asleep = Actor.Data != null && Actor.Data.InteractType == InteractType.Sleep;
            if (!asleep) Phase = SleepPhase.Awake;
            else if (Phase == SleepPhase.Awake && (In(LieDown) || In(Loop))) Phase = SleepPhase.Asleep;
            else if (Phase == SleepPhase.Waking && In(Loop) && !In(GetUp)) Phase = SleepPhase.Asleep;   // back to sleep without standing up
            if (Phase == SleepPhase.Asleep && In(GetUp)) Phase = SleepPhase.Waking;

            bool visible = Face.isVisible;
            RefreshEyeMesh();
            // the sleep loop closes the eyes itself: remember that pose. Off screen the girls' Animators do not pose bones
            // (CullUpdateTransforms), so a girl asleep off screen with no pose yet is posed for one frame to record it:
            // the player may first see her when sex has already started.
            bool loop = InLoopOnly();
            if (loop && (visible || Animator.cullingMode == AnimatorCullingMode.AlwaysAnimate))
            {
                Capture();
                RestoreCulling();
            }
            else if (loop && !_poseCaptured && !_forcedCulling)
            {
                _savedCulling = Animator.cullingMode;
                Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _forcedCulling = true;
            }
            else if (!loop) RestoreCulling();
            if (!visible) return;   // off screen: nothing to show; the relays' bookkeeping recovers on the next visible frame
            for (int i = 0; i < Relays.Count; i++) Relays[i].Step();

            if (loop || Phase != SleepPhase.Asleep || In(LieDown)) return;
            Hold();
            HoldingEyes = _poseCaptured || SharedPose.Count > 0 || _closed.Length > 0;
        }

        private void RestoreCulling()
        {
            if (!_forcedCulling) return;
            if (Animator) Animator.cullingMode = _savedCulling;
            _forcedCulling = false;
        }

        private void OnDisable()
        {
            HoldingEyes = false;
            RestoreCulling();
        }

        private void OnDestroy() => FaceCurveFix.Faces.Remove(this);
    }
}
