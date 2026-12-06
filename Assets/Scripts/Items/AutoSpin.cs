using DuckWash.Cleaning;
using UnityEngine;

namespace DuckWash.Items
{
    /// <summary>
    /// Döner Tabla, while a duck is being hand washed (the brush has a turntable) and a spin item is owned:
    /// - finger down on dirt: the duck turns steadily so the sponge cleans a band around it;
    /// - finger down on a clean spot: the duck turns and tilts so the nearest dirt comes under the sponge;
    /// - finger down elsewhere: nothing (the player is turning it or slid off);
    /// - finger up: the duck turns around by itself at the item's speed.
    /// </summary>
    public class AutoSpin : MonoBehaviour
    {
        [SerializeField] CleaningBrush brush;
        [SerializeField] ItemManager items;
        [SerializeField, Tooltip("Turn speed (degrees per second) while the sponge is on dirt.")] float sweepSpeed = 60f;
        [SerializeField, Tooltip("Turn speed (degrees per second) while bringing dirt under the sponge.")] float seekSpeed = 360f;
        [SerializeField, Tooltip("Longest time (seconds) one dirt point is chased before the nearest dirt is searched again.")] float searchInterval = 0.125f;
        [SerializeField, Tooltip("Seconds a chase may go on without reaching dirt before the duck sweeps on instead (dirt out of reach, e.g. underneath).")] float giveUpAfter = 0.6f;
        [SerializeField, Tooltip("Seconds of sweeping after giving up, to reach new dirt.")] float sweepAfterGiveUp = 0.5f;

        CleanableSurface target;
        Vector3 localDirt;
        float searchTimer;
        float chaseTime;
        float sweepTimer;

        void Update()
        {
            DuckTurntable turntable = brush.Turntable;
            float speed = turntable != null ? SpinSpeed() : 0f;
            if (speed <= 0f)
            {
                target = null;
                return;
            }

            if (!brush.IsHeld)
            {
                target = null;
                turntable.Spin(speed * Time.deltaTime);
                return;
            }
            if (!brush.IsScrubbing)
            {
                target = null;
                return;
            }

            CleanableSurface surface = brush.ScrubSurface;
            sweepTimer -= Time.deltaTime;
            if (surface.LastScrubHitDirt || sweepTimer > 0f)
            {
                target = null;
                chaseTime = 0f;
                turntable.Spin(sweepSpeed * Time.deltaTime);
                return;
            }
            chaseTime += Time.deltaTime;
            if (chaseTime > giveUpAfter)
            {
                sweepTimer = sweepAfterGiveUp;
                return;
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
            if (target == null) return;

            // The dirt point turns with the duck until it sits under the sponge's centre, so the next band does not
            // overlap the cleaned one.
            turntable.TurnToward(target.transform.TransformPoint(localDirt), brush.ScrubPoint, seekSpeed * Time.deltaTime);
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
