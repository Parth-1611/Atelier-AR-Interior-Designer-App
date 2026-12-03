using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARInteriorDesigner
{
    /// <summary>
    /// Represents a placed 3D furniture instance in the AR room, tracking its
    /// anchor, scale, rotation, selection visual, and drag elevation feedback.
    /// </summary>
    public class PlacedFurnitureItem : MonoBehaviour
    {
        public const float MinScale = 0.40f;
        public const float MaxScale = 2.50f;
        private const float DragLiftMeters = 0.018f;

        [SerializeField] private SelectionIndicator selectionIndicator;

        public FurnitureCatalogItem CatalogItem { get; private set; }
        public ARAnchor Anchor { get; private set; }
        public float BaseFloorY { get; private set; }
        public float CurrentScaleFactor { get; private set; } = 1f;
        public float CurrentYawDegrees { get; private set; }
        public bool IsSelected { get; private set; }
        public bool IsDragging { get; private set; }

        private Vector3 _baseFootprint = new Vector3(1f, 1f, 1f);
        private Coroutine _spawnAnimCoroutine;
        private ARAnchorManager _anchorManager;

        public void Initialize(
            FurnitureCatalogItem item,
            float floorY,
            float initialYawDegrees,
            ARAnchor anchor,
            ARAnchorManager anchorManager,
            SelectionIndicator indicatorPrefab = null)
        {
            CatalogItem = item;
            BaseFloorY = floorY;
            CurrentScaleFactor = 1f;
            CurrentYawDegrees = NormalizeAngle(initialYawDegrees);
            Anchor = anchor;
            _anchorManager = anchorManager;

            if (item != null)
            {
                _baseFootprint = item.dimensionsMeters;
            }

            if (selectionIndicator == null && indicatorPrefab != null)
            {
                selectionIndicator = Instantiate(indicatorPrefab, transform);
                selectionIndicator.transform.localPosition = new Vector3(0f, 0.004f, 0f);
                selectionIndicator.transform.localRotation = Quaternion.identity;
            }

            if (selectionIndicator != null)
            {
                selectionIndicator.Configure(_baseFootprint.x, _baseFootprint.y);
                selectionIndicator.SetVisible(false);
            }

            ApplyTransform();
            PlaySpawnAnimation();
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (selectionIndicator != null)
            {
                selectionIndicator.SetVisible(selected);
            }
        }

        public void SetDraggingState(bool dragging)
        {
            if (IsDragging == dragging)
                return;

            IsDragging = dragging;
            Vector3 pos = transform.position;
            pos.y = BaseFloorY + (dragging ? DragLiftMeters : 0f);
            transform.position = pos;

            if (selectionIndicator != null)
            {
                selectionIndicator.SetDragging(dragging);
            }
        }

        public void MoveWorldPosition(Vector3 floorPosition)
        {
            BaseFloorY = floorPosition.y;
            float lift = IsDragging ? DragLiftMeters : 0f;
            transform.position = new Vector3(floorPosition.x, floorPosition.y + lift, floorPosition.z);
        }

        public void SetYaw(float yawDegrees)
        {
            CurrentYawDegrees = NormalizeAngle(yawDegrees);
            transform.rotation = Quaternion.Euler(0f, CurrentYawDegrees, 0f);
        }

        public void RotateBy(float deltaDegrees)
        {
            SetYaw(CurrentYawDegrees + deltaDegrees);
        }

        public void SetUniformScale(float scaleFactor)
        {
            CurrentScaleFactor = Mathf.Clamp(scaleFactor, MinScale, MaxScale);
            if (_spawnAnimCoroutine != null)
            {
                StopCoroutine(_spawnAnimCoroutine);
                _spawnAnimCoroutine = null;
            }
            transform.localScale = Vector3.one * CurrentScaleFactor;
        }

        public void DetachAndDestroyAnchor()
        {
            if (Anchor == null)
                return;

            var oldAnchor = Anchor;
            Anchor = null;
            transform.SetParent(null, true);

            if (_anchorManager != null && _anchorManager.subsystem != null)
            {
                _anchorManager.TryRemoveAnchor(oldAnchor);
            }
            if (oldAnchor != null && oldAnchor.gameObject != null)
            {
                Destroy(oldAnchor.gameObject);
            }
        }

        public void AttachToAnchor(ARAnchor newAnchor)
        {
            if (newAnchor == null)
                return;

            Anchor = newAnchor;
            transform.SetParent(newAnchor.transform, true);
            transform.localPosition = new Vector3(0f, IsDragging ? DragLiftMeters : 0f, 0f);
            transform.localRotation = Quaternion.Euler(0f, CurrentYawDegrees, 0f);
            transform.localScale = Vector3.one * CurrentScaleFactor;
        }

        public string GetFormattedDimensions()
        {
            if (CatalogItem == null)
                return string.Empty;
            return CatalogItem.FormatDimensionsCm(CurrentScaleFactor);
        }

        public void PlaySpawnAnimation()
        {
            if (_spawnAnimCoroutine != null)
            {
                StopCoroutine(_spawnAnimCoroutine);
            }
            _spawnAnimCoroutine = StartCoroutine(AnimateSpawnScale());
        }

        private IEnumerator AnimateSpawnScale()
        {
            const float duration = 0.24f;
            float elapsed = 0f;
            float target = CurrentScaleFactor;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Smooth overshoot ease-out curve
                float s = Mathf.Sin(t * Mathf.PI * 0.5f);
                float overshoot = 1f + Mathf.Sin(t * Mathf.PI) * 0.08f;
                transform.localScale = Vector3.one * (target * Mathf.Lerp(0.72f, 1f, s) * overshoot);
                yield return null;
            }

            transform.localScale = Vector3.one * target;
            _spawnAnimCoroutine = null;
        }

        private void ApplyTransform()
        {
            transform.rotation = Quaternion.Euler(0f, CurrentYawDegrees, 0f);
            transform.localScale = Vector3.one * CurrentScaleFactor;
        }

        private static float NormalizeAngle(float angle)
        {
            angle %= 360f;
            if (angle < 0f) angle += 360f;
            return angle;
        }

        private void OnDestroy()
        {
            if (Anchor != null && _anchorManager != null && _anchorManager.subsystem != null)
            {
                _anchorManager.TryRemoveAnchor(Anchor);
            }
            if (Anchor != null && Anchor.gameObject != null)
            {
                Destroy(Anchor.gameObject);
            }
        }
    }
}
