using Digitia.Lab.Core;
using Digitia.Lab.Integration;
using UnityEngine;

namespace Digitia.Lab.Interaction
{
    /// <summary>
    /// Observer navigation. Walk mode uses a CharacterController (collides with walls,
    /// climbs stairs, pushes dynamic objects); fly mode moves freely in 3D but still
    /// collides. Runs on unscaled time so you can move around a paused or slowed world.
    /// If a <see cref="ITrackedPoseSource"/> is assigned and tracking, it drives the camera.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class LabCameraController : MonoBehaviour
    {
        public enum Mode { Walk, Fly }

        public Camera viewCamera;
        public SimulationController simulation;
        public Mode mode = Mode.Walk;

        [Header("Movement")]
        public float walkSpeed = 4f;
        public float flySpeed = 6f;
        public float sprintMultiplier = 2.2f;
        public float jumpHeight = 1.1f;
        public float gravity = 20f;
        [Tooltip("Force (N) applied to dynamic bodies the observer walks into.")]
        public float pushForce = 250f;

        [Header("Look")]
        [Tooltip("Degrees per pixel of mouse movement while the right button is held.")]
        public float lookSensitivity = 0.15f;

        [Header("Integration")]
        [Tooltip("Optional component implementing ITrackedPoseSource (real camera tracking).")]
        public MonoBehaviour trackedPoseSource;

        CharacterController controller;
        float yaw, pitch, verticalVelocity;

        public bool IsLooking { get; private set; }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
            yaw = transform.eulerAngles.y;
            if (viewCamera != null)
            {
                pitch = viewCamera.transform.localEulerAngles.x;
                if (pitch > 180f) pitch -= 360f;
            }
        }

        void Update()
        {
            if (trackedPoseSource is ITrackedPoseSource tracked && tracked.HasPose && viewCamera != null)
            {
                var pose = tracked.CurrentPose;
                viewCamera.transform.SetPositionAndRotation(pose.position, pose.rotation);
                return;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (LabInput.GetKeyDown(LabKey.Tab)) ToggleMode();
            Look();
            Move(dt);
        }

        public void ToggleMode()
        {
            mode = mode == Mode.Walk ? Mode.Fly : Mode.Walk;
            verticalVelocity = 0f;
        }

        void Look()
        {
            bool held = LabInput.GetMouseButton(1);
            if (!IsLooking && held && LabInput.GetMouseButtonDown(1) && !LabUIState.PointerOverUI) SetLooking(true);
            if (IsLooking && (!held || LabInput.GetKeyDown(LabKey.Escape))) SetLooking(false);

            if (IsLooking)
            {
                Vector2 d = LabInput.MouseDelta;
                yaw += d.x * lookSensitivity;
                pitch = Mathf.Clamp(pitch - d.y * lookSensitivity, -88f, 88f);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (viewCamera != null) viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void SetLooking(bool on)
        {
            IsLooking = on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        void Move(float dt)
        {
            float x = Axis(LabKey.D, LabKey.A);
            float z = Axis(LabKey.W, LabKey.S);
            float speedScale = LabInput.GetKey(LabKey.LeftShift) ? sprintMultiplier : 1f;
            Vector3 motion;

            if (mode == Mode.Walk)
            {
                motion = transform.right * x + transform.forward * z;
                if (motion.sqrMagnitude > 1f) motion.Normalize();
                motion *= walkSpeed * speedScale;

                if (controller.isGrounded)
                {
                    if (verticalVelocity < 0f) verticalVelocity = -2f;
                    if (LabInput.GetKeyDown(LabKey.Space)) verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
                }
                verticalVelocity -= gravity * dt;
                motion.y = verticalVelocity;
            }
            else
            {
                var view = viewCamera != null ? viewCamera.transform : transform;
                float y = (LabInput.GetKey(LabKey.E) || LabInput.GetKey(LabKey.Space) ? 1f : 0f)
                        - (LabInput.GetKey(LabKey.Q) || LabInput.GetKey(LabKey.LeftCtrl) ? 1f : 0f);
                motion = view.right * x + view.forward * z + Vector3.up * y;
                if (motion.sqrMagnitude > 1f) motion.Normalize();
                motion *= flySpeed * speedScale;
            }

            controller.Move(motion * dt);
        }

        static float Axis(LabKey positive, LabKey negative)
            => (LabInput.GetKey(positive) ? 1f : 0f) - (LabInput.GetKey(negative) ? 1f : 0f);

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.rigidbody;
            if (rb == null || rb.isKinematic) return;
            if (simulation != null && simulation.IsPaused) return;
            if (hit.moveDirection.y < -0.3f) return; // standing on it, not pushing it
            var dir = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z).normalized;
            // Impulse = force × simulated time, so pushing respects the simulation speed.
            rb.AddForceAtPosition(dir * pushForce * Time.deltaTime, hit.point, ForceMode.Impulse);
        }

        void OnDisable()
        {
            if (IsLooking) SetLooking(false);
        }
    }
}
