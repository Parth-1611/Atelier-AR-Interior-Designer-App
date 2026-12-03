using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARInteriorDesigner
{
    /// <summary>
    /// Visualizes detected horizontal upward-facing AR floor planes with a subtle
    /// architectural dot-grid fill and soft boundary outline.
    /// </summary>
    [RequireComponent(typeof(ARPlane))]
    [RequireComponent(typeof(MeshRenderer))]
    public class ARFloorPlaneVisualizer : MonoBehaviour
    {
        public static bool ShowFloorGrid { get; private set; } = true;
        public static event Action<bool> OnGridVisibilityChanged;

        [SerializeField] private LineRenderer boundaryLine;

        private ARPlane _arPlane;
        private MeshRenderer _meshRenderer;
        private MeshCollider _meshCollider;

        public static void SetFloorGridVisible(bool visible)
        {
            ShowFloorGrid = visible;
            OnGridVisibilityChanged?.Invoke(visible);
        }

        private void Awake()
        {
            _arPlane = GetComponent<ARPlane>();
            _meshRenderer = GetComponent<MeshRenderer>();
            _meshCollider = GetComponent<MeshCollider>();

            if (boundaryLine == null)
            {
                boundaryLine = GetComponent<LineRenderer>();
            }
        }

        private void OnEnable()
        {
            _arPlane.boundaryChanged += OnBoundaryChanged;
            OnGridVisibilityChanged += HandleGridVisibilityChanged;
            RefreshVisibility();
        }

        private void OnDisable()
        {
            _arPlane.boundaryChanged -= OnBoundaryChanged;
            OnGridVisibilityChanged -= HandleGridVisibilityChanged;
        }

        private void HandleGridVisibilityChanged(bool visible)
        {
            RefreshVisibility();
        }

        private void OnBoundaryChanged(ARPlaneBoundaryChangedEventArgs args)
        {
            UpdateBoundaryLine();
            RefreshVisibility();
        }

        private void RefreshVisibility()
        {
            bool isHorizontalFloor = _arPlane != null && _arPlane.alignment == PlaneAlignment.HorizontalUp;
            bool isTracked = _arPlane != null && _arPlane.trackingState != TrackingState.None;

            if (_meshCollider != null)
            {
                _meshCollider.enabled = isHorizontalFloor && isTracked;
            }

            bool renderVisuals = ShowFloorGrid && isHorizontalFloor && isTracked;
            if (_meshRenderer != null)
            {
                _meshRenderer.enabled = renderVisuals;
            }
            if (boundaryLine != null)
            {
                boundaryLine.enabled = renderVisuals;
            }
        }

        private void UpdateBoundaryLine()
        {
            if (boundaryLine == null || _arPlane == null)
                return;

            var boundary = _arPlane.boundary;
            if (!boundary.IsCreated || boundary.Length < 3)
            {
                boundaryLine.positionCount = 0;
                return;
            }

            boundaryLine.useWorldSpace = false;
            boundaryLine.loop = true;
            boundaryLine.positionCount = boundary.Length;

            for (int i = 0; i < boundary.Length; i++)
            {
                Vector2 pt = boundary[i];
                boundaryLine.SetPosition(i, new Vector3(pt.x, 0.002f, pt.y));
            }
        }
    }
}
