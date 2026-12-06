using UnityEngine;

namespace DuckWash.Cleaning
{
    /// <summary>
    /// Lets the player spin the object to reach every side: horizontal drag turns it around the
    /// world up axis, vertical drag tilts it toward/away from the camera (clamped so it never flips).
    /// <see cref="Turn"/> and <see cref="AnglesToward"/> let the Döner Tabla item turn it by itself.
    /// </summary>
    public class DuckTurntable : MonoBehaviour
    {
        [SerializeField, Tooltip("Degrees turned when dragging across the full screen width.")]
        float degreesPerScreen = 360f;
        [SerializeField, Range(0f, 89f)] float maxTilt = 70f;

        Quaternion baseRotation;
        float yaw;
        float tilt;
        Vector3 tiltAxis = Vector3.right;

        void Awake()
        {
            baseRotation = transform.rotation;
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

        /// <summary>Turns around the world up axis and tilts toward/away from the camera (tilt stays clamped).</summary>
        public void Turn(float yawDegrees, float tiltDegrees)
        {
            yaw += yawDegrees;
            tilt = Mathf.Clamp(tilt + tiltDegrees, -maxTilt, maxTilt);
            Apply();
        }

        /// <summary>
        /// The turn (x, around the up axis) and then tilt (y) that would move the object's point at
        /// <paramref name="worldFrom"/> onto the direction of <paramref name="worldTo"/>, in degrees.
        /// </summary>
        public Vector2 AnglesToward(Vector3 worldFrom, Vector3 worldTo)
        {
            Vector3 pivot = transform.position;
            Vector3 from = worldFrom - pivot, to = worldTo - pivot;
            float yawDelta = Vector3.SignedAngle(Vector3.ProjectOnPlane(from, Vector3.up), Vector3.ProjectOnPlane(to, Vector3.up), Vector3.up);
            from = Quaternion.AngleAxis(yawDelta, Vector3.up) * from;
            float tiltDelta = Vector3.SignedAngle(Vector3.ProjectOnPlane(from, tiltAxis), Vector3.ProjectOnPlane(to, tiltAxis), tiltAxis);
            return new Vector2(yawDelta, tiltDelta);
        }

        void Apply() =>
            transform.rotation = Quaternion.AngleAxis(tilt, tiltAxis) * Quaternion.AngleAxis(yaw, Vector3.up) * baseRotation;
    }
}
