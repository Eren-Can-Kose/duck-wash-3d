using UnityEngine;

namespace DuckWash.Cleaning
{
    /// <summary>
    /// Lets the player spin the object to reach every side: horizontal drag turns it around the
    /// world up axis, vertical drag tilts it toward/away from the camera (clamped so it never flips).
    /// <see cref="Spin"/> lets the Döner Tabla item turn it around any axis, all the way over if needed.
    /// </summary>
    public class DuckTurntable : MonoBehaviour
    {
        [SerializeField, Tooltip("Degrees turned when dragging across the full screen width.")]
        float degreesPerScreen = 360f;
        [SerializeField, Range(0f, 89f)] float maxTilt = 70f;

        Quaternion restRotation;
        Quaternion baseRotation;
        float yaw;
        float tilt;
        Vector3 tiltAxis = Vector3.right;

        /// <summary>The object's own up direction in world space (world up when it rests as placed).</summary>
        public Vector3 Up => transform.rotation * Quaternion.Inverse(restRotation) * Vector3.up;

        void Awake()
        {
            restRotation = baseRotation = transform.rotation;
        }

        /// <param name="screenDelta">Pointer movement in pixels since the last frame.</param>
        public void Rotate(Vector2 screenDelta, Camera viewCamera)
        {
            float degreesPerPixel = degreesPerScreen / Mathf.Max(1, Screen.width);
            yaw -= screenDelta.x * degreesPerPixel;
            tilt = Mathf.Clamp(tilt + screenDelta.y * degreesPerPixel, -maxTilt, maxTilt);

            tiltAxis = viewCamera.transform.right;
            Apply();
        }

        /// <summary>
        /// Turns the object around the world axis <paramref name="worldRotation"/> points along, by its length in degrees
        /// (not clamped). Dragging afterwards carries on from the new pose.
        /// </summary>
        public void Spin(Vector3 worldRotation)
        {
            float degrees = worldRotation.magnitude;
            if (degrees < 1e-6f) return;
            Quaternion pose = Quaternion.AngleAxis(tilt, tiltAxis) * Quaternion.AngleAxis(yaw, Vector3.up);
            baseRotation = (Quaternion.Inverse(pose) * Quaternion.AngleAxis(degrees, worldRotation / degrees) * pose * baseRotation).normalized;
            Apply();
        }

        void Apply() =>
            transform.rotation = Quaternion.AngleAxis(tilt, tiltAxis) * Quaternion.AngleAxis(yaw, Vector3.up) * baseRotation;
    }
}
