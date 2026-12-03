using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARInteriorDesigner
{
    /// <summary>
    /// Handles Feature 1: AR floor detection tracking, reticle updates, catalog item selection,
    /// raycasting against detected horizontal planes, ARAnchor attachment, and furniture placement.
    /// </summary>
    public class ARFloorPlacementController : MonoBehaviour
    {
        [Header("AR References")]
        [SerializeField] private Camera arCamera;
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARAnchorManager anchorManager;
        [SerializeField] private ARPlacementReticle placementReticle;

        [Header("Catalog & Selection Visual")]
        [SerializeField] private FurnitureCatalog catalog;
        [SerializeField] private SelectionIndicator selectionIndicatorPrefab;

        public event Action<bool> OnFloorDetectedChanged;
        public event Action<FurnitureCatalogItem> OnActiveCatalogItemChanged;
        public event Action<PlacedFurnitureItem> OnFurniturePlaced;
        public event Action<int> OnPlacedCountChanged;

        public FurnitureCatalog Catalog => catalog;
        public FurnitureCatalogItem ActiveCatalogItem { get; private set; }
        public bool HasDetectedFloor { get; private set; }
        public IReadOnlyList<PlacedFurnitureItem> PlacedItems => _placedItems;
        public bool IsPlacementModeActive { get; private set; } = true;

        private readonly List<ARRaycastHit> _raycastHits = new List<ARRaycastHit>();
        private readonly List<PlacedFurnitureItem> _placedItems = new List<PlacedFurnitureItem>();
        private static readonly Color ValidAccent = new Color(0.06f, 0.73f, 0.51f, 0.95f);

        private void Awake()
        {
            if (arCamera == null)
                arCamera = Camera.main;

            if (planeManager != null)
                planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        }

        private void OnEnable()
        {
            if (planeManager != null)
                planeManager.trackablesChanged.AddListener(OnPlanesChanged);
        }

        private void OnDisable()
        {
            if (planeManager != null)
                planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
        }

        private void Start()
        {
            if (catalog != null && catalog.items != null && catalog.items.Count > 0)
            {
                SelectCatalogItem(catalog.items[0]);
            }

            EvaluateFloorDetection();
        }

        private void Update()
        {
            if (!IsPlacementModeActive || ActiveCatalogItem == null || placementReticle == null)
                return;

            Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (TryRaycastFloor(screenCenter, out Pose hitPose, out ARPlane hitPlane))
            {
                float yaw = ComputeFacingCameraYaw(hitPose.position);
                Pose orientedPose = new Pose(hitPose.position, Quaternion.Euler(0f, yaw, 0f));
                placementReticle.UpdateTarget(true, orientedPose, hitPlane, ValidAccent);
            }
            else
            {
                placementReticle.UpdateTarget(false, default, null, ValidAccent);
            }
        }

        public void SelectCatalogItem(FurnitureCatalogItem item)
        {
            ActiveCatalogItem = item;
            if (placementReticle != null && item != null)
            {
                placementReticle.SetFootprintSize(new Vector2(item.dimensionsMeters.x, item.dimensionsMeters.y));
            }
            OnActiveCatalogItemChanged?.Invoke(item);
        }

        public void SetPlacementModeActive(bool active)
        {
            IsPlacementModeActive = active;
            if (placementReticle != null)
            {
                placementReticle.SetPlacementActive(active);
            }
        }

        public PlacedFurnitureItem PlaceAtReticle()
        {
            if (placementReticle == null || !placementReticle.HasValidTarget)
                return null;

            return PlaceItemAtPose(ActiveCatalogItem, placementReticle.CurrentPose, placementReticle.CurrentPlane);
        }

        public PlacedFurnitureItem TryPlaceAtScreenPosition(Vector2 screenPosition)
        {
            if (ActiveCatalogItem == null)
                return null;

            if (!TryRaycastFloor(screenPosition, out Pose hitPose, out ARPlane hitPlane))
                return null;

            float yaw = ComputeFacingCameraYaw(hitPose.position);
            Pose orientedPose = new Pose(hitPose.position, Quaternion.Euler(0f, yaw, 0f));
            return PlaceItemAtPose(ActiveCatalogItem, orientedPose, hitPlane);
        }

        public PlacedFurnitureItem PlaceItemAtPose(FurnitureCatalogItem item, Pose worldPose, ARPlane plane, float scaleFactor = 1f)
        {
            if (item == null || item.prefab == null)
                return null;

            ARAnchor anchor = CreateAnchorForPose(worldPose, plane);
            Transform parent = anchor != null ? anchor.transform : null;

            GameObject instance = Instantiate(item.prefab, worldPose.position, worldPose.rotation, parent);
            instance.name = $"{item.displayName}_{_placedItems.Count + 1}";

            var placed = instance.GetComponent<PlacedFurnitureItem>();
            if (placed == null)
                placed = instance.AddComponent<PlacedFurnitureItem>();

            float yaw = worldPose.rotation.eulerAngles.y;
            placed.Initialize(item, worldPose.position.y, yaw, anchor, anchorManager, selectionIndicatorPrefab);
            if (!Mathf.Approximately(scaleFactor, 1f))
            {
                placed.SetUniformScale(scaleFactor);
            }

            _placedItems.Add(placed);
            OnPlacedCountChanged?.Invoke(_placedItems.Count);
            OnFurniturePlaced?.Invoke(placed);
            return placed;
        }

        public bool TryRaycastFloor(Vector2 screenPosition, out Pose hitPose, out ARPlane hitPlane)
        {
            hitPose = default;
            hitPlane = null;

            if (raycastManager != null && raycastManager.Raycast(screenPosition, _raycastHits, TrackableType.PlaneWithinPolygon))
            {
                for (int i = 0; i < _raycastHits.Count; i++)
                {
                    var hit = _raycastHits[i];
                    ARPlane plane = planeManager != null ? planeManager.GetPlane(hit.trackableId) : null;
                    if (plane != null && plane.alignment != PlaneAlignment.HorizontalUp)
                        continue;

                    hitPose = hit.pose;
                    hitPlane = plane;
                    if (!HasDetectedFloor)
                    {
                        HasDetectedFloor = true;
                        OnFloorDetectedChanged?.Invoke(true);
                    }
                    return true;
                }
            }

#if UNITY_EDITOR
            // Virtual floor plane at y = 0 for fast testing inside Unity Editor Play Mode
            if (arCamera != null)
            {
                Ray ray = arCamera.ScreenPointToRay(screenPosition);
                Plane virtualFloor = new Plane(Vector3.up, Vector3.zero);
                if (virtualFloor.Raycast(ray, out float distance) && distance > 0.25f && distance < 20f)
                {
                    hitPose = new Pose(ray.GetPoint(distance), Quaternion.identity);
                    if (!HasDetectedFloor)
                    {
                        HasDetectedFloor = true;
                        OnFloorDetectedChanged?.Invoke(true);
                    }
                    return true;
                }
            }
#endif
            return false;
        }

        public ARAnchor CreateAnchorForPose(Pose worldPose, ARPlane plane)
        {
            if (anchorManager == null || !anchorManager.enabled || anchorManager.subsystem == null)
                return null;

            if (plane != null)
            {
                return anchorManager.AttachAnchor(plane, worldPose);
            }

            // Fallback: find closest horizontal plane if raycast hit without direct plane ref
            if (planeManager != null)
            {
                ARPlane closest = null;
                float bestDist = float.MaxValue;
                foreach (var p in planeManager.trackables)
                {
                    if (p.alignment != PlaneAlignment.HorizontalUp) continue;
                    float d = Mathf.Abs(p.transform.position.y - worldPose.position.y);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        closest = p;
                    }
                }
                if (closest != null && bestDist < 0.25f)
                    return anchorManager.AttachAnchor(closest, worldPose);
            }

            return null;
        }

        public void RemovePlacedItem(PlacedFurnitureItem item)
        {
            if (item == null) return;
            _placedItems.Remove(item);
            item.DetachAndDestroyAnchor();
            Destroy(item.gameObject);
            OnPlacedCountChanged?.Invoke(_placedItems.Count);
        }

        public void ClearAllPlacedItems()
        {
            for (int i = _placedItems.Count - 1; i >= 0; i--)
            {
                var item = _placedItems[i];
                if (item != null)
                {
                    item.DetachAndDestroyAnchor();
                    Destroy(item.gameObject);
                }
            }
            _placedItems.Clear();
            OnPlacedCountChanged?.Invoke(0);
        }

        public float ComputeFacingCameraYaw(Vector3 worldPos)
        {
            if (arCamera == null) return 0f;
            Vector3 toCam = arCamera.transform.position - worldPos;
            toCam.y = 0f;
            if (toCam.sqrMagnitude < 0.001f) return 0f;
            return Quaternion.LookRotation(toCam.normalized, Vector3.up).eulerAngles.y;
        }

        private void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
        {
            EvaluateFloorDetection();
        }

        private void EvaluateFloorDetection()
        {
#if UNITY_EDITOR
            if (!HasDetectedFloor)
            {
                HasDetectedFloor = true;
                OnFloorDetectedChanged?.Invoke(true);
            }
#else
            bool found = false;
            if (planeManager != null)
            {
                foreach (var plane in planeManager.trackables)
                {
                    if (plane.alignment == PlaneAlignment.HorizontalUp && plane.trackingState != TrackingState.None)
                    {
                        found = true;
                        break;
                    }
                }
            }

            if (found != HasDetectedFloor)
            {
                HasDetectedFloor = found;
                OnFloorDetectedChanged?.Invoke(found);
            }
#endif
        }
    }
}
