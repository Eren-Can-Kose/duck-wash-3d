using DuckWash.Gameplay;
using DuckWash.Items;
using DuckWash.UI;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// Brings the next duck from the glass once the tub is empty and the player is in the hand area with no modal open:
    /// after AutoDeliverDelay once the collector has an upgrade, or sooner with an auto-feed item (Kapı Mandalı, Yaylı Kapak, Sürekli Akış).
    /// Without either the player taps the glass.
    /// </summary>
    public class AutoFeed : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField] ItemManager items;
        [SerializeField] MachineUpgrades machines;
        [SerializeField] AreaView areas;

        float waitingSince = -1f;

        void Awake()
        {
            if (areas == null) areas = FindAnyObjectByType<AreaView>();
        }

        /// <summary>Shortest delay of the upgraded collector and the owned auto-feed items, or -1 when the player taps.</summary>
        public float Delay
        {
            get
            {
                float best = machines.AutoDeliver ? MachineUpgrades.AutoDeliverDelay : -1f;
                foreach (ItemDefinition item in items.Items)
                    if (item.IsAutoFeed && items.IsOwned(item) && (best < 0f || item.FeedDelay < best)) best = item.FeedDelay;
                return best;
            }
        }

        void Update()
        {
            bool inHand = areas == null || (areas.Current == Area.Hand && !areas.IsMoving);
            if (!station.WaitingForDuck || !inHand || ModalPanel.AnyOpen)
            {
                waitingSince = -1f;
                return;
            }
            if (waitingSince < 0f) waitingSince = Time.time;
            float delay = Delay;
            if (delay >= 0f && Time.time - waitingSince >= delay) station.RequestDuck();
        }
    }
}
