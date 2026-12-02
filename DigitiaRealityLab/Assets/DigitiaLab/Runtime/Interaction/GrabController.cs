using System;
using Digitia.Lab.Core;
using Digitia.Lab.Integration;
using UnityEngine;

namespace Digitia.Lab.Interaction
{
    /// <summary>
    /// Select, grab and throw rigid bodies with any <see cref="IPointerSource"/>.
    ///
    /// Grabbing is physical: a critically damped spring pulls the grab point toward the
    /// pointer target with a force limit, so heavy objects lag and sag, collisions still
    /// happen, and releasing keeps the object's momentum (flick to throw). While the
    /// simulation is paused the held object is positioned directly so experiments can be
    /// arranged frame by frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GrabController : MonoBehaviour
    {
        public SimulationController simulation;
        public SelectionManager selection;
        [Tooltip("Component implementing IPointerSource (mouse by default).")]
        public MonoBehaviour pointerSource;

        [Header("Reach")]
        public float maxReach = 40f;
        public float minHoldDistance = 0.75f;
        public float maxHoldDistance = 30f;
        [Tooltip("Release if the object is pulled further than this from the target (e.g. stuck behind a wall).")]
        public float breakDistance = 6f;
        public LayerMask raycastMask = ~0;

        [Header("Spring")]
        [Tooltip("Spring stiffness in 1/s² (acceleration per metre of error).")]
        public float stiffness = 150f;
        public float dampingRatio = 1f;
        [Tooltip("Maximum grab force in newtons — limits what you can lift.")]
        public float maxForce = 2500f;
        public float heldAngularDamping = 4f;

        [Header("Throw")]
        [Tooltip("Launch speed for light objects (m/s).")]
        public float throwSpeed = 12f;
        [Tooltip("Maximum throw impulse (N·s); heavier objects launch slower.")]
        public float maxThrowImpulse = 150f;

        IPointerSource pointer;
        Vector3 localGrabOffset;

        public LabObject Held { get; private set; }
        public float HoldDistance { get; private set; }
        public Vector3 TargetPoint { get; private set; }
        public Vector3 GrabPointWorld { get; private set; }
        public Vector3 LastAppliedForce { get; private set; }

        public event Action<LabObject> Grabbed;
        public event Action<LabObject> Released;

        public IPointerSource Pointer
        {
            get
            {
                if (pointer == null && pointerSource is IPointerSource p) pointer = p;
                if (pointer == null) pointer = GetComponent<IPointerSource>();
                return pointer;
            }
        }

        public void SetPointerSource(IPointerSource source)
        {
            pointer = source;
            pointerSource = source as MonoBehaviour;
        }

        void OnEnable()
        {
            if (simulation == null) simulation = GetComponent<SimulationController>();
            if (selection == null) selection = GetComponent<SelectionManager>();
            if (simulation != null)
            {
                simulation.BeforeStep += ApplyGrabForce;
                simulation.SimulationReset += Release;
            }
        }

        void OnDisable()
        {
            if (simulation != null)
            {
                simulation.BeforeStep -= ApplyGrabForce;
                simulation.SimulationReset -= Release;
            }
            Release();
        }

        void Update()
        {
            var p = Pointer;
            if (p == null || !p.IsAvailable) return;

            if (Held != null && !Held.isActiveAndEnabled) Release(); // despawned while held

            if (Held == null)
            {
                if (p.PrimaryPressedThisFrame) PickFromRay(p.PointerRay);
                return;
            }

            var ray = p.PointerRay;
            HoldDistance = Mathf.Clamp(HoldDistance + p.HoldDistanceDelta, minHoldDistance, maxHoldDistance);
            TargetPoint = ray.GetPoint(HoldDistance);

            if (p.ThrowRequested)
            {
                Throw(ray.direction);
                return;
            }
            if (p.PrimaryReleasedThisFrame || !p.PrimaryHeld)
            {
                Release();
                return;
            }
            if (simulation != null && simulation.IsPaused) DragWhilePaused();
        }

        /// <summary>Raycast, select what was hit and start grabbing it if it is dynamic.</summary>
        public LabObject PickFromRay(Ray ray)
        {
            LabObject hitObject = null;
            if (Physics.Raycast(ray, out var hit, maxReach, raycastMask, QueryTriggerInteraction.Ignore))
            {
                hitObject = hit.rigidbody != null ? hit.rigidbody.GetComponent<LabObject>() : null;
                if (hitObject == null) hitObject = hit.collider.GetComponentInParent<LabObject>();
            }
            if (selection != null) selection.Select(hitObject);
            if (hitObject != null && !hitObject.IsKinematic) BeginGrab(hitObject, hit.point, hit.distance);
            return hitObject;
        }

        public void BeginGrab(LabObject target, Vector3 worldGrabPoint, float distance)
        {
            Release();
            if (target == null) return;
            var rb = target.Body;
            Held = target;
            target.IsHeld = true;
            localGrabOffset = Quaternion.Inverse(rb.rotation) * (worldGrabPoint - rb.position);
            HoldDistance = Mathf.Clamp(distance, minHoldDistance, maxHoldDistance);
            TargetPoint = worldGrabPoint;
            GrabPointWorld = worldGrabPoint;
            rb.angularDamping = Mathf.Max(target.AngularDamping, heldAngularDamping);
            rb.WakeUp();
            Grabbed?.Invoke(target);
        }

        /// <summary>Move the target point directly (for scripted or tracked pointers).</summary>
        public void SetTarget(Vector3 worldTarget) => TargetPoint = worldTarget;

        public void Release()
        {
            if (Held == null) return;
            var o = Held;
            Held = null;
            LastAppliedForce = Vector3.zero;
            if (o != null)
            {
                o.IsHeld = false;
                if (o.Body != null) o.Body.angularDamping = o.AngularDamping;
            }
            Released?.Invoke(o);
        }

        /// <summary>Release and launch along <paramref name="direction"/>. Δv = min(throwSpeed, maxThrowImpulse / mass).</summary>
        public void Throw(Vector3 direction)
        {
            var o = Held;
            if (o == null) return;
            Release();
            var rb = o.Body;
            float dv = Mathf.Min(throwSpeed, maxThrowImpulse / Mathf.Max(0.001f, rb.mass));
            rb.AddForce(direction.normalized * dv, ForceMode.VelocityChange);
        }

        void ApplyGrabForce(float dt)
        {
            if (Held == null) return;
            var rb = Held.Body;
            if (rb.isKinematic)
            {
                Release();
                return;
            }

            GrabPointWorld = rb.position + rb.rotation * localGrabOffset;
            Vector3 error = TargetPoint - GrabPointWorld;
            if (error.magnitude > breakDistance)
            {
                Release();
                return;
            }

            Vector3 pointVelocity = rb.GetPointVelocity(GrabPointWorld);
            float damping = 2f * Mathf.Sqrt(stiffness) * dampingRatio;
            Vector3 force = rb.mass * (stiffness * error - damping * pointVelocity);
            if (rb.useGravity) force -= rb.mass * Physics.gravity; // hold against gravity
            force = Vector3.ClampMagnitude(force, maxForce);
            LastAppliedForce = force;
            rb.AddForceAtPosition(force, GrabPointWorld, ForceMode.Force);
        }

        void DragWhilePaused()
        {
            var rb = Held.Body;
            Vector3 desired = TargetPoint - rb.rotation * localGrabOffset;
            Held.StopMotion();
            Held.transform.position = desired;
            Physics.SyncTransforms();
            GrabPointWorld = TargetPoint;
        }
    }
}
