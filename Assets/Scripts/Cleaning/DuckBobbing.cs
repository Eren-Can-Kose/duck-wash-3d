using UnityEngine;

namespace DuckWash.Cleaning
{
    /// <summary>
    /// Gentle, cozy floating bob in the bathwater so the toy feels alive when resting in the tub.
    /// Automatically yields while scrubbing, celebrating or exiting.
    /// </summary>
    public class DuckBobbing : MonoBehaviour
    {
        [SerializeField] float amplitude = 0.026f;
        [SerializeField] float frequency = 0.55f;

        Vector3 restPosition;
        bool active;
        float phase;
        float blend;
        CleaningBrush brush;

        public void Begin(Vector3 rest, CleaningBrush cleaningBrush)
        {
            restPosition = rest;
            brush = cleaningBrush;
            phase = 0f;
            blend = 0f;
            active = true;
        }

        public void Stop()
        {
            active = false;
            transform.position = restPosition;
        }

        void LateUpdate()
        {
            if (!active) return;
            bool calm = brush == null || !brush.IsHeld;
            blend = Mathf.MoveTowards(blend, calm ? 1f : 0f, Time.deltaTime * 3.5f);
            phase += Time.deltaTime * frequency * Mathf.PI * 2f;
            float y = Mathf.Sin(phase) * amplitude * blend;
            transform.position = restPosition + Vector3.up * y;
        }
    }
}
