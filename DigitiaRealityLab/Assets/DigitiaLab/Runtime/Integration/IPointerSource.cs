using UnityEngine;

namespace Digitia.Lab.Integration
{
    /// <summary>
    /// A world-space pointing device that can select and grab objects. The mouse implements it
    /// today; a hand-tracking pinch ray or a tracked controller can implement it later without
    /// changing <see cref="Interaction.GrabController"/>.
    /// </summary>
    public interface IPointerSource
    {
        bool IsAvailable { get; }
        /// <summary>World-space ray the pointer is aiming along.</summary>
        Ray PointerRay { get; }
        bool PrimaryPressedThisFrame { get; }
        bool PrimaryHeld { get; }
        bool PrimaryReleasedThisFrame { get; }
        /// <summary>Change in hold distance requested this frame (metres).</summary>
        float HoldDistanceDelta { get; }
        /// <summary>True on the frame a throw is requested while holding.</summary>
        bool ThrowRequested { get; }
    }
}
