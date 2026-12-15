using System;
using System.Reflection;
using UnityEngine;
namespace HighPowerReactors
{
    internal class ReactorHeatPreview
    {
        const string SourceId = "editorpreview";
        PartModule heatModule;
        MethodInfo addFlux;
        float power;
        float outlet;
        bool failed;
        public void Attach(Part part, PartModule reactor, bool log)
        {
            try
            {
                for (int i = 0; i < part.Modules.Count; i++)
                {
                    PartModule adapter = part.Modules[i];
                    if (adapter.GetType().Name != "ModuleSystemHeatBaseConverterAdapter") continue;
                    int index = Convert.ToInt32(Read(adapter, "converterModuleIndex"));
                    if (index >= 0 && part.Modules[index] != reactor) continue;
                    string id = Read(adapter, "systemHeatModuleID") as string;
                    power = Convert.ToSingle(Read(adapter, "systemPower"));
                    outlet = Convert.ToSingle(Read(adapter, "systemOutletTemperature"));
                    heatModule = FindHeat(part, id);
                    if (heatModule == null) return;
                    foreach (MethodInfo m in heatModule.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public))
                    {
                        ParameterInfo[] ps = m.GetParameters();
                        if (m.Name == "AddFlux" && ps.Length == 4 && ps[0].ParameterType == typeof(string) && ps[3].ParameterType == typeof(bool)) { addFlux = m; break; }
                    }
                    if (addFlux != null && log) Debug.Log(ReactorText.LogHeatPreview(part.partInfo != null ? part.partInfo.name : part.name, power, outlet));
                    return;
                }
            }
            catch (Exception e)
            {
                failed = true;
                Debug.Log(ReactorText.LogHeatPreviewFailed(e.Message));
            }
        }
        public void Clear()
        {
            if (addFlux == null || failed) return;
            try
            {
                addFlux.Invoke(heatModule, new object[] { SourceId, outlet, 0f, false });
            }
            catch (Exception e)
            {
                failed = true;
                Debug.Log(ReactorText.LogHeatPreviewFailed(e.Message));
            }
        }
        public void Update(bool activated)
        {
            if (addFlux == null || failed) return;
            try
            {
                addFlux.Invoke(heatModule, new object[] { SourceId, outlet, activated ? 0f : power, !activated });
            }
            catch (Exception e)
            {
                failed = true;
                Debug.Log(ReactorText.LogHeatPreviewFailed(e.Message));
            }
        }
        static object Read(PartModule m, string field)
        {
            FieldInfo f = m.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return f != null ? f.GetValue(m) : null;
        }
        static PartModule FindHeat(Part part, string id)
        {
            PartModule first = null;
            for (int i = 0; i < part.Modules.Count; i++)
            {
                PartModule m = part.Modules[i];
                if (m.GetType().Name != "ModuleSystemHeat") continue;
                if (first == null) first = m;
                if (string.IsNullOrEmpty(id) || Read(m, "moduleID") as string == id) return m;
            }
            return first;
        }
    }
}