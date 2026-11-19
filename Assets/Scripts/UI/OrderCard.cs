using DuckWash.Gameplay;
using TMPro;
using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>The order strip under the progress card: what to do, how far along, and the reward. Announces finished orders.</summary>
    public class OrderCard : MonoBehaviour
    {
        [SerializeField] OrderManager orders;
        [SerializeField] GameHUD hud;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField] TMP_Text progressText;
        [SerializeField] TMP_Text rewardText;
        [SerializeField] RectTransform progressFill;

        void OnEnable()
        {
            orders.Changed += Refresh;
            orders.Completed += OnCompleted;
            Refresh();
        }

        void OnDisable()
        {
            orders.Changed -= Refresh;
            orders.Completed -= OnCompleted;
        }

        void Refresh()
        {
            descriptionText.text = $"Sipariş: {orders.Description}";
            progressText.text = $"{orders.Progress}/{orders.Target}";
            rewardText.text = $"+{orders.Reward:N0}";
            progressFill.anchorMax = new Vector2(orders.Target > 0 ? (float)orders.Progress / orders.Target : 0f, 1f);
        }

        void OnCompleted(int reward) => hud.ShowBanner("SİPARİŞ TAMAM!", $"Ödül <color=#B45309>+{reward:N0}</color>");
    }
}
