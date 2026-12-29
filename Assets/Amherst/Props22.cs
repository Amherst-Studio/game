using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // One fixed pool per lifetime and lighting policy. Use Next/End for a frame,
    // or Rent/Return for items owned by a streamed page. Never mix the two.
    internal sealed class Props22
    {
        internal sealed class Slot
        {
            readonly MeshFilter filter;
            readonly MeshRenderer view;
            readonly Transform pose, child;
            Matrix4x4 last;
            Mesh shape;
            Material ink;
            Material[] palette;
            static readonly Material[] single = new Material[1];
            bool visible, tinted;

            internal Slot(Transform root, bool cast, bool receive, bool joint)
            {
                var go = new GameObject("Prop");
                child = pose = go.transform;
                if (joint)
                {
                    pose = new GameObject("Joint").transform;
                    child.SetParent(pose, false);
                }
                pose.SetParent(root, false);
                filter = go.AddComponent<MeshFilter>();
                view = go.AddComponent<MeshRenderer>().Unbounced();
                view.enabled = false;
                view.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
                view.receiveShadows = receive;
                view.lightProbeUsage = LightProbeUsage.Off;
                view.reflectionProbeUsage = ReflectionProbeUsage.Off;
                view.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            }

#if AMHERST_TESTS
            internal MeshRenderer View58=>view;
#endif
            Blur129.Slot blur129Slot;
            internal void Blur129Pose(Mesh mesh,Material ink,in Matrix4x4 matrix,object owner,int index)
            {
                bool same = ReferenceEquals(shape,mesh) && ReferenceEquals(this.ink,ink);
                if (!same) Blur129.MaterialPass(ink);
                blur129Slot.Pose(view,matrix,same && visible,owner,index);
            }

            internal void Show(bool on)
            {
                if (visible == on) return;
                visible = on;
                if (view) view.enabled = on;   // on quitting, Unity may destroy the pool before its owner
            }

            internal void Bind(Mesh mesh, Material material, MaterialPropertyBlock block = null, Material[] pair = null)
            {
                if (!ReferenceEquals(shape, mesh)) filter.sharedMesh = shape = mesh;
                if (!ReferenceEquals(ink, material) || !ReferenceEquals(palette, pair))
                {
                    if (pair != null) view.sharedMaterials = pair;
                    else if (palette == null) view.sharedMaterial = material;
                    else
                    {
                        single[0] = material;
                        view.sharedMaterials = single;
                        single[0] = null;
                    }
                    ink = material;
                    palette = pair;
                }
                if (block != null || tinted) view.SetPropertyBlock(block);
                tinted = block != null;
            }

            internal void Place(in Matrix4x4 matrix)
            {
                if (!matrix.Equals(last))
                {
                    last = matrix;
                    // Only cloth and feet need Solid18's inner turn for shear.
                    if (!ReferenceEquals(pose, child))
                    {
                        Solid18.Split(matrix, out var turn, out var size, out var slant);
                        pose.SetLocalPositionAndRotation(matrix.GetColumn(3), turn);
                        pose.localScale = size;
                        child.localRotation = slant;
                    }
                    else
                    {
                        pose.SetLocalPositionAndRotation(matrix.GetColumn(3), matrix.rotation);
                        pose.localScale = matrix.lossyScale;
                    }
                }
                Show(true);
            }

            internal void Anchor(Vector3 at, Quaternion rotation) => pose.SetLocalPositionAndRotation(at, rotation);

            internal void Resize(Vector3 size)
            {
                if (size.x >= .001f) pose.localScale = size;
                Show(size.x >= .001f);
            }
        }

        readonly GameObject root;
        readonly Slot[] slots;
        int used, previous;
        internal int Count => used;
        internal bool Exhausted { get; private set; }
        internal bool HasRoom(int count)
        {
            if (slots.Length - used >= count) return true;
            Exhausted = true;
            return false;
        }

        internal Props22(string name, int size, bool cast, bool receive = true, bool joint = false)
        {
            root = new GameObject(name);
            root.SetActive(false);
            slots = new Slot[size];
            for (int i = 0; i < size; i++) slots[i] = new Slot(root.transform, cast, receive, joint);
            root.SetActive(true);
        }

        internal Slot Rent() => HasRoom(1) ? slots[used++] : null;
        internal void Return(ref Slot slot)
        {
            if (slot == null) return;
            slot.Show(false);
            slots[--used] = slot;
            slot = null;
        }

        internal void Next(Mesh mesh, Material ink, in Matrix4x4 matrix, Material[] pair = null, object owner129 = null, int part129 = 0)
        {
            var slot = Rent();
            if (slot == null) return;
            if (owner129 != null) slot.Blur129Pose(mesh,ink,matrix,owner129,part129);
            slot.Bind(mesh, ink, pair: pair);
            slot.Place(matrix);
        }

        internal void End()
        {
            for (int i = used; i < previous; i++) slots[i].Show(false);
            previous = used;
            used = 0;
        }

        internal void Dispose()
        {
            if (root) { root.SetActive(false); Object.Destroy(root); }
        }
    }
}
