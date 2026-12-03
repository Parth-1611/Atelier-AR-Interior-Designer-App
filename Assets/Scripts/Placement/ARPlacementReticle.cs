using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARInteriorDesigner
{
    /// <summary>
    /// Displays an architectural placement reticle + real-world furniture footprint
    /// outline on the detected AR floor surface.
    /// </summary>
    public class ARPlacementReticle : MonoBehaviour
    {
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Renderer centerDiscRenderer;
        [SerializeField] private LineRenderer footprintLine;
        [SerializeField] private LineRenderer frontArrowLine;

        public bool HasValidTarget { get; private set; }
        public Pose CurrentPose { get; private set; }
        public ARPlane CurrentPlane { get; private set; }

        private Vector2 _footprintSize = new Vector2(1.2f, 0.8f);
        private bool _isEnabledForPlacement = true;
        private MaterialPropertyBlock _propBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            UpdateFootprintGeometry();
            SetVisualActive(false);
        }

        public void SetPlacementActive(bool active)
        {
            _isEnabledForPlacement = active;
            if (!active)
            {
                HasValidTarget = false;
                SetVisualActive(false);
            }
        }

        public void SetFootprintSize(Vector2 widthDepthMeters)
        {
            _footprintSize = new Vector2(
                Mathf.Clamp(widthDepthMeters.x, 0.25f, 4.0f),
                Mathf.Clamp(widthDepthMeters.y, 0.25f, 4.0f));
            UpdateFootprintGeometry();
        }

        public void UpdateTarget(bool valid, Pose pose, ARPlane plane, Color accentColor)
        {
            HasValidTarget = valid && _isEnabledForPlacement;
            CurrentPose = pose;
            CurrentPlane = plane;

            if (!HasValidTarget)
            {
                SetVisualActive(false);
                return;
            }

            SetVisualActive(true);

            // Smooth reticle motion
            transform.position = Vector3.Lerp(transform.position, pose.position + Vector3.up * 0.004f, Time.deltaTime * 22f);
            transform.rotation = Quaternion.Slerp(transform.rotation, pose.rotation, Time.deltaTime * 22f);

            if (centerDiscRenderer != null)
            {
                centerDiscRenderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(BaseColorId, accentColor);
                centerDiscRenderer.SetPropertyBlock(_propBlock);
            }

            // Subtle breathing pulse on center reticle
            if (visualRoot != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.03f;
                visualRoot.transform.localScale = new Vector3(pulse, 1f, pulse);
            }
        }

        private void SetVisualActive(bool active)
        {
            if (visualRoot != null && visualRoot.activeSelf != active)
                visualRoot.SetActive(active);
            if (footprintLine != null)
                footprintLine.enabled = active;
            if (frontArrowLine != null)
                frontArrowLine.enabled = active;
        }

        private void UpdateFootprintGeometry()
        {
            if (footprintLine != null)
            {
                float hw = _footprintSize.x * 0.5f;
                float hd = _footprintSize.y * 0.5f;
                float c = Mathf.Min(0.08f, Mathf.Min(hw, hd) * 0.3f); // Subtle chamfered corners

                Vector3[] pts = new Vector3[]
                {
                    new Vector3(-hw + c, 0.003f, -hd),
                    new Vector3( hw - c, 0.003f, -hd),
                    new Vector3( hw,     0.003f, -hd + c),
                    new Vector3( hw,     0.003f,  hd - c),
                    new Vector3( hw - c, 0.003f,  hd),
                    new Vector3(-hw + c, 0.003f,  hd),
                    new Vector3(-hw,     0.003f,  hd - c),
                    new Vector3(-hw,     0.003f, -hd + c)
                };
                footprintLine.useWorldSpace = false;
                footprintLine.loop = true;
                footprintLine.positionCount = pts.Length;
                footprintLine.SetPositions(pts);
            }

            if (frontArrowLine != null)
            {
                float hd = _footprintSize.y * 0.5f;
                Vector3[] arrowPts = new Vector3[]
                {
                    new Vector3(-0.07f, 0.004f, hd + 0.03f),
                    new Vector3( 0.00f, 0.004f, hd + 0.10f),
                    new Vector3( 0.07f, 0.004f, hd + 0.03f)
                };
                frontArrowLine.useWorldSpace = false;
                frontArrowLine.loop = false;
                frontArrowLine.positionCount = arrowPts.Length;
                frontArrowLine.SetPositions(arrowPts);
            }
        }
    }
}
