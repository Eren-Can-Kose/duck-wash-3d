using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// Moves the machine parts while the machine works: the collector's rotor spins and its claw dips once per delivery;
    /// the washer's drum turns while ducks are being washed. Parts are found by name in the imported model.
    /// </summary>
    public class MachineAnimator : MonoBehaviour
    {
        [SerializeField] CollectorMachine collector;
        [SerializeField] WasherMachine washer;
        [SerializeField] Transform rotor;
        [SerializeField] Transform claw;
        [SerializeField] Transform drum;
        [SerializeField] float rotorSpeed = 180f;
        [SerializeField] float drumSpeed = 240f;
        [SerializeField] float clawDip = 0.35f;

        Vector3 clawRest;
        float spin;

        void Awake()
        {
            if (claw != null) clawRest = claw.localPosition;
        }

        void Update()
        {
            bool working = collector != null
                ? collector.DucksPerMinute > 0f && !collector.Paused
                : washer != null && washer.Unlocked && washer.Working > 0;
            spin = Mathf.MoveTowards(spin, working ? 1f : 0f, Time.deltaTime * 2f);

            if (rotor != null) rotor.Rotate(Vector3.right, rotorSpeed * spin * Time.deltaTime, Space.Self);
            if (drum != null) drum.Rotate(Vector3.forward, drumSpeed * spin * Time.deltaTime, Space.Self);
            if (claw != null && collector != null)
            {
                // Dips near the end of each interval, as if grabbing the next duck.
                float p = collector.Progress;
                float dip = p > 0.75f ? Mathf.Sin((p - 0.75f) / 0.25f * Mathf.PI) : 0f;
                claw.localPosition = clawRest + Vector3.down * (clawDip * dip * spin);
            }
        }
    }
}
