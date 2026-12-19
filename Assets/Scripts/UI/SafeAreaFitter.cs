using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Runtime notch / Dynamic Island / home-indicator Safe Area adapter for the HUD canvas.
    /// Shifts top-anchored and bottom-anchored HUD elements cleanly inside Screen.safeArea
    /// while filling the inset strips with crisp white ceramic backdrops so no black bars appear.
    /// Leaves the HUD hierarchy completely untouched for HudBuilder.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        static readonly string[] TopElements =
        {
            "TopBar", "GoalStrip", "OverviewHeader", "ProgressCard", "OrderCard", "RareBanner", "OnboardingBanner"
        };

        static readonly string[] BottomElements =
        {
            "BottomBar", "ControlsHint", "BoostBar", "CollectorPanel", "WasherPanel"
        };

        struct BaseOffsets
        {
            public RectTransform rect;
            public Vector2 offsetMin;
            public Vector2 offsetMax;
            public Vector2 anchoredPos;
            public bool stretch;
        }

        readonly List<BaseOffsets> topItems = new List<BaseOffsets>();
        readonly List<BaseOffsets> bottomItems = new List<BaseOffsets>();

        RectTransform canvasRect;
        RectTransform topBackdrop;
        RectTransform bottomBackdrop;
        Rect lastSafeArea;
        Vector2Int lastScreen;

        void Awake()
        {
            canvasRect = (RectTransform)transform;
            Cache(TopElements, topItems);
            Cache(BottomElements, bottomItems);
            topBackdrop = CreateBackdrop("TopSafeBackdrop", new Vector2(0f, 1f), Vector2.one);
            bottomBackdrop = CreateBackdrop("BottomSafeBackdrop", Vector2.zero, new Vector2(1f, 0f));
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreen.x || Screen.height != lastScreen.y)
                Apply();
        }

        void Cache(string[] names, List<BaseOffsets> target)
        {
            foreach (string n in names)
            {
                Transform child = transform.Find(n);
                if (child == null) continue;
                var rt = (RectTransform)child;
                target.Add(new BaseOffsets
                {
                    rect = rt,
                    offsetMin = rt.offsetMin,
                    offsetMax = rt.offsetMax,
                    anchoredPos = rt.anchoredPosition,
                    stretch = rt.anchorMin != rt.anchorMax
                });
            }
        }

        RectTransform CreateBackdrop(string name, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = UiPalette.White;
            img.raycastTarget = false;
            rt.SetAsFirstSibling();
            go.SetActive(false);
            return rt;
        }

        void Apply()
        {
            lastSafeArea = Screen.safeArea;
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.height <= 0 || canvasRect == null) return;

            float canvasH = canvasRect.rect.height;
            if (canvasH <= 1f) canvasH = 1920f;
            float pxToCanvas = canvasH / Screen.height;

            float topInset = Mathf.Max(0f, (Screen.height - (lastSafeArea.y + lastSafeArea.height)) * pxToCanvas);
            float bottomInset = Mathf.Max(0f, lastSafeArea.y * pxToCanvas);

            foreach (BaseOffsets item in topItems)
            {
                if (item.rect == null) continue;
                if (item.stretch)
                {
                    item.rect.offsetMin = item.offsetMin - new Vector2(0f, topInset);
                    item.rect.offsetMax = item.offsetMax - new Vector2(0f, topInset);
                }
                else
                {
                    item.rect.anchoredPosition = item.anchoredPos - new Vector2(0f, topInset);
                }
            }

            foreach (BaseOffsets item in bottomItems)
            {
                if (item.rect == null) continue;
                if (item.stretch)
                {
                    item.rect.offsetMin = item.offsetMin + new Vector2(0f, bottomInset);
                    item.rect.offsetMax = item.offsetMax + new Vector2(0f, bottomInset);
                }
                else
                {
                    item.rect.anchoredPosition = item.anchoredPos + new Vector2(0f, bottomInset);
                }
            }

            if (topBackdrop != null)
            {
                topBackdrop.gameObject.SetActive(topInset > 0.5f);
                topBackdrop.offsetMin = new Vector2(0f, -topInset);
                topBackdrop.offsetMax = Vector2.zero;
            }
            if (bottomBackdrop != null)
            {
                bottomBackdrop.gameObject.SetActive(bottomInset > 0.5f);
                bottomBackdrop.offsetMin = Vector2.zero;
                bottomBackdrop.offsetMax = new Vector2(0f, bottomInset);
            }
        }
    }
}
