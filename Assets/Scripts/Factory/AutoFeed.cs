using DuckWash.Gameplay;
using DuckWash.Items;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>
    /// Auto-feed items (Kapı Mandalı, Yaylı Kapak, Sürekli Akış): once the tub is empty, the best owned item
    /// brings the next duck from the glass after its delay. Without one the player taps the glass.
    /// </summary>
    public class AutoFeed : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField] ItemManager items;

        float waitingSince = -1f;

        /// <summary>Shortest delay among owned auto-feed items, or -1 when none is owned.</summary>
        public float Delay
        {
            get
            {
                float best = -1f;
                foreach (ItemDefinition item in items.Items)
                    if (item.IsAutoFeed && items.IsOwned(item) && (best < 0f || item.FeedDelay < best)) best = item.FeedDelay;
                return best;
            }
        }

        void Update()
        {
            if (!station.WaitingForDuck)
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
