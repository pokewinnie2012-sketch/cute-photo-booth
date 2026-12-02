using Digitia.Lab.Core;
using Digitia.Lab.Interaction;
using Digitia.Lab.Telemetry;
using Digitia.Lab.UI;
using Digitia.Lab.Visualization;
using UnityEngine;

namespace Digitia.Lab.Scene
{
    public sealed class LabSceneOptions
    {
        public bool environment = true;
        public bool experimentObjects = true;
        public bool observer = true;
        public bool systems = true;
        public bool userInterface = true;
        /// <summary>URP Lit material used as template for all lit surfaces (optional).</summary>
        public Material litTemplate;
        /// <summary>Vertex-colour unlit material for overlay lines (optional).</summary>
        public Material lineMaterial;
        public Texture2D gridTexture;
    }

    public sealed class LabSceneHandles
    {
        public GameObject environmentRoot, experimentRoot, observerRoot, systemsRoot, sun;
        public Camera viewCamera;
        public LabCameraController navigation;
        public SimulationController simulation;
        public SelectionManager selection;
        public ObjectSpawner spawner;
        public PhysicsTelemetry telemetry;
        public TelemetryRecorder recorder;
        public WorldBounds bounds;
        public MousePointerSource pointer;
        public GrabController grab;
        public SelectionVisualizer visualizer;
        public LabShortcuts shortcuts;
        public LabHUD hud;
    }

    /// <summary>
    /// Builds Experiment 001 — the physics laboratory — from code. Used by the editor menu
    /// (to author and save the scene) and by play-mode tests (to build it on the fly).
    /// </summary>
    public static class LabSceneFactory
    {
        public const float FloorSize = 40f;
        public const float WallHeight = 4f;
        public static readonly Vector3 ObserverStart = new Vector3(0f, 0f, -14f);

        public static LabSceneHandles Build(LabSceneOptions options = null)
        {
            options = options ?? new LabSceneOptions();
            var h = new LabSceneHandles();
            if (options.environment) BuildEnvironment(options, h);
            if (options.experimentObjects) BuildExperiment(options, h);
            if (options.observer) BuildObserver(h);
            if (options.systems) BuildSystems(options, h);
            return h;
        }

        #region Environment

        static void BuildEnvironment(LabSceneOptions o, LabSceneHandles h)
        {
            var root = new GameObject("Environment").transform;
            h.environmentRoot = root.gameObject;

            var floorMat = LabMaterials.CreateLit(o.litTemplate, "Lab Floor", Color.white, 0.2f);
            var grid = o.gridTexture != null ? o.gridTexture : LabMaterials.CreateGridTexture();
            floorMat.mainTexture = grid;
            floorMat.mainTextureScale = new Vector2(FloorSize / 5f, FloorSize / 5f);
            var wallMat = LabMaterials.CreateLit(o.litTemplate, "Lab Wall", new Color(0.80f, 0.82f, 0.85f), 0.15f);
            var obstacleMat = LabMaterials.CreateLit(o.litTemplate, "Lab Obstacle", new Color(0.30f, 0.36f, 0.45f), 0.3f);
            var accentMat = LabMaterials.CreateLit(o.litTemplate, "Lab Accent", new Color(0.95f, 0.56f, 0.15f), 0.35f);
            var frameMat = LabMaterials.CreateLit(o.litTemplate, "Lab Frame", new Color(0.16f, 0.18f, 0.21f), 0.6f, 0.8f);

            float half = FloorSize * 0.5f, t = 0.4f;
            Box("Floor", root, new Vector3(0f, -0.1f, 0f), new Vector3(FloorSize, 0.2f, FloorSize), Quaternion.identity, floorMat);
            Box("Wall North", root, new Vector3(0f, WallHeight * 0.5f, half + t * 0.5f), new Vector3(FloorSize + 2f * t, WallHeight, t), Quaternion.identity, wallMat);
            Box("Wall South", root, new Vector3(0f, WallHeight * 0.5f, -half - t * 0.5f), new Vector3(FloorSize + 2f * t, WallHeight, t), Quaternion.identity, wallMat);
            Box("Wall East", root, new Vector3(half + t * 0.5f, WallHeight * 0.5f, 0f), new Vector3(t, WallHeight, FloorSize), Quaternion.identity, wallMat);
            Box("Wall West", root, new Vector3(-half - t * 0.5f, WallHeight * 0.5f, 0f), new Vector3(t, WallHeight, FloorSize), Quaternion.identity, wallMat);

            var obstacles = new GameObject("Obstacles").transform;
            obstacles.SetParent(root, false);

            // Inclined plane (18°) up to a launch platform.
            Box("Ramp 18deg", obstacles, new Vector3(-9f, 1.15f, 0f), new Vector3(4f, 0.3f, 8f), Quaternion.Euler(-18f, 0f, 0f), accentMat);
            Box("Ramp Platform", obstacles, new Vector3(-9f, 1.25f, 5.3f), new Vector3(4f, 2.5f, 3f), Quaternion.identity, obstacleMat);

            // Walkable stairs up to an observation deck.
            for (int i = 0; i < 6; i++)
            {
                float hgt = (i + 1) * 0.25f;
                Box($"Stair {i + 1}", obstacles, new Vector3(9f, hgt * 0.5f, -3f + i * 0.5f + 0.25f), new Vector3(3f, hgt, 0.5f), Quaternion.identity, obstacleMat);
            }
            Box("Observation Deck", obstacles, new Vector3(9f, 0.75f, 2f), new Vector3(3f, 1.5f, 4f), Quaternion.identity, obstacleMat);

            // Pillars and a low barrier.
            foreach (var p in new[] { new Vector3(-3f, 1.5f, 10f), new Vector3(0f, 1.5f, 12f), new Vector3(3f, 1.5f, 10f), new Vector3(-14f, 1.5f, -12f), new Vector3(15f, 1.5f, 12f) })
                Cylinder("Pillar", obstacles, p, 0.7f, 3f, frameMat);
            Box("Low Barrier", obstacles, new Vector3(0f, 0.3f, 15f), new Vector3(8f, 0.6f, 0.3f), Quaternion.identity, accentMat);

            // Static parts of the seesaw and pendulum rigs.
            Box("Seesaw Pivot", obstacles, new Vector3(4f, 0.3f, -6f), new Vector3(0.4f, 0.6f, 0.6f), Quaternion.identity, frameMat);
            Box("Pendulum Post L", obstacles, new Vector3(10.5f, 1.8f, -12f), new Vector3(0.2f, 3.6f, 0.2f), Quaternion.identity, frameMat);
            Box("Pendulum Post R", obstacles, new Vector3(13.5f, 1.8f, -12f), new Vector3(0.2f, 3.6f, 0.2f), Quaternion.identity, frameMat);
            Box("Pendulum Beam", obstacles, new Vector3(12f, 3.6f, -12f), new Vector3(3.4f, 0.2f, 0.2f), Quaternion.identity, frameMat);

            var sun = new GameObject("Sun");
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.9f);
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;
            h.sun = sun;
        }

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Quaternion rotation, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(center, rotation);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        static GameObject Cylinder(string name, Transform parent, Vector3 center, float diameter, float height, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        #endregion

        #region Experiment objects

        static void BuildExperiment(LabSceneOptions o, LabSceneHandles h)
        {
            var root = new GameObject("Experiment 001").transform;
            h.experimentRoot = root.gameObject;
            var tpl = o.litTemplate;

            // Pyramid of wooden blocks.
            var pyramid = Group("Block Pyramid", root);
            for (int row = 0; row < 4; row++)
            {
                int count = 4 - row;
                for (int j = 0; j < count; j++)
                {
                    var p = new Vector3(2f + (j - (count - 1) * 0.5f) * 0.52f, 0.25f + row * 0.5f + 0.002f, 4f);
                    LabObjectFactory.Create(LabShape.Cube, MaterialPreset.Wood, Vector3.one * 0.5f, p, Quaternion.identity, pyramid, tpl, false, $"Block {row}-{j}");
                }
            }

            // Domino line — push the first one.
            var dominoes = Group("Dominoes", root);
            for (int i = 0; i < 14; i++)
                LabObjectFactory.Create(LabShape.Cube, MaterialPreset.Wood, new Vector3(0.08f, 0.8f, 0.4f), new Vector3(-6f + i * 0.45f, 0.401f, -9f),
                    Quaternion.identity, dominoes, tpl, false, $"Domino {i + 1:00}");

            // Objects waiting at the top of the ramp.
            var rampSet = Group("Ramp Set", root);
            LabObjectFactory.Create(LabShape.Sphere, MaterialPreset.Rubber, Vector3.one * 0.5f, new Vector3(-10.2f, 2.76f, 5.2f), Quaternion.identity, rampSet, tpl, false, "Rubber Ball");
            LabObjectFactory.Create(LabShape.Sphere, MaterialPreset.Steel, Vector3.one * 0.3f, new Vector3(-9f, 2.66f, 5.2f), Quaternion.identity, rampSet, tpl, false, "Steel Ball");
            LabObjectFactory.Create(LabShape.Cube, MaterialPreset.Ice, Vector3.one * 0.4f, new Vector3(-7.8f, 2.71f, 5.2f), Quaternion.identity, rampSet, tpl, false, "Ice Block");
            LabObjectFactory.Create(LabShape.Cube, MaterialPreset.Foam, Vector3.one * 0.5f, new Vector3(-9f, 2.76f, 6.3f), Quaternion.identity, rampSet, tpl, false, "Foam Block");

            // Seesaw: plank on a world-anchored hinge.
            var plank = LabObjectFactory.Create(LabShape.Cube, MaterialPreset.Wood, new Vector3(4f, 0.1f, 0.8f), new Vector3(4f, 0.66f, -6f), Quaternion.identity, root, tpl, false, "Seesaw Plank");
            var hinge = plank.gameObject.AddComponent<HingeJoint>();
            hinge.anchor = Vector3.zero;
            hinge.axis = Vector3.forward;
            hinge.useLimits = true;
            hinge.limits = new JointLimits { min = -18f, max = 18f };

            // Pendulum: steel bob on a hinge below the beam, released from 50°.
            var pivot = new Vector3(12f, 3.45f, -12f);
            const float length = 2.4f, angle = 50f * Mathf.Deg2Rad;
            var bobPos = pivot + new Vector3(0f, -length * Mathf.Cos(angle), length * Mathf.Sin(angle));
            var bob = LabObjectFactory.Create(LabShape.Sphere, MaterialPreset.Steel, Vector3.one * 0.4f, bobPos, Quaternion.identity, root, tpl, false, "Pendulum Bob");
            var anchor = bob.transform.InverseTransformPoint(pivot);
            var joint = bob.gameObject.AddComponent<HingeJoint>();
            joint.anchor = anchor;
            joint.axis = Vector3.right;
            var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rod.name = "Rod";
            Object.DestroyImmediate(rod.GetComponent<Collider>());
            rod.transform.SetParent(bob.transform, false);
            rod.transform.localPosition = anchor * 0.5f;
            rod.transform.localRotation = Quaternion.FromToRotation(Vector3.up, anchor);
            rod.transform.localScale = new Vector3(0.06f, anchor.magnitude * 0.5f, 0.06f);
            rod.GetComponent<Renderer>().sharedMaterial = LabMaterials.CreateLit(tpl, "Pendulum Rod", new Color(0.2f, 0.2f, 0.22f), 0.6f, 1f);
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        #endregion

        #region Observer and systems

        static void BuildObserver(LabSceneHandles h)
        {
            var observer = new GameObject("Observer");
            observer.transform.position = ObserverStart;
            var cc = observer.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.05f;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(observer.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            camGo.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 500f;
            camGo.AddComponent<AudioListener>();

            var nav = observer.AddComponent<LabCameraController>();
            nav.viewCamera = cam;

            h.observerRoot = observer;
            h.viewCamera = cam;
            h.navigation = nav;
        }

        static void BuildSystems(LabSceneOptions o, LabSceneHandles h)
        {
            var go = new GameObject("Lab Systems");
            h.systemsRoot = go;

            h.simulation = go.AddComponent<SimulationController>();
            h.selection = go.AddComponent<SelectionManager>();
            h.spawner = go.AddComponent<ObjectSpawner>();
            h.spawner.objectMaterialTemplate = o.litTemplate;
            h.telemetry = go.AddComponent<PhysicsTelemetry>();
            h.telemetry.simulation = h.simulation;
            h.recorder = go.AddComponent<TelemetryRecorder>();
            h.recorder.telemetry = h.telemetry;
            h.recorder.simulation = h.simulation;
            h.recorder.selection = h.selection;
            h.bounds = go.AddComponent<WorldBounds>();
            h.bounds.simulation = h.simulation;

            h.pointer = go.AddComponent<MousePointerSource>();
            h.pointer.viewCamera = h.viewCamera;
            h.grab = go.AddComponent<GrabController>();
            h.grab.simulation = h.simulation;
            h.grab.selection = h.selection;
            h.grab.pointerSource = h.pointer;

            h.visualizer = go.AddComponent<SelectionVisualizer>();
            h.visualizer.selection = h.selection;
            h.visualizer.grab = h.grab;
            h.visualizer.lineMaterial = o.lineMaterial;

            h.shortcuts = go.AddComponent<LabShortcuts>();
            h.shortcuts.simulation = h.simulation;
            h.shortcuts.spawner = h.spawner;
            h.shortcuts.selection = h.selection;
            h.shortcuts.view = h.viewCamera != null ? h.viewCamera.transform : null;

            if (h.navigation != null) h.navigation.simulation = h.simulation;

            if (o.userInterface)
            {
                h.hud = go.AddComponent<LabHUD>();
                h.hud.simulation = h.simulation;
                h.hud.spawner = h.spawner;
                h.hud.selection = h.selection;
                h.hud.grab = h.grab;
                h.hud.telemetry = h.telemetry;
                h.hud.recorder = h.recorder;
                h.hud.visualizer = h.visualizer;
                h.hud.navigation = h.navigation;
            }
        }

        #endregion
    }
}
