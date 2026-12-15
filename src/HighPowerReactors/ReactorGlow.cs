using System.Collections.Generic;
using UnityEngine;
namespace HighPowerReactors
{
    public class ReactorGlow
    {
        const float RecollectSeconds = 1f;
        static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        float nextCollect;
        int logged = -1;
        float level;
        float sent = -1f;
        public void Reset()
        {
            Release();
            nextCollect = 0f;
            logged = -1;
        }
        public float Level { get { return level; } }
        public void Update(Part part, bool on, float riseSeconds, float fallSeconds)
        {
            float target = on ? 1f : 0f;
            float seconds = target > level ? riseSeconds : fallSeconds;
            level = seconds > 0f ? Mathf.MoveTowards(level, target, Time.deltaTime / seconds) : target;
            if (Time.unscaledTime >= nextCollect) Collect(part);
            if (renderers.Count == 0) return;
            if (Mathf.Abs(level - sent) < 0.002f && !(level == 0f && sent != 0f) && !(level == 1f && sent != 1f)) return;
            sent = level;
            Color emissive = new Color(level, level, level, level);
            for (int i = 0; i < renderers.Count; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(EmissiveColorId, emissive);
                r.SetPropertyBlock(block);
            }
        }
        static bool Owns(Transform root, Transform t)
        {
            for (Transform c = t; c != null; c = c.parent)
            {
                if (c == root) return true;
                if (c.GetComponent<Part>() != null) return false;
            }
            return false;
        }
        void Collect(Part part)
        {
            nextCollect = Time.unscaledTime + RecollectSeconds;
            renderers.Clear();
            sent = -1f;
            Renderer[] all = part.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Renderer r = all[i];
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!Owns(part.transform, r.transform)) continue;
                Material shared = r.sharedMaterial;
                if (shared == null || !shared.HasProperty(EmissiveColorId)) continue;
                renderers.Add(r);
            }
            if (renderers.Count == logged) return;
            logged = renderers.Count;
            if (renderers.Count == 0) Debug.Log(ReactorText.LogNoGlowMaterial);
            else Debug.Log(ReactorText.LogGlowMaterials(renderers.Count, all.Length));
        }
        public void Release()
        {
            renderers.Clear();
            sent = -1f;
        }
    }
}