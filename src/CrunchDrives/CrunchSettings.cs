using System;
using System.Collections.Generic;
using System.Globalization;
namespace CrunchDrives
{
    public struct BodyZone
    {
        public double Radii;            // Zone radius as a multiple of the body's radius; 0 = unset.
        public double Radius;           // Zone radius in meters from the body's centre; 0 = unset.
        public double MaxAcceleration;  // Gravity allowed at the zone's edge in m/s^2; negative = use the global limit, 0 = no limit.
        public static BodyZone None
        {
            get
            {
                BodyZone z = new BodyZone();
                z.MaxAcceleration = -1.0;
                return z;
            }
        }
    }
    public static class CrunchSettings
    {
        const string NodeName = "LSA_CRUNCHDRIVES_SETTINGS";
        const string BodyNodeName = "LSA_CRUNCHDRIVES_BODY";
        public static bool AllowWarp = CrunchTuning.DefaultAllowWarp;
        public static bool AllowNearbyCraft = CrunchTuning.DefaultAllowNearbyCraft;
        public static bool UseTurnController = CrunchTuning.DefaultUseTurnController;
        public static double DropoutMultiplier = CrunchTuning.DefaultDropoutMultiplier;
        public static bool LooseStart = CrunchTuning.DefaultLooseStart;
        public static bool IgnoreDropout = CrunchTuning.DefaultIgnoreDropout;
        public static bool RefuseWhenUnsafe = CrunchTuning.DefaultRefuseWhenUnsafe;
        public static double MaxZoneAcceleration = CrunchTuning.DefaultMaxZoneAcceleration;
        static readonly Dictionary<string, BodyZone> bodyZones = new Dictionary<string, BodyZone>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> tubeIgnored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static bool loaded;
        public static bool IsTubeIgnored(string partName)
        {
            return !string.IsNullOrEmpty(partName) && tubeIgnored.Contains(partName);
        }
        public static BodyZone ZoneFor(string bodyName)
        {
            BodyZone zone;
            if (!string.IsNullOrEmpty(bodyName) && bodyZones.TryGetValue(bodyName, out zone)) return zone;
            return BodyZone.None;
        }
        public static void EnsureLoaded()
        {
            if (!loaded) Load();
        }
        public static void Load()
        {
            loaded = true;
            AllowWarp = CrunchTuning.DefaultAllowWarp;
            AllowNearbyCraft = CrunchTuning.DefaultAllowNearbyCraft;
            UseTurnController = CrunchTuning.DefaultUseTurnController;
            DropoutMultiplier = CrunchTuning.DefaultDropoutMultiplier;
            LooseStart = CrunchTuning.DefaultLooseStart;
            IgnoreDropout = CrunchTuning.DefaultIgnoreDropout;
            RefuseWhenUnsafe = CrunchTuning.DefaultRefuseWhenUnsafe;
            MaxZoneAcceleration = CrunchTuning.DefaultMaxZoneAcceleration;
            bodyZones.Clear();
            tubeIgnored.Clear();
            for (int i = 0; i < CrunchTuning.DefaultTubeIgnoredParts.Length; i++) tubeIgnored.Add(CrunchTuning.DefaultTubeIgnoredParts[i]);
            ConfigNode[] nodes = GameDatabase.Instance != null ? GameDatabase.Instance.GetConfigNodes(NodeName) : null;
            if (nodes == null || nodes.Length == 0)
            {
                UnityEngine.Debug.Log(CrunchText.LogSettingsMissing);
                ReadBodyZones();
                return;
            }
            ConfigNode node = nodes[nodes.Length - 1];
            ReadBool(node, "allowTimeWarp", ref AllowWarp);
            ReadBool(node, "allowNearbyCraft", ref AllowNearbyCraft);
            ReadBool(node, "useTurnController", ref UseTurnController);
            ReadBool(node, "looseStartConditions", ref LooseStart);
            ReadBool(node, "ignoreDropoutSpheres", ref IgnoreDropout);
            ReadBool(node, "refuseWhenUnsafe", ref RefuseWhenUnsafe);
            double multiplier = DropoutMultiplier;
            ReadDouble(node, "dropoutSphereMultiplier", ref multiplier);
            if (multiplier > 0.0) DropoutMultiplier = multiplier;
            else UnityEngine.Debug.Log(CrunchText.LogSettingsBadValue("dropoutSphereMultiplier", node.GetValue("dropoutSphereMultiplier")));
            ReadIgnoredParts(node);
            ReadNonNegative(node, "maxZoneAcceleration", ref MaxZoneAcceleration);
            UnityEngine.Debug.Log(CrunchText.LogSettingsLoaded(AllowWarp, AllowNearbyCraft, UseTurnController, DropoutMultiplier, LooseStart, IgnoreDropout));
            UnityEngine.Debug.Log(CrunchText.LogSettingsSafety(RefuseWhenUnsafe));
            UnityEngine.Debug.Log(CrunchText.LogSettingsTubeIgnored(string.Join(", ", new List<string>(tubeIgnored).ToArray())));
            ReadBodyZones();
        }
        static void ReadBodyZones()
        {
            ConfigNode[] nodes = GameDatabase.Instance != null ? GameDatabase.Instance.GetConfigNodes(BodyNodeName) : null;
            int count = 0;
            if (nodes != null)
            {
                for (int i = 0; i < nodes.Length; i++)
                {
                    string name = nodes[i].GetValue("name");
                    name = name != null ? name.Trim() : "";
                    if (name.Length == 0)
                    {
                        UnityEngine.Debug.Log(CrunchText.LogBodyZoneNoName);
                        continue;
                    }
                    BodyZone zone;
                    if (!bodyZones.TryGetValue(name, out zone)) zone = BodyZone.None;
                    ReadNonNegative(nodes[i], "dropoutRadii", ref zone.Radii);
                    ReadNonNegative(nodes[i], "dropoutRadius", ref zone.Radius);
                    ReadNonNegative(nodes[i], "maxAcceleration", ref zone.MaxAcceleration);
                    bodyZones[name] = zone;
                    count++;
                    UnityEngine.Debug.Log(CrunchText.LogBodyZone(name, zone.Radii, zone.Radius, zone.MaxAcceleration));
                }
            }
            UnityEngine.Debug.Log(CrunchText.LogSettingsZones(MaxZoneAcceleration, count));
        }
        static void ReadIgnoredParts(ConfigNode node)
        {
            string[] values = node.GetValues("tubeIgnoredPart");
            if (values == null || values.Length == 0) return;
            tubeIgnored.Clear();
            for (int i = 0; i < values.Length; i++)
            {
                string name = values[i] != null ? values[i].Trim() : "";
                if (name.Length > 0) tubeIgnored.Add(name);
            }
        }
        static void ReadBool(ConfigNode node, string key, ref bool value)
        {
            string text = node.GetValue(key);
            if (string.IsNullOrEmpty(text)) return;
            bool parsed;
            if (bool.TryParse(text.Trim(), out parsed)) value = parsed;
            else UnityEngine.Debug.Log(CrunchText.LogSettingsBadValue(key, text));
        }
        static void ReadNonNegative(ConfigNode node, string key, ref double value)
        {
            string text = node.GetValue(key);
            if (string.IsNullOrEmpty(text)) return;
            double parsed;
            if (double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) && parsed >= 0.0) value = parsed;
            else UnityEngine.Debug.Log(CrunchText.LogSettingsBadValue(key, text));
        }
        static void ReadDouble(ConfigNode node, string key, ref double value)
        {
            string text = node.GetValue(key);
            if (string.IsNullOrEmpty(text)) return;
            double parsed;
            if (double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)) value = parsed;
            else UnityEngine.Debug.Log(CrunchText.LogSettingsBadValue(key, text));
        }
    }
}