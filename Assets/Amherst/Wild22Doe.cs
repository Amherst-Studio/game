using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace Amherst
{
    // The deer: "Deer Female" by Cestmir Dammer (CC0), skinned, with its own clips. Six at most, kept from frame to frame, so that
    // every change of gait blends.
    internal sealed class WildDoe22
    {
        const int Herd = 6, Look = 0, Graze = 1, Run = 2, FallLeft = 3, FallRight = 4;
        const float Rate = 24, Cycle = 14;       // frames a second, frames in one bound
        static readonly string[] names = { "Look", "Graze", "Run", "FallLeft", "FallRight" };

        sealed class Doe
        {
            public GameObject go;
            public SkinnedMeshRenderer skin;
            public PlayableGraph graph;
            public AnimationMixerPlayable mix;
            public readonly AnimationClipPlayable[] clip = new AnimationClipPlayable[5];
            public object owner;
            public int index;
            public float run, graze, down, time;
            public bool used;
        }
        readonly Doe[] herd = new Doe[Herd];
        readonly Material[] coat = new Material[2];
        internal bool Ready { get; }
        internal int Shown { get; private set; }
        // For the probe: the toe bone of a leg of one doe on show.
        internal Transform Hoof(object owner, int index, string bone)
        {
            foreach (var d in herd)
                if (d != null && ReferenceEquals(d.owner, owner) && d.index == index)
                    foreach (var t in d.go.GetComponentsInChildren<Transform>()) if (t.name == bone) return t;
            return null;
        }

        internal WildDoe22()
        {
            if (Valley.Headless) return;
            var model = Resources.Load<GameObject>("Wild22/doe");
            var clips = Resources.LoadAll<AnimationClip>("Wild22/doe");
            if (!model || clips.Length < names.Length) { Debug.LogError("AMHERST wild22 has no doe: " + clips.Length + " clips"); return; }
            for (int i = 0; i < coat.Length; i++)
            {
                coat[i] = Valley.NewMaterial("Lit");
                coat[i].SetTexture("_BaseMap", Resources.Load<Texture2D>(i == 0 ? "Wild22/doe-body" : "Wild22/doe-head"));
                coat[i].SetColor("_BaseColor", Color.white);
                coat[i].SetFloat("_Smoothness", .14f);
                Blur129.MaterialPass(coat[i]);
            }
            for (int i = 0; i < Herd; i++)
            {
                var d = herd[i] = new Doe();
                d.go = new GameObject("Doe");
                var body = Object.Instantiate(model, d.go.transform);
                d.skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
                d.skin.sharedMaterials = coat;
                d.skin.skinnedMotionVectors = true;
                d.skin.renderingLayerMask = LitMesh.Receives;
                d.skin.quality = SkinQuality.Bone4;
                d.skin.localBounds = new Bounds(d.skin.localBounds.center, d.skin.localBounds.size * 1.9f);
                var animator = body.TryGetComponent<Animator>(out var own) ? own : body.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;     // posed by hand, and only while shown
                d.graph = PlayableGraph.Create("Doe " + i);
                d.graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                d.mix = AnimationMixerPlayable.Create(d.graph, names.Length);
                for (int k = 0; k < names.Length; k++)
                {
                    var clip = System.Array.Find(clips, c => c.name == names[k]);
                    d.clip[k] = AnimationClipPlayable.Create(d.graph, clip);
                    d.clip[k].SetApplyFootIK(false);
                    d.graph.Connect(d.clip[k], 0, d.mix, k);
                }
                AnimationPlayableOutput.Create(d.graph, "Doe", animator).SetSourcePlayable(d.mix);
                d.graph.Play();
                d.go.SetActive(false);
            }
            Ready = true;
        }

        // The length of one bound at this speed, as the game counts its phase.
        internal static float Stride(float speed) => Mathf.Lerp(1.3f, 2.8f, Mathf.InverseLerp(2, 6, speed));

        // A hoof on the ground moves back as fast as the ground goes by; what is left of the bound is spent in the air. Playing the
        // whole clip at one speed would need five bounds a second at a full run.
        static float RunFrame(float phase, float speed)
        {
            const float fore = .22f, hind = .3f;     // metres covered on the forefeet, then on the hind feet
            float u = Mathf.Repeat(phase / (2 * Mathf.PI), 1), stride = Stride(speed), a = fore / stride, b = a + hind / stride;
            float f = u < a ? 11 + 3.2f * u / a : u < b ? 14.2f + 3.3f * (u - a) / (b - a) : 17.5f + 7.5f * (u - b) / (1 - b);
            return Mathf.Repeat(f, Cycle);
        }

        Doe Find(object owner, int index)
        {
            Doe free = null;
            foreach (var d in herd)
            {
                if (ReferenceEquals(d.owner, owner) && d.index == index) return d;
                if (d.owner == null) free ??= d;
            }
            if (free == null) return null;
            free.owner = owner; free.index = index;
            free.down = 0; free.run = -1;
            return free;
        }

        internal void Show(object owner, int index, Vector3 feet, Quaternion facing, float scale, float phase, float speed, float alert,
            float impact, float down, float roll, float distance, float dt)
        {
            if (!Ready || scale <= .001f) return;
            var d = Find(owner, index);
            if (d == null) return;
            bool fresh129 = d.run < 0 || (d.go.transform.position - feet).sqrMagnitude > 4;
            float run = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.3f, 2.2f, speed)), graze = 1 - alert;
            if (d.run < 0) { d.run = run; d.graze = graze; d.time = 7 * Mathf.Repeat(phase, 1); }
            d.used = true;
            d.time += dt;
            d.run = Mathf.MoveTowards(d.run, run, dt / .24f);
            d.graze = Mathf.MoveTowards(d.graze, graze, dt / (graze > d.graze ? 1.1f : .42f));
            d.down = down > 0 ? Mathf.MoveTowards(d.down, 1, dt / .14f) : 0;
            float lowered = Mathf.SmoothStep(0, 1, d.graze);
            float still = (1 - d.run) * (1 - d.down);
            d.mix.SetInputWeight(Look, still * (1 - lowered));
            d.mix.SetInputWeight(Graze, still * lowered);
            d.mix.SetInputWeight(Run, d.run * (1 - d.down));
            d.mix.SetInputWeight(FallLeft, roll > 0 ? d.down : 0);
            d.mix.SetInputWeight(FallRight, roll > 0 ? 0 : d.down);
            d.clip[Look].SetTime(d.time);
            d.clip[Graze].SetTime(d.time);
            d.clip[Run].SetTime(RunFrame(phase, speed) / Rate);
            d.clip[FallLeft].SetTime(Mathf.Min(down, 16 / Rate));
            d.clip[FallRight].SetTime(Mathf.Min(down, 16 / Rate));
            if (!d.go.activeSelf) d.go.SetActive(true);
            // A blow that does not bring it down: the body gives way a little and comes back.
            if (down <= 0 && impact > 0) facing *= Quaternion.Euler(7 * impact, 0, -11 * impact);
            d.go.transform.SetPositionAndRotation(feet, facing);
            d.go.transform.localScale = Vector3.one * scale;
            d.graph.Evaluate();
            short level = (short)(distance > 80 ? 2 : distance > 40 ? 1 : 0);
            d.skin.motionVectorGenerationMode = !Blur129.cut && !fresh129 && d.skin.forceMeshLod == level
                ? MotionVectorGenerationMode.Object : MotionVectorGenerationMode.Camera;
            d.skin.forceMeshLod = level;
            d.skin.shadowCastingMode = distance > 60 ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        internal void Flush()
        {
            Shown = 0;
            foreach (var d in herd)
            {
                if (d == null) continue;
                if (d.used) { Shown++; d.used = false; continue; }
                if (d.owner == null) continue;
                d.owner = null;
                if (d.go) d.go.SetActive(false);
            }
        }

        internal void Dispose()
        {
            foreach (var d in herd)
            {
                if (d == null) continue;
                if (d.graph.IsValid()) d.graph.Destroy();
                if (d.go) Object.Destroy(d.go);
            }
            foreach (var m in coat) if (m) Object.Destroy(m);
        }
    }
}
