using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ARInteriorDesigner
{
    /// <summary>
    /// Handles Feature 2: Touch-based selection, 1-finger drag movement across the AR floor,
    /// 2-finger twist rotation, 2-finger pinch scaling, precision UI transform controls,
    /// repositioning, duplication, and deletion of placed 3D furniture.
    /// </summary>
    public class FurnitureManipulationController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Camera arCamera;
        [SerializeField] private ARFloorPlacementController placementController;

        [Header("Touch Tuning")]
        [SerializeField] private float tapMaxDuration = 0.28f;
        [SerializeField] private float tapMaxMovePixels = 22f;
        [SerializeField] private float rotationSnapStep = 15f;

        public event Action<PlacedFurnitureItem> OnSelectionChanged;
        public event Action<PlacedFurnitureItem> OnSelectedTransformUpdated;
        public event Action<bool> OnRepositionModeChanged;

        public PlacedFurnitureItem SelectedItem { get; private set; }
        public bool IsAngleSnapEnabled { get; private set; }
        public bool IsRepositionMode { get; private set; }

        // Single-finger gesture tracking
        private bool _isTrackingSingleTouch;
        private bool _isDraggingSelected;
        private Vector2 _touchStartPos;
        private float _touchStartTime;
        private Vector3 _dragFloorOffset;
        private ARPlane _lastDragPlane;

        // Two-finger gesture tracking
        private bool _isTwoFingerActive;
        private float _initialPinchDistance;
        private float _initialItemScale;
        private float _prevTwistAngle;
        private float _unsnappedYaw;

        private void Awake()
        {
            if (arCamera == null)
                arCamera = Camera.main;
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            var touches = Touch.activeTouches;
            int count = touches.Count;

            if (count >= 2 && SelectedItem != null)
            {
                HandleTwoFingerManipulation(touches[0], touches[1]);
                return;
            }

            if (_isTwoFingerActive && count < 2)
            {
                _isTwoFingerActive = false;
                _isTrackingSingleTouch = false;
            }

            if (count == 1)
            {
                HandleSingleTouch(touches[0]);
                return;
            }

            if (_isDraggingSelected)
            {
                FinishDragging();
            }
            _isTrackingSingleTouch = false;

#if UNITY_EDITOR
            HandleEditorMouseFallback();
#endif
        }

        public void SelectItem(PlacedFurnitureItem item)
        {
            if (SelectedItem == item)
                return;

            if (SelectedItem != null)
            {
                if (_isDraggingSelected) FinishDragging();
                SelectedItem.SetSelected(false);
            }

            SelectedItem = item;
            IsRepositionMode = false;
            OnRepositionModeChanged?.Invoke(false);

            if (SelectedItem != null)
            {
                SelectedItem.SetSelected(true);
                _unsnappedYaw = SelectedItem.CurrentYawDegrees;
                if (placementController != null)
                    placementController.SetPlacementModeActive(false);
            }
            else
            {
                if (placementController != null)
                    placementController.SetPlacementModeActive(true);
            }

            OnSelectionChanged?.Invoke(SelectedItem);
        }

        public void Deselect()
        {
            SelectItem(null);
        }

        public void SetAngleSnap(bool enabled)
        {
            IsAngleSnapEnabled = enabled;
            if (enabled && SelectedItem != null)
            {
                float snapped = Mathf.Round(SelectedItem.CurrentYawDegrees / rotationSnapStep) * rotationSnapStep;
                SelectedItem.SetYaw(snapped);
                _unsnappedYaw = snapped;
                OnSelectedTransformUpdated?.Invoke(SelectedItem);
            }
        }

        public void ToggleRepositionMode()
        {
            if (SelectedItem == null) return;
            IsRepositionMode = !IsRepositionMode;
            OnRepositionModeChanged?.Invoke(IsRepositionMode);
        }

        public void SetSelectedRotation(float degrees)
        {
            if (SelectedItem == null) return;
            float target = IsAngleSnapEnabled ? Mathf.Round(degrees / rotationSnapStep) * rotationSnapStep : degrees;
            _unsnappedYaw = target;
            SelectedItem.SetYaw(target);
            OnSelectedTransformUpdated?.Invoke(SelectedItem);
        }

        public void RotateSelectedBy(float deltaDegrees)
        {
            if (SelectedItem == null) return;
            SetSelectedRotation(SelectedItem.CurrentYawDegrees + deltaDegrees);
        }

        public void SetSelectedScale(float scaleFactor)
        {
            if (SelectedItem == null) return;
            SelectedItem.SetUniformScale(scaleFactor);
            OnSelectedTransformUpdated?.Invoke(SelectedItem);
        }

        public void AdjustSelectedScaleBy(float delta)
        {
            if (SelectedItem == null) return;
            SetSelectedScale(SelectedItem.CurrentScaleFactor + delta);
        }

        public void ResetSelectedScale()
        {
            SetSelectedScale(1f);
        }

        public void DeleteSelected()
        {
            if (SelectedItem == null || placementController == null) return;
            var toRemove = SelectedItem;
            SelectItem(null);
            placementController.RemovePlacedItem(toRemove);
        }

        public void DuplicateSelected()
        {
            if (SelectedItem == null || placementController == null || SelectedItem.CatalogItem == null)
                return;

            Vector3 offset = SelectedItem.transform.right * (SelectedItem.CatalogItem.dimensionsMeters.x * 0.65f + 0.25f);
            Vector3 newPos = new Vector3(
                SelectedItem.transform.position.x + offset.x,
                SelectedItem.BaseFloorY,
                SelectedItem.transform.position.z + offset.z);

            Pose newPose = new Pose(newPos, Quaternion.Euler(0f, SelectedItem.CurrentYawDegrees, 0f));
            var clone = placementController.PlaceItemAtPose(
                SelectedItem.CatalogItem,
                newPose,
                null,
                SelectedItem.CurrentScaleFactor);

            if (clone != null)
            {
                SelectItem(clone);
            }
        }

        private void HandleSingleTouch(Touch touch)
        {
            Vector2 pos = touch.screenPosition;

            if (touch.phase == TouchPhase.Began)
            {
                if (TouchInputHelper.IsPointOverUI(pos))
                {
                    _isTrackingSingleTouch = false;
                    return;
                }

                _isTrackingSingleTouch = true;
                _touchStartPos = pos;
                _touchStartTime = Time.time;
                _isDraggingSelected = false;

                // If touching directly on the currently selected item, begin drag immediately on move
                if (SelectedItem != null && TryRaycastFurniture(pos, out var hitItem) && hitItem == SelectedItem)
                {
                    BeginDraggingSelected(pos);
                }
            }
            else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
            {
                if (!_isTrackingSingleTouch)
                    return;

                if (_isDraggingSelected)
                {
                    DragSelectedToScreenPoint(pos);
                }
                else if (SelectedItem != null && IsRepositionMode && Vector2.Distance(pos, _touchStartPos) > 10f)
                {
                    BeginDraggingSelected(pos);
                }
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                if (!_isTrackingSingleTouch)
                    return;

                bool wasDragging = _isDraggingSelected;
                if (_isDraggingSelected)
                {
                    FinishDragging();
                }

                float elapsed = Time.time - _touchStartTime;
                float moved = Vector2.Distance(pos, _touchStartPos);

                if (!wasDragging && elapsed <= tapMaxDuration && moved <= tapMaxMovePixels)
                {
                    HandleTap(pos);
                }

                _isTrackingSingleTouch = false;
            }
        }

        private void HandleTap(Vector2 screenPosition)
        {
            if (TouchInputHelper.IsPointOverUI(screenPosition))
                return;

            // 1. Check if the user tapped an existing placed furniture piece
            if (TryRaycastFurniture(screenPosition, out PlacedFurnitureItem hitFurniture))
            {
                SelectItem(hitFurniture);
                return;
            }

            // 2. If in Reposition mode with an item selected, move that item to tapped floor spot
            if (SelectedItem != null && IsRepositionMode && placementController != null)
            {
                if (placementController.TryRaycastFloor(screenPosition, out Pose hitPose, out ARPlane hitPlane))
                {
                    SelectedItem.DetachAndDestroyAnchor();
                    SelectedItem.MoveWorldPosition(hitPose.position);
                    ARAnchor newAnchor = placementController.CreateAnchorForPose(
                        new Pose(hitPose.position, Quaternion.Euler(0f, SelectedItem.CurrentYawDegrees, 0f)),
                        hitPlane);
                    SelectedItem.AttachToAnchor(newAnchor);
                    IsRepositionMode = false;
                    OnRepositionModeChanged?.Invoke(false);
                    OnSelectedTransformUpdated?.Invoke(SelectedItem);
                }
                return;
            }

            // 3. If an item was selected and user tapped empty floor, deselect it
            if (SelectedItem != null)
            {
                Deselect();
                return;
            }

            // 4. Otherwise in Placement mode: place selected catalog item at tapped floor spot
            if (placementController != null && placementController.IsPlacementModeActive)
            {
                var placed = placementController.TryPlaceAtScreenPosition(screenPosition);
                if (placed != null)
                {
                    SelectItem(placed);
                }
            }
        }

        private void HandleTwoFingerManipulation(Touch t0, Touch t1)
        {
            if (TouchInputHelper.IsPointOverUI(t0.screenPosition) || TouchInputHelper.IsPointOverUI(t1.screenPosition))
                return;

            if (_isDraggingSelected)
            {
                FinishDragging();
            }

            Vector2 p0 = t0.screenPosition;
            Vector2 p1 = t1.screenPosition;
            float dist = Vector2.Distance(p0, p1);
            float angle = Mathf.Atan2(p1.y - p0.y, p1.x - p0.x) * Mathf.Rad2Deg;

            if (!_isTwoFingerActive)
            {
                _isTwoFingerActive = true;
                _initialPinchDistance = Mathf.Max(dist, 20f);
                _initialItemScale = SelectedItem.CurrentScaleFactor;
                _prevTwistAngle = angle;
                _unsnappedYaw = SelectedItem.CurrentYawDegrees;
                return;
            }

            // Pinch to resize
            if (_initialPinchDistance > 15f)
            {
                float ratio = dist / _initialPinchDistance;
                SelectedItem.SetUniformScale(_initialItemScale * ratio);
            }

            // Twist to rotate
            float deltaAngle = Mathf.DeltaAngle(_prevTwistAngle, angle);
            _prevTwistAngle = angle;
            _unsnappedYaw -= deltaAngle * 1.15f;

            float finalYaw = IsAngleSnapEnabled
                ? Mathf.Round(_unsnappedYaw / rotationSnapStep) * rotationSnapStep
                : _unsnappedYaw;

            SelectedItem.SetYaw(finalYaw);
            OnSelectedTransformUpdated?.Invoke(SelectedItem);
        }

        private void BeginDraggingSelected(Vector2 screenPos)
        {
            if (SelectedItem == null) return;
            _isDraggingSelected = true;
            _lastDragPlane = null;
            SelectedItem.DetachAndDestroyAnchor();
            SelectedItem.SetDraggingState(true);

            if (TryGetFloorDragPoint(screenPos, SelectedItem.BaseFloorY, out Vector3 floorPt, out ARPlane plane))
            {
                _lastDragPlane = plane;
                _dragFloorOffset = SelectedItem.transform.position - floorPt;
                _dragFloorOffset.y = 0f;
            }
            else
            {
                _dragFloorOffset = Vector3.zero;
            }
        }

        private void DragSelectedToScreenPoint(Vector2 screenPos)
        {
            if (SelectedItem == null) return;
            if (TryGetFloorDragPoint(screenPos, SelectedItem.BaseFloorY, out Vector3 floorPt, out ARPlane plane))
            {
                if (plane != null) _lastDragPlane = plane;
                Vector3 target = floorPt + _dragFloorOffset;
                SelectedItem.MoveWorldPosition(new Vector3(target.x, floorPt.y, target.z));
                OnSelectedTransformUpdated?.Invoke(SelectedItem);
            }
        }

        private void FinishDragging()
        {
            _isDraggingSelected = false;
            if (SelectedItem == null) return;

            SelectedItem.SetDraggingState(false);

            if (placementController != null)
            {
                Pose finalPose = new Pose(
                    new Vector3(SelectedItem.transform.position.x, SelectedItem.BaseFloorY, SelectedItem.transform.position.z),
                    Quaternion.Euler(0f, SelectedItem.CurrentYawDegrees, 0f));
                ARAnchor anchor = placementController.CreateAnchorForPose(finalPose, _lastDragPlane);
                SelectedItem.AttachToAnchor(anchor);
            }

            OnSelectedTransformUpdated?.Invoke(SelectedItem);
        }

        private bool TryGetFloorDragPoint(Vector2 screenPos, float fallbackY, out Vector3 floorPoint, out ARPlane hitPlane)
        {
            hitPlane = null;
            if (placementController != null && placementController.TryRaycastFloor(screenPos, out Pose pose, out ARPlane plane))
            {
                floorPoint = pose.position;
                hitPlane = plane;
                return true;
            }

            // Smooth horizontal plane fallback at the item's locked floor height so dragging never freezes near plane edges
            if (arCamera != null)
            {
                Ray ray = arCamera.ScreenPointToRay(screenPos);
                Plane horizontalPlane = new Plane(Vector3.up, new Vector3(0f, fallbackY, 0f));
                if (horizontalPlane.Raycast(ray, out float enter) && enter > 0.2f && enter < 25f)
                {
                    floorPoint = ray.GetPoint(enter);
                    return true;
                }
            }

            floorPoint = Vector3.zero;
            return false;
        }

        private bool TryRaycastFurniture(Vector2 screenPos, out PlacedFurnitureItem furniture)
        {
            furniture = null;
            if (arCamera == null) return false;

            Ray ray = arCamera.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 30f))
            {
                furniture = hit.collider.GetComponentInParent<PlacedFurnitureItem>();
                return furniture != null;
            }
            return false;
        }

#if UNITY_EDITOR
        private bool _mouseDragging;
        private Vector2 _mouseDownPos;
        private float _mouseDownTime;

        private void HandleEditorMouseFallback()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pos = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (TouchInputHelper.IsPointOverUI(pos)) return;
                _mouseDownPos = pos;
                _mouseDownTime = Time.time;
                _mouseDragging = false;

                if (SelectedItem != null && TryRaycastFurniture(pos, out var hitItem) && hitItem == SelectedItem)
                {
                    BeginDraggingSelected(pos);
                    _mouseDragging = true;
                }
            }
            else if (mouse.leftButton.isPressed && _mouseDragging)
            {
                DragSelectedToScreenPoint(pos);
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                if (_mouseDragging)
                {
                    FinishDragging();
                    _mouseDragging = false;
                }
                else if (!TouchInputHelper.IsPointOverUI(pos) &&
                         Time.time - _mouseDownTime <= tapMaxDuration &&
                         Vector2.Distance(pos, _mouseDownPos) <= tapMaxMovePixels)
                {
                    HandleTap(pos);
                }
            }

            if (SelectedItem != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    AdjustSelectedScaleBy(Mathf.Sign(scroll) * 0.06f);
                }

                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.qKey.isPressed) RotateSelectedBy(-90f * Time.deltaTime);
                    if (kb.eKey.isPressed) RotateSelectedBy(90f * Time.deltaTime);
                    if (kb.deleteKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) DeleteSelected();
                }
            }
        }
#endif
    }
}
