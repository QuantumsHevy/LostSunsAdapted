using System;
using System.Reflection;
using CrunchDrives.Core;
using UnityEngine;
namespace CrunchDrives
{
    internal interface IDriveHeat
    {
        string Name { get; }
        double Fraction { get; }
        void Deposit(double kilojoules, double seconds);
        void Tick();
        void Clear();
        void Reset();
    }
    internal static class DriveHeat
    {
        public static bool SystemHeatInstalled()
        {
            try
            {
                foreach (AssemblyLoader.LoadedAssembly a in AssemblyLoader.loadedAssemblies)
                    if (a.name == "SystemHeat") return true;
            }
            catch (Exception) { }
            return false;
        }
        public static IDriveHeat Create(ModuleCrunchDrive drive)
        {
            if (SystemHeatInstalled())
            {
                IDriveHeat link = SystemHeatLink.TryCreate(drive);
                if (link != null) return link;
            }
            ModuleCoreHeat core = drive.part.FindModuleImplementing<ModuleCoreHeat>();
            if (core != null) return new StockHeat(drive, core);
            Debug.Log(CrunchText.LogHeatNone);
            return new NoHeat();
        }
    }
    internal class NoHeat : IDriveHeat
    {
        public string Name { get { return CrunchText.HeatBackendNone; } }
        public double Fraction { get { return 0.0; } }
        public void Deposit(double kilojoules, double seconds) { }
        public void Tick() { }
        public void Clear() { }
        public void Reset() { }
    }
    internal class StockHeat : IDriveHeat
    {
        readonly ModuleCrunchDrive drive;
        readonly ModuleCoreHeat core;
        public StockHeat(ModuleCrunchDrive drive, ModuleCoreHeat core)
        {
            this.drive = drive;
            this.core = core;
        }
        public string Name { get { return CrunchText.HeatBackendStock; } }
        public double Fraction
        {
            get
            {
                Part p = drive.part;
                double part = CrunchMath.TemperatureFraction(p.temperature, p.maxTemp);
                double inner = CrunchMath.TemperatureFraction(core.CoreTemperature, core.CoreShutdownTemp);
                return System.Math.Max(part, inner);
            }
        }
        public void Deposit(double kilojoules, double seconds)
        {
            if (kilojoules > 0.0) core.AddEnergyToCore(kilojoules);
        }
        public void Tick() { }
        public void Clear() { }
        public void Reset() { }
    }
    internal class SystemHeatLink : IDriveHeat
    {
        static readonly string[] TemperatureNames = { "currentLoopTemperature", "LoopTemperature", "loopTemperature" };
        readonly PartModule module;
        readonly MethodInfo addFlux;
        readonly MemberInfo temperature;
        readonly string sourceId;
        readonly double limit;
        readonly double outlet;
        double flux;
        bool pushed;
        bool failed;
        SystemHeatLink(PartModule module, MethodInfo addFlux, MemberInfo temperature, string sourceId, double limit, double outlet)
        {
            this.module = module;
            this.addFlux = addFlux;
            this.temperature = temperature;
            this.sourceId = sourceId;
            this.limit = limit;
            this.outlet = outlet;
        }
        public string Name { get { return CrunchText.HeatBackendSystemHeat; } }
        public double Fraction
        {
            get
            {
                if (temperature == null) return 0.0;
                try
                {
                    object value = temperature is PropertyInfo
                        ? ((PropertyInfo)temperature).GetValue(module, null)
                        : ((FieldInfo)temperature).GetValue(module);
                    return CrunchMath.TemperatureFraction(Convert.ToDouble(value), limit);
                }
                catch (Exception) { return 0.0; }
            }
        }
        public void Deposit(double kilojoules, double seconds)
        {
            flux = seconds > 0.0 ? System.Math.Max(0.0, kilojoules) / seconds : 0.0;
        }
        public void Tick()
        {
            if (flux <= 0.0 && !pushed) return;
            Push(flux);
            pushed = flux > 0.0;
            flux = 0.0;
        }
        public void Clear()
        {
            flux = 0.0;
            if (pushed) Push(0.0);
            pushed = false;
        }
        public void Reset()
        {
            flux = 0.0;
            pushed = false;
            Push(0.0);
        }
        public void Preview(double kilowatts)
        {
            Push(kilowatts);
        }
        void Push(double kilowatts)
        {
            if (failed) return;
            try
            {
                ParameterInfo[] ps = addFlux.GetParameters();
                object[] args =
                {
                    sourceId,
                    Convert.ChangeType(outlet, ps[1].ParameterType),
                    Convert.ChangeType(kilowatts, ps[2].ParameterType),
                    kilowatts > 0.0
                };
                addFlux.Invoke(module, args);
            }
            catch (Exception e)
            {
                failed = true;
                Debug.Log(CrunchText.LogHeatPushFailed(e.Message));
            }
        }
        public static SystemHeatLink TryCreate(ModuleCrunchDrive drive)
        {
            try
            {
                PartModule found = null;
                for (int i = 0; i < drive.part.Modules.Count; i++)
                {
                    PartModule m = drive.part.Modules[i];
                    if (m.GetType().Name != "ModuleSystemHeat") continue;
                    FieldInfo id = m.GetType().GetField("moduleID", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (found == null) found = m;
                    if (id != null && (id.GetValue(m) as string) == drive.SystemHeatModuleId) { found = m; break; }
                }
                if (found == null)
                {
                    Debug.Log(CrunchText.LogSystemHeatMissing);
                    return null;
                }
                Type type = found.GetType();
                MethodInfo flux = null;
                foreach (MethodInfo candidate in type.GetMethods(BindingFlags.Instance | BindingFlags.Public))
                {
                    if (candidate.Name != "AddFlux") continue;
                    ParameterInfo[] ps = candidate.GetParameters();
                    if (ps.Length == 4 && ps[0].ParameterType == typeof(string) && ps[3].ParameterType == typeof(bool)) { flux = candidate; break; }
                }
                if (flux == null)
                {
                    Debug.Log(CrunchText.LogSystemHeatNoFlux(Describe(type)));
                    return null;
                }
                MemberInfo temperature = null;
                for (int i = 0; i < TemperatureNames.Length && temperature == null; i++)
                {
                    temperature = type.GetProperty(TemperatureNames[i], BindingFlags.Instance | BindingFlags.Public);
                    if (temperature == null) temperature = type.GetField(TemperatureNames[i], BindingFlags.Instance | BindingFlags.Public);
                }
                if (temperature == null) Debug.Log(CrunchText.LogSystemHeatNoTemperature(Describe(type)));
                return new SystemHeatLink(found, flux, temperature, drive.SystemHeatModuleId, drive.HeatLimitK, drive.HeatOutletTemperatureK);
            }
            catch (Exception e)
            {
                Debug.Log(CrunchText.LogSystemHeatFailed(e.Message));
                return null;
            }
        }
        static string Describe(Type type)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (MemberInfo m in type.GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                if (m.MemberType != MemberTypes.Method && m.MemberType != MemberTypes.Property && m.MemberType != MemberTypes.Field) continue;
                string n = m.Name;
                if (n.IndexOf("Flux", StringComparison.OrdinalIgnoreCase) < 0 && n.IndexOf("Temp", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(n);
            }
            return sb.ToString();
        }
    }
}