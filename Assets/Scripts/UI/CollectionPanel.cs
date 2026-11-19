using DuckWash.Collection;
using TMPro;
using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>"Koleksiyon" modal: discovered count and showcase income on top, one row per duck type below.</summary>
    public class CollectionPanel : ModalPanel
    {
        [SerializeField] CollectionManager collection;
        [SerializeField] TMP_Text summaryText;
        [SerializeField] TMP_Text incomeText;

        void OnEnable()
        {
            collection.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => collection.Changed -= Refresh;

        protected override void OnOpened() => Refresh();

        void Update()
        {
            // Income follows Duck Value upgrades too, so keep it fresh while open.
            if (IsOpen) incomeText.text = $"+{collection.IncomePerMinute:0.#}/dk";
        }

        void Refresh()
        {
            summaryText.text = $"Keşfedilen: {collection.DiscoveredCount}/{collection.TotalTypes}";
            incomeText.text = $"+{collection.IncomePerMinute:0.#}/dk";
        }
    }
}
