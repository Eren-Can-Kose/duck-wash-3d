using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DuckWash.Cleaning
{
    /// <summary>
    /// Reads the single pointer (finger or mouse). What a press does is decided when it starts:
    /// on UI or a blocking collider (the glass) it is left alone, on a CleanableSurface it scrubs, on empty space it spins the turntable.
    /// AreaView disables the brush outside the hand area; a press still held when it is enabled again does nothing.
    /// Consecutive scrub frames are joined into a capsule so fast swipes leave no gaps.
    /// </summary>
    public class CleaningBrush : MonoBehaviour
    {
        enum Gesture { None, Scrub, Rotate }

        [SerializeField] Camera viewCamera;
        [SerializeField, Tooltip("Object spun when dragging outside of it.")] DuckTurntable turntable;
        [SerializeField, Tooltip("Brush radius in world units. Overridden by the Brush Radius upgrade.")] float radius = 0.22f;
        [SerializeField, Tooltip("How much a point under the brush centre is cleaned per second (1 = fully clean in one second). Overridden by the Cleaning Power upgrade.")]
        float strength = 16.25f;
        [SerializeField] float maxRayDistance = 50f;
        [SerializeField, Tooltip("Layers the brush ray can hit (area hotspots are left out).")] LayerMask rayMask = ~0;
        [SerializeField, Tooltip("A press that starts on these layers (the glass) neither scrubs nor rotates.")] LayerMask blockMask;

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

        /// <summary>True while the finger (or mouse button) is down, whatever the press does.</summary>
        public bool IsHeld => pressed;

        /// <summary>True while a press that began on a surface is down, even when the finger is off it right now.</summary>
        public bool IsScrubPress => pressed && gesture == Gesture.Scrub;

        /// <summary>The surface under the brush on scrubbing frames.</summary>
        public CleanableSurface ScrubSurface { get; private set; }

        /// <summary>True on frames where the brush is on a surface that still has dirt.</summary>
        public bool IsScrubbing { get; private set; }
        public Vector3 ScrubPoint { get; private set; }
        public Vector3 ScrubNormal { get; private set; }

        void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
        }

        void OnEnable()
        {
            // A press that began elsewhere (e.g. the tap that zoomed in) must not turn into scrubbing.
            pressed = Pointer.current != null && Pointer.current.press.isPressed;
            gesture = Gesture.None;
            lastSurface = null;
        }

        void OnDisable()
        {
            IsScrubbing = false;
            pressed = false;
            lastSurface = null;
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
            bool onSurface = TryHitSurface(position, out RaycastHit hit, out CleanableSurface surface, out bool blocked);

            if (!pressed)
            {
                pressed = true;
                lastPointerPosition = position;
                gesture = IsOverUI(position) || blocked ? Gesture.None : onSurface ? Gesture.Scrub : Gesture.Rotate;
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
                    ScrubSurface = surface;
                    ScrubPoint = hit.point;
                    ScrubNormal = hit.normal;
                    break;

                default:
                    lastSurface = null;
                    break;
            }
        }

        bool TryHitSurface(Vector2 screenPosition, out RaycastHit hit, out CleanableSurface surface, out bool blocked)
        {
            surface = null;
            blocked = false;
            Ray ray = viewCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out hit, maxRayDistance, rayMask)) return false;
            blocked = (blockMask.value & (1 << hit.collider.gameObject.layer)) != 0;
            return hit.collider.TryGetComponent(out surface);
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
