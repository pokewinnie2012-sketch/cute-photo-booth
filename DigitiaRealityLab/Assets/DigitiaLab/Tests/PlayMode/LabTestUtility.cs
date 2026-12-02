using System.Collections.Generic;
using Digitia.Lab.Core;
using Digitia.Lab.Integration;
using Digitia.Lab.Scene;
using UnityEngine;

namespace Digitia.Lab.Tests
{
    /// <summary>
    /// Scriptable pointer for driving GrabController in tests (and an example of plugging in a
    /// new input device). One-frame signals set from a test coroutine stay armed until the
    /// next frame's Update has run, then clear.
    /// </summary>
    public sealed class FakePointer : MonoBehaviour, IPointerSource
    {
        public bool available = true;
        public Ray ray = new Ray(Vector3.up * 5f, Vector3.down);

        bool pressed, held, released, throwNow;
        float distanceDelta;
        int armedFrame = -1;

        public bool IsAvailable => available;
        public Ray PointerRay => ray;
        public bool PrimaryPressedThisFrame => pressed;
        public bool PrimaryHeld => held;
        public bool PrimaryReleasedThisFrame => released;
        public float HoldDistanceDelta => distanceDelta;
        public bool ThrowRequested => throwNow;

        public void Press() { pressed = true; held = true; Arm(); }
        public void Release() { released = true; held = false; Arm(); }
        public void Throw() { throwNow = true; Arm(); }
        public void ChangeDistance(float delta) { distanceDelta = delta; Arm(); }

        void Arm() => armedFrame = Time.frameCount;

        void LateUpdate()
        {
            if (Time.frameCount <= armedFrame) return; // not consumed by an Update yet
            pressed = false;
            released = false;
            throwNow = false;
            distanceDelta = 0f;
        }
    }

    /// <summary>Builds a minimal laboratory for a test and tears it down afterwards.</summary>
    public sealed class LabTestWorld
    {
        public LabSceneHandles Handles;
        readonly List<GameObject> extra = new List<GameObject>();

        public SimulationController Sim => Handles.simulation;

        public static LabTestWorld Create(bool environment = true, bool experiment = false, bool observer = true)
        {
            var w = new LabTestWorld
            {
                Handles = LabSceneFactory.Build(new LabSceneOptions
                {
                    environment = environment,
                    experimentObjects = experiment,
                    observer = observer,
                    systems = true,
                    userInterface = false,
                })
            };
            return w;
        }

        public LabObject Authored(LabShape shape, MaterialPreset preset, float size, Vector3 position)
        {
            var o = LabObjectFactory.Create(shape, preset, LabShapeUtility.ScaleForSize(shape, size), position, Quaternion.identity);
            extra.Add(o.gameObject);
            return o;
        }

        public void Destroy()
        {
            foreach (var go in extra) if (go != null) Object.Destroy(go);
            var h = Handles;
            foreach (var go in new[] { h.environmentRoot, h.experimentRoot, h.observerRoot, h.systemsRoot })
                if (go != null) Object.Destroy(go);
            if (h.spawner != null && h.spawner.spawnRoot != null) Object.Destroy(h.spawner.spawnRoot.gameObject);
            foreach (var o in new List<LabObject>(LabObject.All)) if (o != null) Object.Destroy(o.gameObject);
        }
    }
}
