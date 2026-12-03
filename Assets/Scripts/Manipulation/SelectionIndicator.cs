using UnityEngine;

namespace ARInteriorDesigner
{
    /// <summary>
    /// Architectural floor selection indicator (glowing rounded footprint border + corner ticks)
    /// displayed around the currently selected furniture piece.
    /// </summary>
    public class SelectionIndicator : MonoBehaviour
    {
        [SerializeField] private LineRenderer outlineRenderer;
        [SerializeField] private LineRenderer innerRingRenderer;

        private float _width = 1f;
        private float _depth = 1f;
        private bool _visible;
        private bool _isDragging;

        private static readonly Color SelectedColor = new Color(0.22f, 0.74f, 0.97f, 0.95f);
        private static readonly Color DraggingColor = new Color(0.06f, 0.73f, 0.51f, 0.98f);

        public void Configure(float widthMeters, float depthMeters)
        {
            _width = Mathf.Max(0.3f, widthMeters) + 0.10f;
            _depth = Mathf.Max(0.3f, depthMeters) + 0.10f;
            RebuildGeometry();
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            gameObject.SetActive(visible);
        }

        public void SetDragging(bool dragging)
        {
            _isDragging = dragging;
            Color c = dragging ? DraggingColor : SelectedColor;
            if (outlineRenderer != null)
            {
                outlineRenderer.startColor = c;
                outlineRenderer.endColor = c;
            }
            if (innerRingRenderer != null)
            {
                innerRingRenderer.startColor = c;
                innerRingRenderer.endColor = c;
            }
        }

        private void Update()
        {
            if (!_visible) return;
            float scalePulse = _isDragging ? 1.03f : 1f + Mathf.Sin(Time.time * 3.5f) * 0.015f;
            transform.localScale = new Vector3(scalePulse, 1f, scalePulse);
        }

        private void RebuildGeometry()
        {
            if (outlineRenderer != null)
            {
                float hw = _width * 0.5f;
                float hd = _depth * 0.5f;
                float c = Mathf.Min(0.08f, Mathf.Min(hw, hd) * 0.25f);

                Vector3[] pts = new Vector3[]
                {
                    new Vector3(-hw + c, 0f, -hd),
                    new Vector3( hw - c, 0f, -hd),
                    new Vector3( hw,     0f, -hd + c),
                    new Vector3( hw,     0f,  hd - c),
                    new Vector3( hw - c, 0f,  hd),
                    new Vector3(-hw + c, 0f,  hd),
                    new Vector3(-hw,     0f,  hd - c),
                    new Vector3(-hw,     0f, -hd + c)
                };

                outlineRenderer.useWorldSpace = false;
                outlineRenderer.loop = true;
                outlineRenderer.positionCount = pts.Length;
                outlineRenderer.SetPositions(pts);
            }

            if (innerRingRenderer != null)
            {
                const int segments = 32;
                float radius = Mathf.Min(_width, _depth) * 0.28f;
                innerRingRenderer.useWorldSpace = false;
                innerRingRenderer.loop = true;
                innerRingRenderer.positionCount = segments;

                for (int i = 0; i < segments; i++)
                {
                    float angle = (i / (float)segments) * Mathf.PI * 2f;
                    innerRingRenderer.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0.001f, Mathf.Sin(angle) * radius));
                }
            }
        }
    }
}
