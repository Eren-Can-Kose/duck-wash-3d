using DuckWash.Cleaning;
using UnityEngine;

namespace DuckWash.Items
{
    /// <summary>
    /// Döner Tabla, while a duck is being hand washed (the brush has a turntable), a spin item is owned and it is on:
    /// - finger down on the duck: a spiral that cleans the whole duck as fast as the sponge allows. The duck spins around
    ///   one of its own axes, square to the sponge so the surface passes under it on the widest circle, at the fastest
    ///   speed at which the sponge still cleans what passes under it (from the brush radius and strength). Each turn
    ///   it also rolls over by one brush width, so the circles neither overlap nor leave gaps, until every side —
    ///   underneath too — has passed under the sponge. When the sponge has been on clean surface for a moment, the
    ///   duck brings the nearest dirt under it and spirals on from there;
    /// - finger down off the duck: if the press began on it (the duck turned out from under the sponge, or the finger
    ///   slid off), the last scrubbed point is brought back under the sponge; if not (the player is turning it), it rests;
    /// - finger up: the duck turns around by itself at the item's speed and rights itself if it was rolled over or tilted.
    /// Each case only sets a wanted turn speed; the actual speed eases toward it, so all movement is smooth.
    /// </summary>
    public class AutoSpin : MonoBehaviour
    {
        // How fast (degrees per second, per degree still off upright) a rolled-over duck rights itself when let go.
        const float RightingGain = 2f;

        [SerializeField] CleaningBrush brush;
        [SerializeField] ItemManager items;
        [SerializeField, Tooltip("Surface speed under the sponge, in brush radii per second per unit of strength (1 = every point is cleaned in one pass).")]
        float sweepFactor = 1f;
        [SerializeField, Tooltip("Spiral step per turn, in brush radii.")] float bandFactor = 1f;
        [SerializeField, Tooltip("Fastest turn (degrees per second).")] float seekSpeed = 360f;
        [SerializeField, Tooltip("Chase speed per degree still to go (1/s): higher closes in faster, lower slows down earlier.")] float seekGain = 10f;
        [SerializeField, Tooltip("Seconds the turn speed takes to (mostly) reach a new wanted speed.")] float smoothTime = 0.12f;
        [SerializeField, Tooltip("Seconds on clean surface before jumping to the nearest dirt.")] float skipCleanAfter = 0.25f;
        [SerializeField, Tooltip("Longest time (seconds) one dirt point is chased before the nearest dirt is searched again.")] float searchInterval = 0.125f;
        [SerializeField, Tooltip("Seconds a chase may go on without reaching dirt before the spiral goes on instead.")] float giveUpAfter = 0.6f;
        [SerializeField, Tooltip("Seconds of spiralling after giving up, to reach new dirt.")] float spiralAfterGiveUp = 0.5f;

        /// <summary>The player's switch (Tabla Açık/Kapalı); off behaves as if the item were not owned.</summary>
        public bool On { get; set; } = true;

        /// <summary>True when a spin item is owned.</summary>
        public bool Owned => SpinSpeed() > 0f;

        CleanableSurface target;
        Vector3 localDirt;
        float searchTimer;
        float cleanTime;
        float chaseTime;
        float spiralTimer;
        Vector3 localLastScrub; // the last point under the sponge, fixed to the duck
        bool spiralling;
        Vector3 localSpinAxis; // the spiral's spin axis, fixed to the duck
        DuckTurntable turning;
        Vector3 velocity; // world angular velocity: axis times degrees per second

        void Update()
        {
            DuckTurntable turntable = brush.Turntable;
            float speed = turntable != null && On ? SpinSpeed() : 0f;
            if (turntable != turning)
            {
                turning = turntable;
                velocity = Vector3.zero;
                target = null;
                spiralling = false;
            }
            if (speed <= 0f)
            {
                velocity = Vector3.zero;
                return;
            }

            Vector3 wanted = Wanted(speed);
            velocity = Vector3.Lerp(velocity, wanted, 1f - Mathf.Exp(-Time.deltaTime / smoothTime));
            turntable.Spin(velocity * Time.deltaTime);
        }

        Vector3 Wanted(float idleSpeed)
        {
            if (!brush.IsHeld)
            {
                target = null;
                spiralling = false;
                return Vector3.up * idleSpeed + Righting();
            }
            CleanableSurface surface = brush.ScrubSurface;
            if (!brush.IsScrubbing)
            {
                target = null;
                spiralling = false;
                // The duck turned out from under a scrubbing finger: bring the last scrubbed point back under it.
                if (brush.IsScrubPress && surface != null && surface.gameObject == turning.gameObject && !surface.IsComplete)
                    return Toward(surface.transform.TransformPoint(localLastScrub), brush.ScrubPoint);
                return Vector3.zero;
            }
            localLastScrub = surface.transform.InverseTransformPoint(brush.ScrubPoint);

            spiralTimer -= Time.deltaTime;
            cleanTime = surface.LastScrubHitDirt ? 0f : cleanTime + Time.deltaTime;
            if (cleanTime < skipCleanAfter || spiralTimer > 0f)
            {
                target = null;
                chaseTime = 0f;
                return Spiral();
            }

            chaseTime += Time.deltaTime;
            if (chaseTime > giveUpAfter)
            {
                spiralTimer = spiralAfterGiveUp;
                return Spiral();
            }
            spiralling = false;

            searchTimer -= Time.deltaTime;
            bool arrived = target != null && (target.transform.TransformPoint(localDirt) - brush.ScrubPoint).sqrMagnitude
                < brush.Radius * brush.Radius * 0.04f;
            if (target != surface || arrived || searchTimer <= 0f)
            {
                searchTimer = searchInterval;
                target = surface.TryFindDirt(brush.ScrubPoint, brush.ScrubNormal, brush.Radius * 0.5f, out Vector3 dirt) ? surface : null;
                if (target != null) localDirt = target.transform.InverseTransformPoint(dirt);
            }
            if (target == null) return Spiral();

            return Toward(target.transform.TransformPoint(localDirt), brush.ScrubPoint);
        }

        /// <summary>Turns the duck's point at <paramref name="worldFrom"/> onto <paramref name="worldTo"/> the shortest way, slowing down as it gets close.</summary>
        Vector3 Toward(Vector3 worldFrom, Vector3 worldTo)
        {
            Vector3 pivot = turning.transform.position;
            Vector3 from = worldFrom - pivot, to = worldTo - pivot;
            Vector3 axis = Vector3.Cross(from, to);
            if (axis.sqrMagnitude < 1e-10f) return Vector3.zero;
            return axis.normalized * Mathf.Min(Vector3.Angle(from, to) * seekGain, seekSpeed);
        }

        /// <summary>
        /// Spin around an axis fixed to the duck, fast enough to clean in one pass, while rolling that axis toward the
        /// sponge by one brush width per turn: the circles under the sponge shrink to the pole, then grow on the other
        /// side, covering every side of the duck.
        /// </summary>
        Vector3 Spiral()
        {
            Vector3 offset = brush.ScrubPoint - turning.transform.position;
            if (!spiralling)
            {
                // Start on the widest circle: an axis square to the sponge, upright if possible (like a turntable).
                Vector3 start = Vector3.ProjectOnPlane(Vector3.up, offset);
                if (start.sqrMagnitude < 0.01f) start = Vector3.ProjectOnPlane(Vector3.right, offset);
                localSpinAxis = turning.transform.InverseTransformDirection(start.normalized);
                spiralling = true;
            }
            Vector3 spinAxis = turning.transform.TransformDirection(localSpinAxis);

            float reach = Mathf.Max(0.05f, offset.magnitude);
            float lever = Mathf.Max(0.05f, Vector3.ProjectOnPlane(offset, spinAxis).magnitude);
            float spinSpeed = Mathf.Min(seekSpeed, sweepFactor * brush.Radius * brush.Strength / lever * Mathf.Rad2Deg);
            float rollSpeed = bandFactor * brush.Radius / reach * Mathf.Rad2Deg * spinSpeed / 360f;
            return spinAxis * spinSpeed + Vector3.Cross(spinAxis, offset).normalized * rollSpeed;
        }

        /// <summary>Turns a rolled-over or tilted duck back upright, slowing down as it gets there.</summary>
        Vector3 Righting()
        {
            Vector3 up = turning.Up;
            float angle = Vector3.Angle(up, Vector3.up);
            if (angle < 0.01f) return Vector3.zero;
            Vector3 axis = Vector3.Cross(up, Vector3.up);
            if (axis.sqrMagnitude < 1e-6f) axis = Vector3.right;
            return axis.normalized * Mathf.Min(angle, 90f) * RightingGain;
        }

        float SpinSpeed()
        {
            float speed = 0f;
            foreach (ItemDefinition item in items.Items)
                if (item.SpinSpeed > speed && items.IsOwned(item)) speed = item.SpinSpeed;
            return speed;
        }
    }
}
