using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DuckWash.Cleaning
{
    /// <summary>
    /// Reads the single pointer (finger or mouse). What a press does is decided when it starts:
    /// on UI it is left to the UI, on a CleanableSurface it scrubs, on empty space it spins the turntable.
    /// Consecutive scrub frames are joined into a capsule so fast swipes leave no gaps.
    /// </summary>
    public class CleaningBrush : MonoBehaviour
    {
        enum Gesture { None, Scrub, Rotate }

        [SerializeField] Camera viewCamera;
        [SerializeField, Tooltip("Object spun when dragging outside of it.")] DuckTurntable turntable;
        [SerializeField, Tooltip("Brush radius in world units. Overridden by the Brush Radius upgrade.")] float radius = 0.15f;
        [SerializeField, Tooltip("How much a point under the brush centre is cleaned per second (1 = fully clean in one second). Overridden by the Cleaning Power upgrade.")]
        float strength = 8f;
        [SerializeField] float maxRayDistance = 50f;

        static readonly List<RaycastResult> UiHits = new List<RaycastResult>();

        bool pressed;
        Gesture gesture;
        Vector2 lastPointerPosition;
        CleanableSurface lastSurface;
        Vector3 lastPoint;

        public DuckTurntable Turntable
        {
            get => turntable;
            set => turntable = value;
        }

        public float Radius
        {
            get => radius;
            set => radius = Mathf.Max(0.01f, value);
        }

        public float Strength
        {
            get => strength;
            set => strength = Mathf.Max(0f, value);
        }

        /// <summary>True on frames where the brush is on a surface that still has dirt.</summary>
        public bool IsScrubbing { get; private set; }
        public Vector3 ScrubPoint { get; private set; }
        public Vector3 ScrubNormal { get; private set; }

        void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
        }

        void Update()
        {
            IsScrubbing = false;
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.isPressed)
            {
                pressed = false;
                lastSurface = null;
                return;
            }

            Vector2 position = pointer.position.ReadValue();
            bool onSurface = TryHitSurface(position, out RaycastHit hit, out CleanableSurface surface);

            if (!pressed)
            {
                pressed = true;
                lastPointerPosition = position;
                gesture = IsOverUI(position) ? Gesture.None : onSurface ? Gesture.Scrub : Gesture.Rotate;
            }

            switch (gesture)
            {
                case Gesture.Rotate:
                    if (turntable != null) turntable.Rotate(position - lastPointerPosition, viewCamera);
                    lastPointerPosition = position;
                    break;

                case Gesture.Scrub when onSurface:
                    Vector3 from = surface == lastSurface ? lastPoint : hit.point;
                    surface.Scrub(from, hit.point, hit.normal, radius, strength * Time.deltaTime);
                    lastSurface = surface;
                    lastPoint = hit.point;
                    IsScrubbing = !surface.IsComplete;
                    ScrubPoint = hit.point;
                    ScrubNormal = hit.normal;
                    break;

                default:
                    lastSurface = null;
                    break;
            }
        }

        bool TryHitSurface(Vector2 screenPosition, out RaycastHit hit, out CleanableSurface surface)
        {
            surface = null;
            Ray ray = viewCamera.ScreenPointToRay(screenPosition);
            return Physics.Raycast(ray, out hit, maxRayDistance) && hit.collider.TryGetComponent(out surface);
        }

        static bool IsOverUI(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;
            UiHits.Clear();
            eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = screenPosition }, UiHits);
            return UiHits.Count > 0;
        }
    }
}
