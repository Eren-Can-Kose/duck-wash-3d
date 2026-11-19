using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DuckWash.UI
{
    /// <summary>
    /// Tints a Graphic with an evenly spaced multi-stop gradient across its rect (left→right or
    /// top→bottom). The mesh is split at each inner stop so 3+ stop gradients stay exact on sliced sprites.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class UiGradient : BaseMeshEffect
    {
        public enum Direction { Horizontal, Vertical }

        [SerializeField] Direction direction = Direction.Vertical;
        [SerializeField, Tooltip("Evenly spaced stops: left→right or top→bottom.")] Color[] colors = { Color.white, Color.black };

        static readonly List<UIVertex> Stream = new List<UIVertex>();
        static readonly List<UIVertex> Result = new List<UIVertex>();
        static readonly List<UIVertex> Poly = new List<UIVertex>();
        static readonly List<UIVertex> Clipped = new List<UIVertex>();

        public void Set(Direction newDirection, params Color[] stops)
        {
            direction = newDirection;
            colors = stops;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || colors == null || colors.Length == 0 || vh.currentVertCount == 0) return;

            Rect rect = graphic.rectTransform.rect;
            bool horizontal = direction == Direction.Horizontal;
            float length = horizontal ? rect.width : rect.height;
            if (length <= 0f) return;

            Stream.Clear();
            vh.GetUIVertexStream(Stream);
            Result.Clear();

            for (int i = 0; i + 2 < Stream.Count; i += 3)
            {
                // Cut the triangle into slabs between consecutive stops, then fan each slab.
                for (int s = 0; s < Mathf.Max(1, colors.Length - 1); s++)
                {
                    Poly.Clear();
                    Poly.Add(Stream[i]); Poly.Add(Stream[i + 1]); Poly.Add(Stream[i + 2]);
                    if (colors.Length > 2)
                    {
                        float lo = s / (float)(colors.Length - 1), hi = (s + 1) / (float)(colors.Length - 1);
                        if (s > 0) Clip(rect, horizontal, lo, true);
                        if (s < colors.Length - 2) Clip(rect, horizontal, hi, false);
                    }
                    for (int k = 1; k + 1 < Poly.Count; k++)
                    {
                        Result.Add(Tint(Poly[0], rect, horizontal));
                        Result.Add(Tint(Poly[k], rect, horizontal));
                        Result.Add(Tint(Poly[k + 1], rect, horizontal));
                    }
                }
            }

            vh.Clear();
            vh.AddUIVertexTriangleStream(Result);
        }

        static float Param(Vector3 position, Rect rect, bool horizontal)
        {
            return horizontal ? (position.x - rect.xMin) / rect.width : (rect.yMax - position.y) / rect.height;
        }

        /// <summary>Sutherland–Hodgman clip of Poly against t ≥ cut (keepAbove) or t ≤ cut.</summary>
        static void Clip(Rect rect, bool horizontal, float cut, bool keepAbove)
        {
            Clipped.Clear();
            for (int i = 0; i < Poly.Count; i++)
            {
                UIVertex a = Poly[i], b = Poly[(i + 1) % Poly.Count];
                float ta = Param(a.position, rect, horizontal) - cut, tb = Param(b.position, rect, horizontal) - cut;
                bool aIn = keepAbove ? ta >= 0f : ta <= 0f;
                bool bIn = keepAbove ? tb >= 0f : tb <= 0f;
                if (aIn) Clipped.Add(a);
                if (aIn != bIn) Clipped.Add(Lerp(a, b, ta / (ta - tb)));
            }
            Poly.Clear();
            Poly.AddRange(Clipped);
        }

        static UIVertex Lerp(UIVertex a, UIVertex b, float t)
        {
            UIVertex v = a;
            v.position = Vector3.Lerp(a.position, b.position, t);
            v.normal = Vector3.Lerp(a.normal, b.normal, t);
            v.tangent = Vector4.Lerp(a.tangent, b.tangent, t);
            v.color = Color32.Lerp(a.color, b.color, t);
            v.uv0 = Vector4.Lerp(a.uv0, b.uv0, t);
            v.uv1 = Vector4.Lerp(a.uv1, b.uv1, t);
            return v;
        }

        UIVertex Tint(UIVertex v, Rect rect, bool horizontal)
        {
            v.color = (Color)v.color * Evaluate(Mathf.Clamp01(Param(v.position, rect, horizontal)));
            return v;
        }

        Color Evaluate(float t)
        {
            if (colors.Length == 1) return colors[0];
            float scaled = t * (colors.Length - 1);
            int index = Mathf.Min(Mathf.FloorToInt(scaled), colors.Length - 2);
            return Color.Lerp(colors[index], colors[index + 1], scaled - index);
        }
    }
}
