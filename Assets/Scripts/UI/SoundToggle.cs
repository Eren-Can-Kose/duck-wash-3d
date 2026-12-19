using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Mutes/unmutes all game audio through AudioListener.volume (so sounds added later are covered too)
    /// and remembers the choice in PlayerPrefs.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class SoundToggle : MonoBehaviour
    {
        const string SoundKey = "sound_on";

        [SerializeField] Image icon;
        [SerializeField] TMP_Text label;
        [SerializeField] Sprite onSprite;
        [SerializeField] Sprite offSprite;

        bool soundOn;

        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Toggle);
            RefreshFromPrefs();
        }

        public void RefreshFromPrefs()
        {
            soundOn = PlayerPrefs.GetInt(SoundKey, 1) == 1;
            Apply();
        }

        void Toggle()
        {
            soundOn = !soundOn;
            PlayerPrefs.SetInt(SoundKey, soundOn ? 1 : 0);
            PlayerPrefs.Save();
            Apply();
        }

        void Apply()
        {
            AudioListener.volume = soundOn ? 1f : 0f;
            icon.sprite = soundOn ? onSprite : offSprite;
            label.text = soundOn ? "Ses Açık" : "Ses Kapalı";
        }
    }
}
