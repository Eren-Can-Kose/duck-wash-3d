using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Base for full-screen modals: an open button, a close button and a root whose backdrop is a raycast target,
    /// so touches never reach the duck while it is open.
    /// </summary>
    public abstract class ModalPanel : MonoBehaviour
    {
        static readonly HashSet<ModalPanel> OpenModals = new HashSet<ModalPanel>();
        static readonly HashSet<GameObject> ExternalPanels = new HashSet<GameObject>();

        [SerializeField] protected GameObject panel;
        [SerializeField, Tooltip("Optional: some modals open themselves.")] protected Button openButton;
        [SerializeField] protected Button closeButton;

        /// <summary>Registers a non-ModalPanel full-screen sheet (MarketPanel, HowToPanel) for AnyOpen checks.</summary>
        public static void RegisterExternal(GameObject panelObject)
        {
            if (panelObject != null) ExternalPanels.Add(panelObject);
        }

        /// <summary>True while any modal sheet is open on screen.</summary>
        public static bool AnyOpen
        {
            get
            {
                OpenModals.RemoveWhere(m => m == null || m.panel == null || !m.panel.activeInHierarchy);
                if (OpenModals.Count > 0) return true;
                ExternalPanels.RemoveWhere(p => p == null);
                foreach (GameObject ext in ExternalPanels)
                    if (ext.activeInHierarchy) return true;
                return false;
            }
        }

        public bool IsOpen => panel != null && panel.activeSelf;

        public event Action Closed;

        protected virtual void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(Open);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            panel.SetActive(false);
        }

        protected virtual void OnDestroy()
        {
            OpenModals.Remove(this);
        }

        public void Open()
        {
            panel.SetActive(true);
            OpenModals.Add(this);
            OnOpened();
        }

        public void Close()
        {
            bool wasOpen = IsOpen;
            panel.SetActive(false);
            OpenModals.Remove(this);
            if (wasOpen) Closed?.Invoke();
        }

        protected virtual void OnOpened() { }
    }
}
