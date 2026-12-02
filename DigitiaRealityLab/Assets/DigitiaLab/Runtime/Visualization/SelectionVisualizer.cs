using Digitia.Lab.Core;
using Digitia.Lab.Interaction;
using UnityEngine;
using UnityEngine.Rendering;

namespace Digitia.Lab.Visualization
{
    /// <summary>World-space overlays for the selected object: bounds, velocity vector, trajectory, grab spring.</summary>
    [DisallowMultipleComponent]
    public sealed class SelectionVisualizer : MonoBehaviour
    {
        public SelectionManager selection;
        public GrabController grab;
        [Tooltip("Unlit/vertex-colour material for lines. Created at runtime when empty.")]
        public Material lineMaterial;

        public bool showBounds = true;
        public bool showVelocity = true;
        public bool showTrail = true;
        [Tooltip("Velocity arrow length = speed × this many seconds.")]
        public float velocityScale = 0.3f;

        static readonly Color BoundsColor = new Color(0.30f, 0.85f, 1.00f, 1f);
        static readonly Color VelocityColor = new Color(1.00f, 0.80f, 0.20f, 1f);
        static readonly Color TrailColor = new Color(0.85f, 0.45f, 1.00f, 0.9f);
        static readonly Color GrabColor = new Color(0.40f, 1.00f, 0.55f, 1f);

        LineRenderer boundsLine, velocityLine, trailLine, grabLine;
        readonly Vector3[] corners = new Vector3[8];
        readonly Vector3[] boxPath = new Vector3[16];
        Vector3[] trailBuffer = new Vector3[0];

        // Path that visits all 12 box edges as one polyline.
        static readonly int[] BoxOrder = { 0, 1, 2, 3, 0, 4, 5, 1, 5, 6, 2, 6, 7, 3, 7, 4 };

        void Awake()
        {
            if (selection == null) selection = GetComponent<SelectionManager>();
            if (grab == null) grab = GetComponent<GrabController>();
            boundsLine = CreateLine("Selection Bounds", BoundsColor, 0.02f);
            velocityLine = CreateLine("Velocity Vector", VelocityColor, 0.035f);
            trailLine = CreateLine("Trajectory", TrailColor, 0.02f);
            grabLine = CreateLine("Grab Spring", GrabColor, 0.015f);
            velocityLine.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.8f, 1f), new Keyframe(0.81f, 2.6f), new Keyframe(1f, 0f));
            var trailFade = new Gradient();
            trailFade.SetKeys(
                new[] { new GradientColorKey(TrailColor, 0f), new GradientColorKey(TrailColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(TrailColor.a, 1f) });
            trailLine.colorGradient = trailFade;
        }

        LineRenderer CreateLine(string lineName, Color color, float width)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sharedMaterial = LabMaterials.CreateLine(lineMaterial, lineName, Color.white);
            lr.startColor = lr.endColor = color;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.positionCount = 0;
            lr.enabled = false;
            return lr;
        }

        void LateUpdate()
        {
            var target = selection != null ? selection.Selected : null;
            UpdateBounds(target);
            UpdateVelocity(target);
            UpdateTrail(target);
            UpdateGrab();
        }

        void UpdateBounds(LabObject target)
        {
            boundsLine.enabled = showBounds && target != null;
            if (!boundsLine.enabled) return;
            var mf = target.GetComponent<MeshFilter>();
            var b = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            var t = target.transform;
            Vector3 e = b.extents * 1.04f, c = b.center;
            corners[0] = t.TransformPoint(c + new Vector3(-e.x, -e.y, -e.z));
            corners[1] = t.TransformPoint(c + new Vector3(e.x, -e.y, -e.z));
            corners[2] = t.TransformPoint(c + new Vector3(e.x, -e.y, e.z));
            corners[3] = t.TransformPoint(c + new Vector3(-e.x, -e.y, e.z));
            corners[4] = t.TransformPoint(c + new Vector3(-e.x, e.y, -e.z));
            corners[5] = t.TransformPoint(c + new Vector3(e.x, e.y, -e.z));
            corners[6] = t.TransformPoint(c + new Vector3(e.x, e.y, e.z));
            corners[7] = t.TransformPoint(c + new Vector3(-e.x, e.y, e.z));
            for (int i = 0; i < BoxOrder.Length; i++) boxPath[i] = corners[BoxOrder[i]];
            boundsLine.positionCount = boxPath.Length;
            boundsLine.SetPositions(boxPath);
        }

        void UpdateVelocity(LabObject target)
        {
            bool show = showVelocity && target != null && !target.Body.isKinematic;
            var v = show ? target.Body.linearVelocity : Vector3.zero;
            velocityLine.enabled = show && v.sqrMagnitude > 0.0025f;
            if (!velocityLine.enabled) return;
            var start = target.transform.position;
            var end = start + Vector3.ClampMagnitude(v * velocityScale, 8f);
            velocityLine.positionCount = 4;
            velocityLine.SetPosition(0, start);
            velocityLine.SetPosition(1, Vector3.Lerp(start, end, 0.8f));
            velocityLine.SetPosition(2, Vector3.Lerp(start, end, 0.81f));
            velocityLine.SetPosition(3, end);
        }

        void UpdateTrail(LabObject target)
        {
            var history = target != null ? target.Telemetry.PositionHistory : null;
            trailLine.enabled = showTrail && history != null && history.Count > 1;
            if (!trailLine.enabled) return;
            if (trailBuffer.Length != history.Count) trailBuffer = new Vector3[history.Count];
            for (int i = 0; i < history.Count; i++) trailBuffer[i] = history[i];
            trailLine.positionCount = trailBuffer.Length;
            trailLine.SetPositions(trailBuffer);
        }

        void UpdateGrab()
        {
            grabLine.enabled = grab != null && grab.Held != null;
            if (!grabLine.enabled) return;
            grabLine.positionCount = 2;
            grabLine.SetPosition(0, grab.GrabPointWorld);
            grabLine.SetPosition(1, grab.TargetPoint);
        }
    }
}
