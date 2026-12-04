using System.Collections.Generic;
using System.Text;
using CrunchDrives.Core;
using UnityEngine;
namespace CrunchDrives
{
    public sealed class CrunchShear
    {
        const int MaxNamed = 4;
        const int CornerCount = 8;
        Part drive;
        Vessel vessel;
        float limit;
        float timer;
        int partCount;
        readonly List<Part> parts = new List<Part>();
        readonly List<Renderer[]> renderers = new List<Renderer[]>();
        static readonly List<Transform> ancestors = new List<Transform>();
        static readonly List<Vector3> vertexBuffer = new List<Vector3>();
        public float Limit { get { return limit; } }
        public void Clear()
        {
            drive = null;
            vessel = null;
            limit = 0f;
            partCount = 0;
            parts.Clear();
            renderers.Clear();
        }
        public void Invalidate()
        {
            partCount = -1;
        }
        public bool Stale(Vessel v)
        {
            return v != vessel || v == null || v.parts.Count != partCount;
        }
        public bool Due(float dt)
        {
            timer += dt;
            if (timer < (float)CrunchTuning.ShearCheckSeconds) return false;
            timer = 0f;
            return true;
        }
        public bool Prepare(Part ring, Vessel v)
        {
            Clear();
            if (ring == null || v == null || ring.vessel != v) return false;
            float ringRadius = RingRadius(ring);
            if (ringRadius <= 0f) return false;
            limit = (float)CrunchMath.RingLimit(ringRadius, CrunchTuning.TubeRadiusFactor, 0.5);
            drive = ring;
            vessel = v;
            timer = 0f;
            CachePartsOf(v);
            return true;
        }
        public bool Refresh(Part ring, Vessel v)
        {
            if (limit <= 0f || drive != ring || ring == null || v == null || ring.vessel != v) return Prepare(ring, v);
            vessel = v;
            CachePartsOf(v);
            return true;
        }
        void CachePartsOf(Vessel v)
        {
            parts.Clear();
            renderers.Clear();
            partCount = v.parts.Count;
            List<Renderer> list = new List<Renderer>();
            for (int p = 0; p < v.parts.Count; p++)
            {
                Part part = v.parts[p];
                if (part == null || part == drive || CrunchSettings.IsTubeIgnored(part.name)) continue;
                list.Clear();
                foreach (Renderer r in CrunchTube.MeshRenderers(part)) list.Add(r);
                if (list.Count == 0) continue;
                parts.Add(part);
                renderers.Add(list.ToArray());
            }
        }
        public int Find(List<Part> offenders)
        {
            offenders.Clear();
            if (drive == null || vessel == null) return 0;
            Transform frame = drive.transform;
            for (int i = 0; i < parts.Count; i++)
            {
                Part part = parts[i];
                if (part == null || part.vessel != vessel) continue;
                Renderer[] list = renderers[i];
                for (int k = 0; k < list.Length; k++)
                {
                    Renderer r = list[k];
                    if (!CrunchTube.Usable(r, null)) continue;
                    string how;
                    float box, along;
                    float radial = Reach(r, frame, out box, out along, out how);
                    if (!CrunchMath.ExceedsRing(radial, limit)) continue;
                    offenders.Add(part);
                    Debug.Log(CrunchText.LogShearDetail(PartName(part), r.name, radial, box, along, limit, how));
                    break;
                }
            }
            return offenders.Count;
        }
        static float RingRadius(Part ring)
        {
            Transform frame = ring.transform;
            float widest = 0f;
            foreach (Renderer r in CrunchTube.MeshRenderers(ring))
            {
                if (!CrunchTube.Usable(r, null)) continue;
                string how;
                float box, along;
                widest = Mathf.Max(widest, Reach(r, frame, out box, out along, out how));
            }
            return widest;
        }
        static float Reach(Renderer r, Transform frame, out float box, out float along, out string how)
        {
            box = 0f;
            along = 0f;
            how = "box";
            Bounds b;
            Transform t;
            SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
            MeshFilter mf = null;
            Mesh mesh = null;
            if (skinned != null)
            {
                b = skinned.localBounds;
                t = skinned.rootBone != null ? skinned.rootBone : r.transform;
            }
            else
            {
                mf = r.GetComponent<MeshFilter>();
                mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null) return 0f;
                b = mesh.bounds;
                t = r.transform;
            }
            Matrix4x4 toFrame;
            if (!Relative(frame, t, out toFrame)) return 0f;
            Vector3 c = b.center, e = b.extents;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 p = toFrame.MultiplyPoint3x4(c + new Vector3(e.x * x, e.y * y, e.z * z));
                        box = Mathf.Max(box, Mathf.Sqrt(p.x * p.x + p.z * p.z));
                        along = Mathf.Max(along, Mathf.Abs(p.y));
                    }
            if (skinned != null || !mesh.isReadable || mesh.vertexCount == 0 || mesh.vertexCount > CrunchTube.MaxRefineVertices) return box;
            how = "mesh";
            if (t != r.transform && !Relative(frame, r.transform, out toFrame)) return box;
            mesh.GetVertices(vertexBuffer);
            float widest = 0f;
            for (int i = 0; i < vertexBuffer.Count; i++)
            {
                Vector3 p = toFrame.MultiplyPoint3x4(vertexBuffer[i]);
                widest = Mathf.Max(widest, p.x * p.x + p.z * p.z);
            }
            return Mathf.Min(box, Mathf.Sqrt(widest));
        }
        static bool Relative(Transform from, Transform t, out Matrix4x4 result)
        {
            result = Matrix4x4.identity;
            if (from == null || t == null) return false;
            ancestors.Clear();
            for (Transform a = from; a != null; a = a.parent) ancestors.Add(a);
            Matrix4x4 up = Matrix4x4.identity;
            Transform n = t;
            while (n != null && !ancestors.Contains(n))
            {
                up = Local(n) * up;
                n = n.parent;
            }
            if (n == null) return false;
            Matrix4x4 down = Matrix4x4.identity;
            for (Transform a = from; a != n; a = a.parent) down = Local(a) * down;
            result = down.inverse * up;
            return true;
        }
        static Matrix4x4 Local(Transform t)
        {
            return Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
        }
        static string PartName(Part part)
        {
            return part.partInfo != null && !string.IsNullOrEmpty(part.partInfo.title) ? part.partInfo.title : part.name;
        }
        public static void ShearAll(List<Part> offenders)
        {
            for (int i = 0; i < offenders.Count; i++)
            {
                Part part = offenders[i];
                if (part == null || CarriedByAnother(part, offenders)) continue;
                if (part.parent != null) part.decouple(0f);
                else part.explode();
            }
        }
        static bool CarriedByAnother(Part part, List<Part> offenders)
        {
            for (Part q = part.parent; q != null; q = q.parent)
                if (offenders.Contains(q)) return true;
            return false;
        }
        public static string Describe(List<Part> offenders)
        {
            StringBuilder text = new StringBuilder();
            int shown = 0;
            for (int i = 0; i < offenders.Count && shown < MaxNamed; i++)
            {
                Part part = offenders[i];
                if (part == null) continue;
                if (shown > 0) text.Append(", ");
                text.Append(PartName(part));
                shown++;
            }
            if (offenders.Count > shown) text.Append(" and ").Append(offenders.Count - shown).Append(" more");
            return text.ToString();
        }
    }
}