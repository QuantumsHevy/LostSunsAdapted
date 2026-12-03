using System.Collections.Generic;
using System.Text;
using CrunchDrives.Core;
using UnityEngine;
namespace CrunchDrives
{
    // Finds parts reaching past the drive ring's radius (a flat cylinder along the whole craft) and shears them off.
    public sealed class CrunchShear
    {
        const int MaxNamed = 4;
        Part drive;
        Vessel vessel;
        float limit;
        float timer;
        int partCount;
        readonly List<Part> parts = new List<Part>();
        readonly List<Renderer[]> renderers = new List<Renderer[]>();
        public float Limit { get { return limit; } }
        public void Clear()
        {
            drive = null;
            vessel = null;
            limit = 0f;
            parts.Clear();
            renderers.Clear();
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
            drive = ring;
            vessel = v;
            timer = 0f;
            limit = (float)CrunchMath.RingLimit(ringRadius, CrunchTuning.TubeRadiusFactor, 0.5);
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
            return true;
        }
        public int Find(List<Part> offenders)
        {
            offenders.Clear();
            if (drive == null || vessel == null) return 0;
            Vector3 center = drive.transform.position;
            Vector3 axis = drive.transform.up;
            for (int i = 0; i < parts.Count; i++)
            {
                Part part = parts[i];
                if (part == null || part.vessel != vessel) continue;
                Renderer[] list = renderers[i];
                bool over = false;
                for (int k = 0; k < list.Length && !over; k++)
                {
                    Renderer r = list[k];
                    if (!CrunchTube.Usable(r, null)) continue;
                    int n = CrunchTube.ObbCorners(r);
                    float box = 0f;
                    for (int c = 0; c < n; c++) box = Mathf.Max(box, Radial(CrunchTube.corners[c], center, axis));
                    if (box <= limit) continue;
                    string how;
                    over = CrunchMath.ExceedsRing(CrunchTube.MeshRadial(r, center, axis, box, out how), limit);
                }
                if (over) offenders.Add(part);
            }
            return offenders.Count;
        }
        static float RingRadius(Part ring)
        {
            Vector3 center = ring.transform.position;
            Vector3 axis = ring.transform.up;
            float widest = 0f;
            foreach (Renderer r in CrunchTube.MeshRenderers(ring))
            {
                if (!CrunchTube.Usable(r, null)) continue;
                int n = CrunchTube.ObbCorners(r);
                float box = 0f;
                for (int c = 0; c < n; c++) box = Mathf.Max(box, Radial(CrunchTube.corners[c], center, axis));
                string how;
                widest = Mathf.Max(widest, CrunchTube.MeshRadial(r, center, axis, box, out how));
            }
            return widest;
        }
        static float Radial(Vector3 point, Vector3 center, Vector3 axis)
        {
            Vector3 offset = point - center;
            float along = Vector3.Dot(offset, axis);
            return Mathf.Sqrt(Mathf.Max(0f, offset.sqrMagnitude - along * along));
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
                string name = part.partInfo != null && !string.IsNullOrEmpty(part.partInfo.title) ? part.partInfo.title : part.name;
                if (shown > 0) text.Append(", ");
                text.Append(name);
                shown++;
            }
            if (offenders.Count > shown) text.Append(" and ").Append(offenders.Count - shown).Append(" more");
            return text.ToString();
        }
    }
}