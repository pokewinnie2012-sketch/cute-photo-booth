using Digitia.Lab.Integration;
using UnityEngine;

namespace Digitia.Lab.Interaction
{
    /// <summary>Mouse implementation of <see cref="IPointerSource"/>: LMB grab, wheel distance, F / MMB throw.</summary>
    public sealed class MousePointerSource : MonoBehaviour, IPointerSource
    {
        public Camera viewCamera;
        [Tooltip("Metres per scroll notch.")] public float scrollStep = 0.5f;

        Camera Cam => viewCamera != null ? viewCamera : Camera.main;

        public bool IsAvailable => Cam != null && Cam.isActiveAndEnabled;
        public Ray PointerRay => Cam != null ? Cam.ScreenPointToRay(LabInput.MousePosition) : new Ray(Vector3.zero, Vector3.forward);
        public bool PrimaryPressedThisFrame => !LabUIState.PointerOverUI && LabInput.GetMouseButtonDown(0);
        public bool PrimaryHeld => LabInput.GetMouseButton(0);
        public bool PrimaryReleasedThisFrame => LabInput.GetMouseButtonUp(0);
        public float HoldDistanceDelta => LabUIState.PointerOverUI ? 0f : LabInput.ScrollDelta * scrollStep;
        public bool ThrowRequested => LabInput.GetKeyDown(LabKey.F) || LabInput.GetMouseButtonDown(2);
    }
}
