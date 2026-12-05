using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DuckWash.Factory
{
    /// <summary>
    /// Turns the single pointer into taps: a press that starts and ends off the UI, moves little and is short.
    /// Each user keeps its own tracker and calls <see cref="Poll"/> once per frame.
    /// </summary>
    public class TapTracker
    {
        const float MaxMovePixels = 30f;
        const float MaxSeconds = 0.5f;
        static readonly List<RaycastResult> UiHits = new List<RaycastResult>();

        bool pressed, valid;
        Vector2 start;
        float startTime;

        /// <summary>True on the frame a tap ends, with its screen position.</summary>
        public bool Poll(out Vector2 position)
        {
            position = default;
            Pointer pointer = Pointer.current;
            if (pointer == null) return false;
            Vector2 current = pointer.position.ReadValue();

            if (pointer.press.isPressed)
            {
                if (!pressed)
                {
                    pressed = true;
                    start = current;
                    startTime = Time.unscaledTime;
                    valid = !IsOverUI(current);
                }
                else if ((current - start).sqrMagnitude > MaxMovePixels * MaxMovePixels) valid = false;
                return false;
            }

            if (!pressed) return false;
            pressed = false;
            position = current;
            return valid && Time.unscaledTime - startTime <= MaxSeconds;
        }

        /// <summary>Forgets a press in progress (e.g. one that began during a zoom).</summary>
        public void Cancel() => valid = false;

        public static bool IsOverUI(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;
            UiHits.Clear();
            eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = screenPosition }, UiHits);
            return UiHits.Count > 0;
        }
    }
}
