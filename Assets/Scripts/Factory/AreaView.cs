using System;
using System.Collections;
using DuckWash.Cleaning;
using UnityEngine;

namespace DuckWash.Factory
{
    /// <summary>Moves the camera between the overhead factory view and the three stations. Disables brushing outside Hand.</summary>
    public class AreaView : MonoBehaviour
    {
        [SerializeField] Camera view;
        [SerializeField, Tooltip("One pose per Area, in enum order: Overview, Hand, Collector, Washer.")] Transform[] poses;
        [SerializeField] CleaningBrush brush;
        [SerializeField] float duration = 0.8f;

        public Area Current { get; private set; } = Area.Overview;
        public bool IsMoving { get; private set; }

        public event Action<Area> Changed;

        void Start()
        {
            Transform pose = poses[(int)Area.Overview];
            view.transform.SetPositionAndRotation(pose.position, pose.rotation);
            UpdateBrush();
            Changed?.Invoke(Current);
        }

        public void ZoomTo(Area area)
        {
            if (IsMoving || area == Current) return;
            StartCoroutine(Zoom(area));
        }

        public void Back() => ZoomTo(Area.Overview);

        IEnumerator Zoom(Area area)
        {
            IsMoving = true;
            UpdateBrush();

            Transform cam = view.transform;
            Vector3 fromPosition = cam.position;
            Quaternion fromRotation = cam.rotation;
            Transform pose = poses[(int)area];
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float t = time / duration;
                float eased = t * t * (3f - 2f * t);
                cam.SetPositionAndRotation(Vector3.Lerp(fromPosition, pose.position, eased), Quaternion.Slerp(fromRotation, pose.rotation, eased));
                yield return null;
            }
            cam.SetPositionAndRotation(pose.position, pose.rotation);

            Current = area;
            IsMoving = false;
            UpdateBrush();
            Changed?.Invoke(Current);
        }

        void UpdateBrush()
        {
            if (brush != null) brush.enabled = Current == Area.Hand && !IsMoving;
        }
    }
}
