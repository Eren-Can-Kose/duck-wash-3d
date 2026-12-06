using UnityEngine;

namespace DuckWash.Cleaning
{
    /// <summary>
    /// Lets the player spin the object to reach every side: horizontal drag turns it around the
    /// world up axis, vertical drag tilts it toward/away from the camera (clamped so it never flips).
    /// <see cref="Spin"/> turns it around the up axis by itself (the Döner Tabla item).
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

        /// <summary>Turns around the world up axis by <paramref name="degrees"/>, keeping the player's tilt.</summary>
        public void Spin(float degrees)
        {
            yaw += degrees;
            Apply();
        }

        void Apply() =>
            transform.rotation = Quaternion.AngleAxis(tilt, tiltAxis) * Quaternion.AngleAxis(yaw, Vector3.up) * baseRotation;
    }
}
