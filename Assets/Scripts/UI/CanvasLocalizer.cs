using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DuckWash.UI
{
    /// <summary>
    /// Live HUD Canvas translator driven by <see cref="Loc"/>.
    /// Tracks every TMP_Text under the HUD, preserves each label's latest Turkish source string,
    /// applies invariant English uppercase when FontStyles.UpperCase is set (avoiding Turkish dotted 'İ'),
    /// and instantaneously switches the entire UI when Language is toggled in Settings.
    /// </summary>
    public class CanvasLocalizer : MonoBehaviour
    {
        class Slot
        {
            public TMP_Text label;
            public string trSource;
            public string lastWritten;
        }

        readonly List<Slot> slots = new List<Slot>(180);
        readonly HashSet<TMP_Text> tracked = new HashSet<TMP_Text>();
        float rescanTimer;

        void Awake() => ScanAll();

        void OnEnable()
        {
            Loc.Changed += RefreshAll;
            RefreshAll();
        }

        void OnDisable() => Loc.Changed -= RefreshAll;

        void LateUpdate()
        {
            rescanTimer -= Time.unscaledDeltaTime;
            if (rescanTimer <= 0f)
            {
                rescanTimer = 0.5f;
                ScanAll();
            }

            bool en = Loc.IsEnglish;
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                Slot s = slots[i];
                if (s.label == null) { slots.RemoveAt(i); continue; }
                if (!s.label.gameObject.activeInHierarchy) continue;

                string current = s.label.text;
                if (string.Equals(current, s.lastWritten, System.StringComparison.Ordinal)) continue;

                s.trSource = current;
                ApplySlot(s, en);
            }
        }

        void ScanAll()
        {
            var all = GetComponentsInChildren<TMP_Text>(true);
            bool en = Loc.IsEnglish;
            foreach (TMP_Text t in all)
            {
                if (t == null || !tracked.Add(t)) continue;
                string src = t.text ?? "";
                var slot = new Slot { label = t, trSource = src, lastWritten = src };
                if (en) ApplySlot(slot, true);
                slots.Add(slot);
            }
        }

        public void RefreshAll()
        {
            ScanAll();
            bool en = Loc.IsEnglish;
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                Slot s = slots[i];
                if (s.label == null) { slots.RemoveAt(i); continue; }
                // Capture any fresh dynamic string written before RefreshAll() ran
                if (!string.Equals(s.label.text, s.lastWritten, System.StringComparison.Ordinal))
                    s.trSource = s.label.text ?? "";
                ApplySlot(s, en);
            }
        }

        static void ApplySlot(Slot s, bool en)
        {
            string target = en ? Loc.ToEnglish(s.trSource) : s.trSource;
            if (en && !string.IsNullOrEmpty(target) && (s.label.fontStyle & FontStyles.UpperCase) != 0)
                target = UpperInvariantPreservingTags(target);

            s.lastWritten = target;
            if (!string.Equals(s.label.text, target, System.StringComparison.Ordinal))
                s.label.text = target;
        }

        static string UpperInvariantPreservingTags(string input)
        {
            if (input.IndexOf('<') < 0) return input.ToUpperInvariant();
            var sb = new System.Text.StringBuilder(input.Length);
            bool inTag = false;
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (c == '<') inTag = true;
                sb.Append(inTag ? c : char.ToUpperInvariant(c));
                if (c == '>') inTag = false;
            }
            return sb.ToString();
        }
    }
}
