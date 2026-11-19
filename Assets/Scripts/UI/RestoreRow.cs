using DuckWash.Ads;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>Last row of the packs page: restores one-time purchases and shows the store's latest message.</summary>
    public class RestoreRow : MonoBehaviour
    {
        [SerializeField] StoreService store;
        [SerializeField] Button restoreButton;
        [SerializeField] TMP_Text messageText;
        [SerializeField, TextArea] string idleText = "Reklamsız ve Başlangıç Paketi'ni başka bir cihazda aldıysan geri yükle.";

        void Awake()
        {
            restoreButton.onClick.AddListener(store.Restore);
            messageText.text = idleText;
            store.Message += Show;
        }

        void OnDestroy() => store.Message -= Show;

        void Show(string message) => messageText.text = $"<b>{message}</b>";
    }
}
