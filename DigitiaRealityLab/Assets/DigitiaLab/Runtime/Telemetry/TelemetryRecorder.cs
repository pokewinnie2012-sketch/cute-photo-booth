using System;
using System.Globalization;
using System.IO;
using System.Text;
using Digitia.Lab.Core;
using Digitia.Lab.Interaction;
using UnityEngine;

namespace Digitia.Lab.Telemetry
{
    /// <summary>Writes per-step telemetry to CSV for offline analysis (one row per object per step).</summary>
    [DisallowMultipleComponent]
    public sealed class TelemetryRecorder : MonoBehaviour
    {
        public enum Scope { SelectedObject, AllObjects }

        public PhysicsTelemetry telemetry;
        public SimulationController simulation;
        public SelectionManager selection;
        public Scope scope = Scope.SelectedObject;
        [Tooltip("Folder for CSV files. Empty = <persistentDataPath>/Telemetry.")]
        public string outputFolder = "";

        public bool IsRecording => writer != null;
        public string CurrentFilePath { get; private set; }
        public long RowCount { get; private set; }

        StreamWriter writer;
        readonly StringBuilder line = new StringBuilder(256);
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public const string Header = "sim_time,step,object_id,object,mass,pos_x,pos_y,pos_z,vel_x,vel_y,vel_z,speed,acc_x,acc_y,acc_z,ang_vel,kinetic_j,rotational_j,potential_j,total_j,contacts,last_impulse";

        void Awake()
        {
            if (telemetry == null) telemetry = GetComponent<PhysicsTelemetry>();
            if (simulation == null) simulation = GetComponent<SimulationController>();
            if (selection == null) selection = GetComponent<SelectionManager>();
        }

        void OnEnable()
        {
            if (telemetry != null) telemetry.Sampled += OnSampled;
        }

        void OnDisable()
        {
            if (telemetry != null) telemetry.Sampled -= OnSampled;
            StopRecording();
        }

        public string StartRecording()
        {
            StopRecording();
            string folder = string.IsNullOrEmpty(outputFolder) ? Path.Combine(Application.persistentDataPath, "Telemetry") : outputFolder;
            Directory.CreateDirectory(folder);
            CurrentFilePath = Path.Combine(folder, $"exp001_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            writer = new StreamWriter(CurrentFilePath, false, new UTF8Encoding(false));
            writer.WriteLine(Header);
            RowCount = 0;
            Debug.Log($"[DigitiaLab] Recording telemetry to {CurrentFilePath}");
            return CurrentFilePath;
        }

        public void StopRecording()
        {
            if (writer == null) return;
            writer.Flush();
            writer.Dispose();
            writer = null;
            Debug.Log($"[DigitiaLab] Telemetry saved ({RowCount} rows): {CurrentFilePath}");
        }

        void OnSampled(float dt)
        {
            if (writer == null) return;
            if (scope == Scope.SelectedObject)
            {
                var s = selection != null ? selection.Selected : null;
                if (s != null) WriteRow(s);
            }
            else
            {
                foreach (var o in LabObject.All) WriteRow(o);
            }
        }

        void WriteRow(LabObject o)
        {
            var t = o.Telemetry;
            line.Clear();
            Append(simulation != null ? simulation.SimulationTime : 0d).Append(',');
            line.Append(simulation != null ? simulation.StepCount : 0).Append(',');
            line.Append(o.Id).Append(',');
            line.Append('"').Append(o.DisplayName.Replace("\"", "'")).Append('"').Append(',');
            Append(o.Mass).Append(',');
            Append(t.Position).Append(',');
            Append(t.Velocity).Append(',');
            Append(t.Speed).Append(',');
            Append(t.Acceleration).Append(',');
            Append(t.AngularVelocity.magnitude).Append(',');
            Append(t.KineticEnergy).Append(',');
            Append(t.RotationalEnergy).Append(',');
            Append(t.PotentialEnergy).Append(',');
            Append(t.TotalEnergy).Append(',');
            line.Append(t.ContactCount).Append(',');
            Append(t.LastImpactImpulse);
            writer.WriteLine(line.ToString());
            RowCount++;
        }

        StringBuilder Append(double v) => line.Append(v.ToString("0.#####", Inv));
        StringBuilder Append(float v) => line.Append(v.ToString("0.#####", Inv));
        StringBuilder Append(Vector3 v) => line.Append(v.x.ToString("0.#####", Inv)).Append(',')
            .Append(v.y.ToString("0.#####", Inv)).Append(',').Append(v.z.ToString("0.#####", Inv));
    }
}
