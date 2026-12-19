using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// The bottom bar. Fills the cell of the open sheet pink (label and icon white); with no sheet open, the cell without
    /// a panel (Banyo) is the active one. Tapping a cell closes the other cells' sheets, so sheets never stack.
    /// A cell's "Badge" child keeps its own colours.
    /// </summary>
    public class BottomNav : MonoBehaviour
    {
        [SerializeField, Tooltip("Each cell's flat face (under its Button).")] Image[] cells;
        [SerializeField, Tooltip("The sheet each cell opens; leave empty for the cell that is active when no sheet is open.")] GameObject[] panels;

        int active = -2;

        void Awake()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                int cell = i;
                cells[i].GetComponentInParent<Button>().onClick.AddListener(() => CloseOthers(cell));
            }
        }

        void CloseOthers(int cell)
        {
            for (int i = 0; i < panels.Length; i++)
                if (i != cell && panels[i] != null) panels[i].SetActive(false);
        }

        void Update()
        {
            int open = -1, fallback = -1;
            for (int i = 0; i < cells.Length; i++)
            {
                if (panels[i] == null) fallback = i;
                else if (panels[i].activeInHierarchy) { open = i; break; }
            }
            if (open < 0) open = fallback;
            if (open == active) return;
            active = open;
            for (int i = 0; i < cells.Length; i++) Paint(cells[i], i == active);
        }

        static void Paint(Image cell, bool on)
        {
            cell.color = on ? UiPalette.Pink : new Color(1f, 1f, 1f, 0f);
            foreach (Graphic graphic in cell.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic == cell || graphic.transform.parent.name == "Badge" || graphic.name == "Badge") continue;
                graphic.color = on ? UiPalette.White : UiPalette.InkSoft;
            }
        }
    }
}
