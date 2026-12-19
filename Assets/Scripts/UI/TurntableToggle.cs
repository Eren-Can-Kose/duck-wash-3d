using DuckWash.Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// The hand-area switch for Döner Tabla: its button is shown once the item is owned, pink while on, and the choice is
    /// remembered in PlayerPrefs. Lives on an always-active parent so it can show the button again.
    /// </summary>
    public class TurntableToggle : MonoBehaviour
    {
        const string OnKey = "turntable_on";

        [SerializeField] AutoSpin spin;
        [SerializeField] Button button;
        [SerializeField, Tooltip("The button's flat face (pink when on).")] Image face;
        [SerializeField] TMP_Text label;

        void Awake()
        {
            button.onClick.AddListener(Toggle);
            spin.On = PlayerPrefs.GetInt(OnKey, 1) == 1;
            Apply();
        }

        void Update()
        {
            bool owned = spin.Owned;
            if (button.gameObject.activeSelf != owned) button.gameObject.SetActive(owned);
        }

        void Toggle()
        {
            spin.On = !spin.On;
            PlayerPrefs.SetInt(OnKey, spin.On ? 1 : 0);
            PlayerPrefs.Save();
            Apply();
        }

        void Apply()
        {
            face.color = spin.On ? UiPalette.Pink : UiPalette.White;
            var rootImg = button.GetComponent<Image>();
            if (rootImg != null) rootImg.color = spin.On ? UiPalette.PinkDark : UiPalette.BorderDark;
            Color content = spin.On ? UiPalette.White : UiPalette.Ink;
            foreach (Graphic graphic in face.GetComponentsInChildren<Graphic>(true))
                if (graphic != face) graphic.color = content;
            label.text = spin.On ? "Tabla Açık" : "Tabla Kapalı";
        }
    }
}
