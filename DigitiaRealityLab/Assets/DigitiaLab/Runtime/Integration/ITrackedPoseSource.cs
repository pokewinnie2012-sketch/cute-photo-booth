using UnityEngine;

namespace Digitia.Lab.Integration
{
    /// <summary>
    /// Supplies a real-world camera pose (e.g. from webcam visual odometry, AR tracking or a
    /// motion-capture system). When assigned to <see cref="Interaction.LabCameraController"/>
    /// and <see cref="HasPose"/> is true, the virtual camera follows it instead of keyboard/mouse.
    /// </summary>
    public interface ITrackedPoseSource
    {
        bool HasPose { get; }
        /// <summary>Camera pose in laboratory world space (metres).</summary>
        Pose CurrentPose { get; }
    }
}
