using System;
using Digitia.Lab.Core;
using Digitia.Lab.Interaction;
using Digitia.Lab.Telemetry;
using Digitia.Lab.Visualization;
using UnityEngine;

namespace Digitia.Lab.UI
{
    /// <summary>
    /// Laboratory interface: simulation controls and spawner (left), inspector and telemetry
    /// (right), status pill (top) and key help (bottom). Immediate-mode GUI so it needs no
    /// assets and is trivial to extend; it only talks to the systems through their public API.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-500)] // computes PointerOverUI before interaction reads it
    public sealed class LabHUD : MonoBehaviour
    {
        public SimulationController simulation;
        public ObjectSpawner spawner;
        public SelectionManager selection;
        public GrabController grab;
        public PhysicsTelemetry telemetry;
        public TelemetryRecorder recorder;
        public SelectionVisualizer visualizer;
        public LabCameraController navigation;

        public bool visible = true;
        [Tooltip("0 = automatic based on screen height.")]
        public float uiScale;

        const float PanelWidth = 312f;
        const float Margin = 12f;
        const float LabelWidth = 118f;

        enum Graph { Speed, Height, Energy }

        static readonly string[] ShapeNames = Enum.GetNames(typeof(LabShape));
        static readonly string[] CombineNames = { "Avg", "Mul", "Min", "Max" };
        static readonly string[] GraphNames = { "Speed", "Height", "Energy" };
        static readonly string[] ScopeNames = { "Selected", "All objects" };
        static string[] presetNames;

        Vector2 leftScroll, rightScroll;
        Rect leftRect, rightRect, bottomRect;
        Graph graph;
        bool keepDensity = true;
        string toast;
        float toastUntil;

        // Styles
        bool stylesReady;
        GUIStyle panel, title, subtitle, header, label, value, button, selectedButton, small, slider, thumb, pill, graphLabel;
        Texture2D white;

        static readonly Color Accent = new Color(0.27f, 0.80f, 0.95f);
        static readonly Color Running = new Color(0.40f, 0.95f, 0.55f);
        static readonly Color Paused = new Color(1.00f, 0.72f, 0.25f);
        static readonly Color TextColor = new Color(0.88f, 0.91f, 0.94f);
        static readonly Color DimText = new Color(0.58f, 0.63f, 0.69f);

        float Scale => uiScale > 0f ? uiScale : Mathf.Clamp(Screen.height / 1000f, 1f, 2.5f);

        void Awake()
        {
            if (simulation == null) simulation = GetComponent<SimulationController>();
            if (spawner == null) spawner = GetComponent<ObjectSpawner>();
            if (selection == null) selection = GetComponent<SelectionManager>();
            if (grab == null) grab = GetComponent<GrabController>();
            if (telemetry == null) telemetry = GetComponent<PhysicsTelemetry>();
            if (recorder == null) recorder = GetComponent<TelemetryRecorder>();
            if (visualizer == null) visualizer = GetComponent<SelectionVisualizer>();
            if (navigation == null) navigation = FindAnyObjectByType<LabCameraController>();
        }

        void Update()
        {
            if (LabInput.GetKeyDown(LabKey.H) || LabInput.GetKeyDown(LabKey.F1)) visible = !visible;

            bool looking = navigation != null && navigation.IsLooking;
            if (!visible || looking)
            {
                LabUIState.PointerOverUI = false;
                return;
            }
            float s = Scale;
            Vector2 m = LabInput.MousePosition;
            var gui = new Vector2(m.x / s, (Screen.height - m.y) / s);
            LabUIState.PointerOverUI = leftRect.Contains(gui) || rightRect.Contains(gui) || bottomRect.Contains(gui);
        }

        void OnDisable() => LabUIState.PointerOverUI = false;

        public void ShowToast(string message, float seconds = 3f)
        {
            toast = message;
            toastUntil = Time.unscaledTime + seconds;
        }

        #region Layout

        void OnGUI()
        {
            EnsureStyles();
            float s = Scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float sw = Screen.width / s, sh = Screen.height / s;

            DrawCrosshair(sw, sh);
            DrawStatusPill(sw);

            if (!visible)
            {
                leftRect = rightRect = bottomRect = Rect.zero;
                GUI.Label(new Rect(Margin, sh - 26f, 400f, 22f), "H — show laboratory interface", small);
                return;
            }

            var area = new Rect(Margin, Margin, PanelWidth, sh - Margin * 2f - 30f);
            leftRect = DrawPanel(area, leftRect, ref leftScroll, DrawLeftPanel);
            area.x = sw - PanelWidth - Margin;
            rightRect = DrawPanel(area, rightRect, ref rightScroll, DrawRightPanel);
            bottomRect = new Rect(0f, sh - 28f, sw, 28f);
            DrawHelpBar(bottomRect);
            DrawToast(sw, sh);
        }

        /// <summary>Draws a scrollable panel; returns the on-screen rect it occupies (for click blocking).</summary>
        Rect DrawPanel(Rect area, Rect previous, ref Vector2 scroll, Action content)
        {
            GUILayout.BeginArea(area);
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUIStyle.none);
            GUILayout.BeginVertical(panel);
            content();
            GUILayout.EndVertical();
            var last = GUILayoutUtility.GetLastRect();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            // Layout-pass rects are placeholders; only trust rects from real events.
            if (Event.current.type == EventType.Layout) return previous;
            return new Rect(area.x, area.y, area.width, Mathf.Min(last.height, area.height));
        }

        void DrawLeftPanel()
        {
            GUILayout.Label("DIGITIA REALITY LAB", title);
            GUILayout.Label("Experiment 001 · Physics Laboratory", subtitle);
            DrawSimulationSection();
            DrawSpawnSection();
            DrawInteractionSection();
        }

        void DrawRightPanel()
        {
            DrawInspectorSection();
            DrawTelemetrySection();
            DrawWorldSection();
            DrawRecordingSection();
        }

        #endregion

        #region Sections

        void DrawSimulationSection()
        {
            Section("Simulation");
            if (simulation == null) { GUILayout.Label("No SimulationController.", label); return; }

            var c = GUI.contentColor;
            GUI.contentColor = simulation.IsPaused ? Paused : Running;
            GUILayout.Label(simulation.IsPaused ? "■ PAUSED" : "● RUNNING", header);
            GUI.contentColor = c;
            Row("Simulated time", $"{simulation.SimulationTime:0.000} s");
            Row("Physics steps", $"{simulation.StepCount}  @ {simulation.PhysicsRate} Hz");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(simulation.IsPaused ? "Resume" : "Pause", button)) simulation.TogglePause();
            if (GUILayout.Button("Step", button)) simulation.Step();
            if (GUILayout.Button("Step ×10", button)) simulation.Step(10);
            if (GUILayout.Button("Reset", button)) { simulation.ResetSimulation(); ShowToast("Simulation reset"); }
            GUILayout.EndHorizontal();

            float speed = simulation.Speed;
            if (LogSlider("Speed", ref speed, SimulationController.MinSpeed, SimulationController.MaxSpeed, $"{speed:0.00}×"))
                simulation.Speed = speed;
            GUILayout.BeginHorizontal();
            foreach (var p in new[] { 0.1f, 0.25f, 0.5f, 1f, 2f })
                if (GUILayout.Button(p + "×", Mathf.Approximately(simulation.Speed, p) ? selectedButton : button)) simulation.Speed = p;
            GUILayout.EndHorizontal();

            float g = -simulation.Gravity.y;
            if (Slider("Gravity", ref g, 0f, 25f, $"{g:0.00} m/s²")) simulation.Gravity = new Vector3(0f, -g, 0f);
            GUILayout.BeginHorizontal();
            GravityButton("Earth", 9.81f);
            GravityButton("Moon", 1.62f);
            GravityButton("Mars", 3.71f);
            GravityButton("Zero", 0f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Physics rate", label, GUILayout.Width(LabelWidth - 20f));
            foreach (var hz in new[] { 50, 100, 200 })
                if (GUILayout.Button(hz + " Hz", simulation.PhysicsRate == hz ? selectedButton : button)) simulation.PhysicsRate = hz;
            GUILayout.EndHorizontal();
        }

        void GravityButton(string name, float g)
        {
            bool active = Mathf.Abs(-simulation.Gravity.y - g) < 0.005f && simulation.Gravity.x == 0f && simulation.Gravity.z == 0f;
            if (GUILayout.Button(name, active ? selectedButton : button)) simulation.Gravity = new Vector3(0f, -g, 0f);
        }

        void DrawSpawnSection()
        {
            Section("Spawn");
            if (spawner == null) { GUILayout.Label("No ObjectSpawner.", label); return; }
            if (presetNames == null)
            {
                presetNames = new string[MaterialPreset.All.Count];
                for (int i = 0; i < presetNames.Length; i++) presetNames[i] = MaterialPreset.All[i].Name;
            }

            spawner.shape = (LabShape)GUILayout.Toolbar((int)spawner.shape, ShapeNames, button);
            GUILayout.Space(2f);
            spawner.presetIndex = GUILayout.SelectionGrid(spawner.presetIndex, presetNames, 3, button);
            float size = spawner.size;
            if (Slider("Size", ref size, 0.1f, 2f, $"{size:0.00} m")) spawner.size = size;
            Row("Mass (ρ·V)", $"{spawner.PreviewMass:0.###} kg  ({spawner.Preset.Density:0} kg/m³)");

            var view = SpawnView;
            GUILayout.BeginHorizontal();
            GUI.enabled = view != null;
            if (GUILayout.Button("Spawn", button)) { var o = spawner.SpawnInFrontOf(view); if (o != null && selection != null) selection.Select(o); }
            if (GUILayout.Button("Spawn ×5", button)) spawner.SpawnColumn(view, 5);
            GUI.enabled = true;
            if (GUILayout.Button("Clear spawned", button)) ShowToast($"Removed {spawner.ClearSpawned()} objects");
            GUILayout.EndHorizontal();
            Row("Objects", $"{LabObject.All.Count}  (spawned {spawner.SpawnedCount})");
        }

        void DrawInteractionSection()
        {
            Section("Interaction");
            if (grab != null)
            {
                float f = grab.maxForce;
                if (LogSlider("Grab force", ref f, 50f, 50000f, $"{f:0} N")) grab.maxForce = f;
                float sp = grab.throwSpeed;
                if (Slider("Throw speed", ref sp, 1f, 40f, $"{sp:0.0} m/s")) grab.throwSpeed = sp;
                float imp = grab.maxThrowImpulse;
                if (LogSlider("Throw impulse", ref imp, 5f, 5000f, $"{imp:0} N·s")) grab.maxThrowImpulse = imp;
            }
            if (visualizer != null)
            {
                GUILayout.BeginHorizontal();
                visualizer.showBounds = GUILayout.Toggle(visualizer.showBounds, "Bounds", button);
                visualizer.showVelocity = GUILayout.Toggle(visualizer.showVelocity, "Velocity", button);
                visualizer.showTrail = GUILayout.Toggle(visualizer.showTrail, "Trail", button);
                GUILayout.EndHorizontal();
            }
            if (navigation != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Navigation", label, GUILayout.Width(LabelWidth - 20f));
                if (GUILayout.Button("Walk", navigation.mode == LabCameraController.Mode.Walk ? selectedButton : button)) navigation.mode = LabCameraController.Mode.Walk;
                if (GUILayout.Button("Fly", navigation.mode == LabCameraController.Mode.Fly ? selectedButton : button)) navigation.mode = LabCameraController.Mode.Fly;
                GUILayout.EndHorizontal();
            }
        }

        void DrawInspectorSection()
        {
            Section("Inspector");
            var o = selection != null ? selection.Selected : null;
            if (o == null)
            {
                GUILayout.Label("No object selected.\nLeft-click an object to select it; hold to grab.", small);
                return;
            }

            GUILayout.Label(o.DisplayName, header);
            GUILayout.Label($"#{o.Id} · {o.Shape} · {o.MaterialName}{(o.IsSpawned ? " · spawned" : " · authored")}{(o.IsHeld ? " · HELD" : "")}", small);

            float mass = o.Mass;
            if (LogSlider("Mass", ref mass, 0.01f, 10000f, $"{mass:0.###} kg")) o.Mass = mass;
            Row("Volume / density", $"{o.Volume:0.####} m³ · {o.Density:0} kg/m³");

            float scale = o.ScaleFactor;
            if (Slider("Size factor", ref scale, 0.25f, 4f, $"{scale:0.00}×")) o.SetScaleFactor(scale, keepDensity);
            keepDensity = GUILayout.Toggle(keepDensity, keepDensity ? "Resize keeps density (mass scales)" : "Resize keeps mass", button);

            float ld = o.LinearDamping;
            if (Slider("Linear damping", ref ld, 0f, 5f, $"{ld:0.000}")) o.LinearDamping = ld;
            float ad = o.AngularDamping;
            if (Slider("Angular damping", ref ad, 0f, 5f, $"{ad:0.000}")) o.AngularDamping = ad;
            float df = o.DynamicFriction;
            if (Slider("Dynamic friction", ref df, 0f, 1.5f, $"{df:0.00}")) o.DynamicFriction = df;
            float sf = o.StaticFriction;
            if (Slider("Static friction", ref sf, 0f, 1.5f, $"{sf:0.00}")) o.StaticFriction = sf;
            float b = o.Bounciness;
            if (Slider("Bounciness", ref b, 0f, 1f, $"{b:0.00}")) o.Bounciness = b;

            var fc = (PhysicsMaterialCombine)ToolbarRow("Friction mix", (int)o.FrictionCombine, CombineNames);
            if (fc != o.FrictionCombine) o.FrictionCombine = fc;
            var bc = (PhysicsMaterialCombine)ToolbarRow("Bounce mix", (int)o.BounceCombine, CombineNames);
            if (bc != o.BounceCombine) o.BounceCombine = bc;

            GUILayout.BeginHorizontal();
            bool gravity = GUILayout.Toggle(o.UseGravity, "Gravity", button);
            if (gravity != o.UseGravity) o.UseGravity = gravity;
            bool kinematic = GUILayout.Toggle(o.IsKinematic, "Kinematic", button);
            if (kinematic != o.IsKinematic) { if (grab != null && grab.Held == o) grab.Release(); o.IsKinematic = kinematic; }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Stop", button)) o.StopMotion();
            if (GUILayout.Button("Reset object", button)) o.RestoreInitialState();
            GUI.enabled = o.IsSpawned;
            if (GUILayout.Button("Delete", button)) o.Despawn();
            GUI.enabled = true;
            if (GUILayout.Button("Deselect", button)) selection.Clear();
            GUILayout.EndHorizontal();
        }

        void DrawTelemetrySection()
        {
            var o = selection != null ? selection.Selected : null;
            if (o == null) return;
            Section("Telemetry");
            var t = o.Telemetry;
            Row("Position", V(t.Position, "m"));
            Row("Velocity", V(t.Velocity, "m/s"));
            Row("Speed", $"{t.Speed:0.000} m/s  (max {t.MaxSpeed:0.00})");
            Row("Acceleration", $"{t.Acceleration.magnitude:0.00} m/s²");
            Row("Angular velocity", $"{t.AngularVelocity.magnitude:0.00} rad/s");
            Row("Momentum", $"{t.Momentum.magnitude:0.000} kg·m/s");
            Row("Kinetic energy", $"{t.KineticEnergy:0.000} J  (+rot {t.RotationalEnergy:0.000})");
            Row("Potential energy", $"{t.PotentialEnergy:0.000} J");
            Row("Total energy", $"{t.TotalEnergy:0.000} J");
            Row("Height", $"{t.Height:0.000} m  (max {t.MaxHeight:0.00})");
            Row("Distance", $"{t.DistanceTravelled:0.00} m");
            Row("Contacts", $"{t.ContactCount}  · impacts {t.ImpactCount}");
            Row("Impact impulse", $"{t.LastImpactImpulse:0.000} N·s  (peak {t.PeakImpactImpulse:0.00})");
            Row("State", o.IsHeld ? "Held" : o.IsKinematic ? "Kinematic" : t.IsSleeping ? "Sleeping" : "Active");

            graph = (Graph)GUILayout.Toolbar((int)graph, GraphNames, button);
            var series = graph == Graph.Speed ? t.SpeedHistory : graph == Graph.Height ? t.HeightHistory : t.EnergyHistory;
            string unit = graph == Graph.Speed ? "m/s" : graph == Graph.Height ? "m" : "J";
            DrawGraph(GUILayoutUtility.GetRect(PanelWidth - 30f, 74f, GUILayout.ExpandWidth(true)), series, unit);
        }

        void DrawWorldSection()
        {
            Section("World");
            if (telemetry == null) return;
            Row("Bodies", $"{telemetry.ObjectCount}  ({telemetry.AwakeCount} active)");
            Row("Σ kinetic", $"{telemetry.TotalKineticEnergy + telemetry.TotalRotationalEnergy:0.00} J");
            Row("Σ potential", $"{telemetry.TotalPotentialEnergy:0.00} J");
            Row("|Σ momentum|", $"{telemetry.TotalMomentum.magnitude:0.00} kg·m/s");
            Row("Frame rate", $"{telemetry.FramesPerSecond:0} fps");
        }

        void DrawRecordingSection()
        {
            Section("Recording");
            if (recorder == null) return;
            recorder.scope = (TelemetryRecorder.Scope)GUILayout.Toolbar((int)recorder.scope, ScopeNames, button);
            if (recorder.IsRecording)
            {
                if (GUILayout.Button("■ Stop recording", selectedButton)) { recorder.StopRecording(); ShowToast("Telemetry saved"); }
                Row("Rows", recorder.RowCount.ToString());
            }
            else if (GUILayout.Button("● Record CSV", button))
            {
                recorder.StartRecording();
            }
            if (!string.IsNullOrEmpty(recorder.CurrentFilePath)) GUILayout.Label(recorder.CurrentFilePath, small);
        }

        void DrawStatusPill(float sw)
        {
            if (simulation == null) return;
            string text = simulation.IsPaused
                ? $"■ PAUSED   t = {simulation.SimulationTime:0.00} s"
                : $"● {simulation.Speed:0.##}×   t = {simulation.SimulationTime:0.00} s";
            var r = new Rect(sw * 0.5f - 110f, Margin, 220f, 26f);
            var c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(r, white);
            GUI.color = simulation.IsPaused ? Paused : Running;
            GUI.Label(r, text, pill);
            GUI.color = c;
        }

        void DrawCrosshair(float sw, float sh)
        {
            if (navigation != null && !navigation.IsLooking && (grab == null || grab.Held == null)) return;
            var c = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(new Rect(sw * 0.5f - 2f, sh * 0.5f - 2f, 4f, 4f), white);
            GUI.color = c;
        }

        void DrawHelpBar(Rect r)
        {
            var c = GUI.color;
            GUI.color = new Color(0.05f, 0.06f, 0.08f, 0.85f);
            GUI.DrawTexture(r, white);
            GUI.color = c;
            GUI.Label(new Rect(r.x + Margin, r.y + 5f, r.width - Margin * 2f, r.height),
                "RMB look · WASD move · Space jump · Shift sprint · Tab walk/fly · LMB select/grab · Wheel distance · F throw · " +
                "P pause · . step · R reset · [ ] speed · 1-4 spawn · Del delete · H hide UI", small);
        }

        void DrawToast(float sw, float sh)
        {
            if (string.IsNullOrEmpty(toast) || Time.unscaledTime > toastUntil) return;
            var r = new Rect(sw * 0.5f - 150f, sh - 80f, 300f, 28f);
            var c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(r, white);
            GUI.color = c;
            GUI.Label(r, toast, pill);
        }

        void DrawGraph(Rect r, TelemetrySeries<float> series, string unit)
        {
            if (Event.current.type != EventType.Repaint) return;
            var c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(r, white);

            int n = series.Count;
            if (n < 2)
            {
                GUI.color = c;
                GUI.Label(r, "waiting for samples…", graphLabel);
                return;
            }
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < n; i++) { float v = series[i]; if (v < min) min = v; if (v > max) max = v; }
            if (max - min < 1e-3f) { max += 0.5f; min -= 0.5f; }

            int columns = Mathf.Min(n, Mathf.FloorToInt(r.width / 2f));
            float colWidth = r.width / columns;
            for (int col = 0; col < columns; col++)
            {
                float v = series[Mathf.Min(n - 1, col * n / columns)];
                float y = r.yMax - (v - min) / (max - min) * (r.height - 4f) - 2f;
                GUI.color = new Color(Accent.r, Accent.g, Accent.b, 0.18f);
                GUI.DrawTexture(new Rect(r.x + col * colWidth, y, colWidth + 0.5f, r.yMax - y), white);
                GUI.color = Accent;
                GUI.DrawTexture(new Rect(r.x + col * colWidth, y - 1f, colWidth + 0.5f, 2f), white);
            }
            GUI.color = c;
            GUI.Label(new Rect(r.x + 4f, r.y + 2f, r.width, 16f), $"{max:0.##} {unit}", graphLabel);
            GUI.Label(new Rect(r.x + 4f, r.yMax - 16f, r.width, 16f), $"{min:0.##} {unit}", graphLabel);
            GUI.Label(new Rect(r.xMax - 70f, r.y + 2f, 66f, 16f), $"now {series.Latest:0.##}", graphLabel);
        }

        #endregion

        #region Widgets

        Transform SpawnView => navigation != null && navigation.viewCamera != null
            ? navigation.viewCamera.transform
            : Camera.main != null ? Camera.main.transform : null;

        void Section(string text)
        {
            GUILayout.Space(10f);
            GUILayout.Label(text.ToUpperInvariant(), header);
            var r = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true));
            var c = GUI.color;
            GUI.color = new Color(Accent.r, Accent.g, Accent.b, 0.35f);
            GUI.DrawTexture(r, white);
            GUI.color = c;
            GUILayout.Space(4f);
        }

        void Row(string name, string val)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, label, GUILayout.Width(LabelWidth));
            GUILayout.Label(val, value);
            GUILayout.EndHorizontal();
        }

        bool Slider(string name, ref float v, float min, float max, string display)
        {
            Row(name, display);
            float nv = GUILayout.HorizontalSlider(v, min, max, slider, thumb);
            if (Mathf.Approximately(nv, v)) return false;
            v = nv;
            return true;
        }

        bool LogSlider(string name, ref float v, float min, float max, string display)
        {
            Row(name, display);
            float lv = Mathf.Log10(Mathf.Clamp(v, min, max));
            float nl = GUILayout.HorizontalSlider(lv, Mathf.Log10(min), Mathf.Log10(max), slider, thumb);
            if (Mathf.Approximately(nl, lv)) return false;
            v = Mathf.Pow(10f, nl);
            return true;
        }

        int ToolbarRow(string name, int index, string[] options)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, label, GUILayout.Width(LabelWidth - 20f));
            int result = GUILayout.Toolbar(index, options, button);
            GUILayout.EndHorizontal();
            return result;
        }

        static string V(Vector3 v, string unit) => $"{v.x:0.00}, {v.y:0.00}, {v.z:0.00} {unit}";

        #endregion

        #region Styles

        void EnsureStyles()
        {
            if (stylesReady && white != null) return;
            white = Tex(Color.white);

            panel = new GUIStyle
            {
                normal = { background = Tex(new Color(0.06f, 0.07f, 0.09f, 0.9f)) },
                padding = new RectOffset(12, 12, 10, 12),
            };
            title = Text(15, FontStyle.Bold, Accent);
            subtitle = Text(11, FontStyle.Normal, DimText);
            header = Text(12, FontStyle.Bold, TextColor);
            label = Text(11, FontStyle.Normal, DimText);
            value = Text(11, FontStyle.Normal, TextColor);
            small = Text(10, FontStyle.Normal, DimText);
            small.wordWrap = true;
            graphLabel = Text(10, FontStyle.Normal, new Color(1f, 1f, 1f, 0.75f));
            pill = Text(12, FontStyle.Bold, Color.white);
            pill.alignment = TextAnchor.MiddleCenter;

            button = new GUIStyle
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(6, 6, 4, 4),
                margin = new RectOffset(2, 2, 2, 2),
                normal = { background = Tex(new Color(0.15f, 0.17f, 0.21f)), textColor = TextColor },
                hover = { background = Tex(new Color(0.21f, 0.24f, 0.29f)), textColor = Color.white },
                active = { background = Tex(new Color(0.12f, 0.42f, 0.52f)), textColor = Color.white },
                onNormal = { background = Tex(new Color(0.13f, 0.50f, 0.62f)), textColor = Color.white },
                onHover = { background = Tex(new Color(0.16f, 0.58f, 0.70f)), textColor = Color.white },
                onActive = { background = Tex(new Color(0.12f, 0.42f, 0.52f)), textColor = Color.white },
            };
            selectedButton = new GUIStyle(button) { normal = button.onNormal, hover = button.onHover };

            slider = new GUIStyle
            {
                normal = { background = Tex(new Color(0.20f, 0.23f, 0.27f)) },
                fixedHeight = 4f,
                margin = new RectOffset(4, 4, 6, 8),
                border = new RectOffset(0, 0, 0, 0),
            };
            thumb = new GUIStyle
            {
                normal = { background = Tex(Accent) },
                hover = { background = Tex(Color.white) },
                active = { background = Tex(Color.white) },
                fixedWidth = 10f,
                fixedHeight = 12f,
                margin = new RectOffset(0, 0, -4, 0),
            };
            stylesReady = true;
        }

        static GUIStyle Text(int size, FontStyle style, Color color) => new GUIStyle
        {
            fontSize = size,
            fontStyle = style,
            normal = { textColor = color },
            padding = new RectOffset(0, 0, 1, 1),
            margin = new RectOffset(0, 0, 1, 1),
            richText = false,
        };

        static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        #endregion
    }
}
