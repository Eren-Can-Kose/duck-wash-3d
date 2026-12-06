using DuckWash.Cleaning;
using UnityEngine;

namespace DuckWash.Items
{
    /// <summary>
    /// Döner Tabla, while a duck is being hand washed (the brush has a turntable) and a spin item is owned:
    /// - finger down on dirt: the duck turns steadily so the sponge cleans a band around it;
    /// - finger down on a clean spot: the duck turns and tilts so the nearest dirt comes under the sponge's centre;
    /// - finger down elsewhere: it comes to rest (the player is turning it or slid off);
    /// - finger up: the duck turns around by itself at the item's speed.
    /// Each case only sets a wanted turn speed; the actual speed eases toward it, so starts, stops and changes of
    /// direction are smooth, and a chase slows down as the dirt nears the sponge.
    /// </summary>
    public class AutoSpin : MonoBehaviour
    {
        [SerializeField] CleaningBrush brush;
        [SerializeField] ItemManager items;
        [SerializeField, Tooltip("Turn speed (degrees per second) while the sponge is on dirt.")] float sweepSpeed = 60f;
        [SerializeField, Tooltip("Fastest turn (degrees per second) while bringing dirt under the sponge.")] float seekSpeed = 360f;
        [SerializeField, Tooltip("Chase speed per degree still to go (1/s): higher closes in faster, lower slows down earlier.")] float seekGain = 10f;
        [SerializeField, Tooltip("Seconds the turn speed takes to (mostly) reach a new wanted speed.")] float smoothTime = 0.12f;
        [SerializeField, Tooltip("Longest time (seconds) one dirt point is chased before the nearest dirt is searched again.")] float searchInterval = 0.125f;
        [SerializeField, Tooltip("Seconds a chase may go on without reaching dirt before the duck sweeps on instead (dirt out of reach, e.g. underneath).")] float giveUpAfter = 0.6f;
        [SerializeField, Tooltip("Seconds of sweeping after giving up, to reach new dirt.")] float sweepAfterGiveUp = 0.5f;

        CleanableSurface target;
        Vector3 localDirt;
        float searchTimer;
        float chaseTime;
        float sweepTimer;
        DuckTurntable turning;
        Vector2 velocity; // degrees per second: x = turn, y = tilt

        void Update()
        {
            DuckTurntable turntable = brush.Turntable;
            float speed = turntable != null ? SpinSpeed() : 0f;
            if (turntable != turning)
            {
                turning = turntable;
                velocity = Vector2.zero;
                target = null;
            }
            if (speed <= 0f) return;

            Vector2 wanted = Wanted(speed);
            velocity = Vector2.Lerp(velocity, wanted, 1f - Mathf.Exp(-Time.deltaTime / smoothTime));
            turntable.Turn(velocity.x * Time.deltaTime, velocity.y * Time.deltaTime);
        }

        Vector2 Wanted(float idleSpeed)
        {
            if (!brush.IsHeld)
            {
                target = null;
                return new Vector2(idleSpeed, 0f);
            }
            if (!brush.IsScrubbing)
            {
                target = null;
                return Vector2.zero;
            }

            CleanableSurface surface = brush.ScrubSurface;
            sweepTimer -= Time.deltaTime;
            if (surface.LastScrubHitDirt || sweepTimer > 0f)
            {
                target = null;
                chaseTime = 0f;
                return new Vector2(sweepSpeed, 0f);
            }
            chaseTime += Time.deltaTime;
            if (chaseTime > giveUpAfter)
            {
                sweepTimer = sweepAfterGiveUp;
                return new Vector2(sweepSpeed, 0f);
            }

            searchTimer -= Time.deltaTime;
            bool arrived = target != null && (target.transform.TransformPoint(localDirt) - brush.ScrubPoint).sqrMagnitude
                < brush.Radius * brush.Radius * 0.04f;
            if (target != surface || arrived || searchTimer <= 0f)
            {
                searchTimer = searchInterval;
                target = surface.TryFindDirt(brush.ScrubPoint, brush.ScrubNormal, brush.Radius * 0.5f, out Vector3 dirt) ? surface : null;
                if (target != null) localDirt = target.transform.InverseTransformPoint(dirt);
            }
            if (target == null) return Vector2.zero;

            // Bring the dirt point under the sponge's centre (so the next band does not overlap the cleaned one),
            // slowing down as it gets close.
            Vector2 toGo = turning.AnglesToward(target.transform.TransformPoint(localDirt), brush.ScrubPoint);
            return Vector2.ClampMagnitude(toGo * seekGain, seekSpeed);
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
