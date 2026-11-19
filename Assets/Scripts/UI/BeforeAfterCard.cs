using System.Collections;
using DuckWash.Cleaning;
using DuckWash.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// "Önce / Sonra" card: the game camera is rendered into small textures when a duck lands (dirty)
    /// and when it is finished (clean); both crops around the duck are shown side by side for a moment.
    /// The HUD is an overlay canvas, so it never appears in the snapshots.
    /// </summary>
    public class BeforeAfterCard : MonoBehaviour
    {
        const int SnapshotWidth = 360;
        const float CropWidth = 0.7f;

        [SerializeField] WashStation station;
        [SerializeField] Camera snapshotCamera;
        [SerializeField] CanvasGroup card;
        [SerializeField] RawImage beforeImage;
        [SerializeField] RawImage afterImage;
        [SerializeField] float showDuration = 1.8f;

        RenderTexture before, after;
        Coroutine showRoutine;

        void Awake()
        {
            if (snapshotCamera == null) snapshotCamera = Camera.main;
            card.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            station.DuckArrived += OnDuckArrived;
            station.DuckCleaned += OnDuckCleaned;
        }

        void OnDisable()
        {
            station.DuckArrived -= OnDuckArrived;
            station.DuckCleaned -= OnDuckCleaned;
        }

        void OnDestroy()
        {
            if (before != null) before.Release();
            if (after != null) after.Release();
        }

        void OnDuckArrived(DuckType type) => Snapshot(ref before, beforeImage);

        void OnDuckCleaned(CleanableSurface duck, int coins)
        {
            if (showRoutine != null) StopCoroutine(showRoutine);
            showRoutine = StartCoroutine(Show());
        }

        IEnumerator Show()
        {
            yield return null; // the clean mask is uploaded in LateUpdate
            Snapshot(ref after, afterImage);
            card.gameObject.SetActive(true);
            var rect = (RectTransform)card.transform;
            for (float time = 0f; time < showDuration; time += Time.deltaTime)
            {
                float t = time / showDuration;
                rect.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(time / 0.2f));
                card.alpha = t < 0.8f ? Mathf.Clamp01(time / 0.15f) : 1f - (t - 0.8f) / 0.2f;
                yield return null;
            }
            card.gameObject.SetActive(false);
            showRoutine = null;
        }

        /// <summary>Renders the camera into <paramref name="texture"/> and crops the image around the current duck.</summary>
        void Snapshot(ref RenderTexture texture, RawImage image)
        {
            if (station.CurrentDuck == null) return;
            float aspect = (float)Screen.height / Mathf.Max(1, Screen.width);
            int height = Mathf.RoundToInt(SnapshotWidth * aspect);
            if (texture == null || texture.height != height)
            {
                if (texture != null) texture.Release();
                texture = new RenderTexture(SnapshotWidth, height, 16) { name = "BeforeAfterSnapshot" };
            }

            RenderTexture previous = snapshotCamera.targetTexture;
            snapshotCamera.targetTexture = texture;
            snapshotCamera.Render();
            snapshotCamera.targetTexture = previous;

            Vector3 viewport = snapshotCamera.WorldToViewportPoint(station.CurrentDuck.transform.position);
            float cropHeight = CropWidth / aspect;
            image.texture = texture;
            image.uvRect = new Rect(viewport.x - CropWidth * 0.5f, viewport.y - cropHeight * 0.45f, CropWidth, cropHeight);
        }
    }
}
