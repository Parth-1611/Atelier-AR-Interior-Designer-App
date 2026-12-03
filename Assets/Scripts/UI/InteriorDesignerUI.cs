using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARInteriorDesigner
{
    /// <summary>
    /// Coordinates the complete HUD, Catalog Drawer (Feature 1),
    /// and Furniture Manipulation Inspector (Feature 2).
    /// </summary>
    public class InteriorDesignerUI : MonoBehaviour
    {
        [Header("Controllers")]
        [SerializeField] private ARSessionStatusController sessionStatus;
        [SerializeField] private ARFloorPlacementController placementController;
        [SerializeField] private FurnitureManipulationController manipulationController;
        [SerializeField] private ARPlacementReticle placementReticle;

        [Header("Top HUD")]
        [SerializeField] private TextMeshProUGUI statusBadgeText;
        [SerializeField] private Image statusDotImage;
        [SerializeField] private Button floorGridToggleButton;
        [SerializeField] private TextMeshProUGUI floorGridToggleText;
        [SerializeField] private Button clearAllButton;

        [Header("Scanning & Permission Overlays")]
        [SerializeField] private GameObject scanningHintPanel;
        [SerializeField] private TextMeshProUGUI scanningHintText;
        [SerializeField] private GameObject errorBannerPanel;
        [SerializeField] private TextMeshProUGUI errorBannerText;
        [SerializeField] private Button grantPermissionButton;

        [Header("Feature 1: Placement & Catalog UI")]
        [SerializeField] private GameObject placementPanelRoot;
        [SerializeField] private Button placeAtReticleButton;
        [SerializeField] private TextMeshProUGUI placeAtReticleButtonText;
        [SerializeField] private Button toggleCatalogDrawerButton;
        [SerializeField] private TextMeshProUGUI toggleCatalogDrawerText;
        [SerializeField] private GameObject catalogDrawerBody;
        [SerializeField] private Transform categoryTabsContainer;
        [SerializeField] private Transform catalogCardsContainer;
        [SerializeField] private CatalogCardView catalogCardPrefab;
        [SerializeField] private Button categoryTabButtonPrefab;

        [Header("Feature 2: Manipulation Inspector UI")]
        [SerializeField] private GameObject manipulationPanelRoot;
        [SerializeField] private TextMeshProUGUI selectedNameText;
        [SerializeField] private TextMeshProUGUI selectedDimensionsText;
        [SerializeField] private TextMeshProUGUI selectedScalePercentText;
        [SerializeField] private TextMeshProUGUI selectedRotationDegreesText;
        [SerializeField] private TextMeshProUGUI manipulationHintText;
        [SerializeField] private Button doneDeselectButton;
        [SerializeField] private Slider rotationSlider;
        [SerializeField] private Button rotateLeftButton;
        [SerializeField] private Button rotateRightButton;
        [SerializeField] private Button snapToggleButton;
        [SerializeField] private TextMeshProUGUI snapToggleText;
        [SerializeField] private Slider scaleSlider;
        [SerializeField] private Button scaleDownButton;
        [SerializeField] private Button scaleUpButton;
        [SerializeField] private Button resetScaleButton;
        [SerializeField] private Button repositionButton;
        [SerializeField] private Image repositionButtonBg;
        [SerializeField] private TextMeshProUGUI repositionButtonText;
        [SerializeField] private Button duplicateButton;
        [SerializeField] private Button deleteButton;

        [Header("Clear Confirmation Modal")]
        [SerializeField] private GameObject clearConfirmModal;
        [SerializeField] private Button confirmClearButton;
        [SerializeField] private Button cancelClearButton;

        private readonly List<CatalogCardView> _spawnedCards = new List<CatalogCardView>();
        private readonly Dictionary<FurnitureCategory, Button> _categoryButtons = new Dictionary<FurnitureCategory, Button>();
        private FurnitureCategory _activeCategory = FurnitureCategory.All;
        private bool _isCatalogExpanded = true;
        private bool _suppressSliderEvents;

        private static readonly Color ActiveAccent = new Color(0.06f, 0.73f, 0.51f, 1f);
        private static readonly Color WarningAccent = new Color(0.96f, 0.62f, 0.04f, 1f);
        private static readonly Color TabActiveColor = new Color(0.22f, 0.74f, 0.97f, 1f);
        private static readonly Color TabInactiveColor = new Color(0.18f, 0.22f, 0.29f, 0.92f);
        private static readonly Color RepositionActiveColor = new Color(0.22f, 0.74f, 0.97f, 1f);
        private static readonly Color RepositionNormalColor = new Color(0.20f, 0.25f, 0.34f, 1f);

        private void Awake()
        {
            WireButtonListeners();
        }

        private void OnEnable()
        {
            if (sessionStatus != null)
                sessionStatus.OnStatusChanged += HandleSessionStatusChanged;
            if (placementController != null)
            {
                placementController.OnFloorDetectedChanged += HandleFloorDetectedChanged;
                placementController.OnActiveCatalogItemChanged += HandleActiveCatalogChanged;
                placementController.OnPlacedCountChanged += HandlePlacedCountChanged;
            }
            if (manipulationController != null)
            {
                manipulationController.OnSelectionChanged += HandleSelectionChanged;
                manipulationController.OnSelectedTransformUpdated += HandleSelectedTransformUpdated;
                manipulationController.OnRepositionModeChanged += HandleRepositionModeChanged;
            }
        }

        private void OnDisable()
        {
            if (sessionStatus != null)
                sessionStatus.OnStatusChanged -= HandleSessionStatusChanged;
            if (placementController != null)
            {
                placementController.OnFloorDetectedChanged -= HandleFloorDetectedChanged;
                placementController.OnActiveCatalogItemChanged -= HandleActiveCatalogChanged;
                placementController.OnPlacedCountChanged -= HandlePlacedCountChanged;
            }
            if (manipulationController != null)
            {
                manipulationController.OnSelectionChanged -= HandleSelectionChanged;
                manipulationController.OnSelectedTransformUpdated -= HandleSelectedTransformUpdated;
                manipulationController.OnRepositionModeChanged -= HandleRepositionModeChanged;
            }
        }

        private void Start()
        {
            BuildCategoryTabs();
            PopulateCatalogCards(_activeCategory);
            RefreshTopStatus();
            RefreshModePanels(null);
            UpdateGridToggleLabel();
            UpdateSnapToggleLabel();
            if (clearConfirmModal != null) clearConfirmModal.SetActive(false);
            if (errorBannerPanel != null) errorBannerPanel.SetActive(false);
        }

        private void Update()
        {
            // Keep Place Here button interactive state synchronized with reticle floor lock
            if (placeAtReticleButton != null && placementPanelRoot != null && placementPanelRoot.activeSelf)
            {
                bool ready = placementReticle != null && placementReticle.HasValidTarget;
                placeAtReticleButton.interactable = ready;
                if (placeAtReticleButtonText != null && placementController != null && placementController.ActiveCatalogItem != null)
                {
                    placeAtReticleButtonText.text = ready
                        ? $"Place {placementController.ActiveCatalogItem.displayName}"
                        : "Point Camera at Floor";
                }
            }
        }

        private void WireButtonListeners()
        {
            if (floorGridToggleButton != null)
            {
                floorGridToggleButton.onClick.AddListener(() =>
                {
                    ARFloorPlaneVisualizer.SetFloorGridVisible(!ARFloorPlaneVisualizer.ShowFloorGrid);
                    UpdateGridToggleLabel();
                });
            }

            if (clearAllButton != null)
            {
                clearAllButton.onClick.AddListener(() =>
                {
                    if (clearConfirmModal != null)
                        clearConfirmModal.SetActive(true);
                });
            }

            if (confirmClearButton != null)
            {
                confirmClearButton.onClick.AddListener(() =>
                {
                    if (manipulationController != null) manipulationController.Deselect();
                    if (placementController != null) placementController.ClearAllPlacedItems();
                    if (clearConfirmModal != null) clearConfirmModal.SetActive(false);
                });
            }

            if (cancelClearButton != null)
            {
                cancelClearButton.onClick.AddListener(() =>
                {
                    if (clearConfirmModal != null) clearConfirmModal.SetActive(false);
                });
            }

            if (grantPermissionButton != null)
            {
                grantPermissionButton.onClick.AddListener(() =>
                {
                    if (sessionStatus != null) sessionStatus.RequestCameraPermissionManual();
                });
            }

            if (placeAtReticleButton != null)
            {
                placeAtReticleButton.onClick.AddListener(() =>
                {
                    if (placementController == null) return;
                    var placed = placementController.PlaceAtReticle();
                    if (placed != null && manipulationController != null)
                    {
                        manipulationController.SelectItem(placed);
                    }
                });
            }

            if (toggleCatalogDrawerButton != null)
            {
                toggleCatalogDrawerButton.onClick.AddListener(() =>
                {
                    _isCatalogExpanded = !_isCatalogExpanded;
                    if (catalogDrawerBody != null) catalogDrawerBody.SetActive(_isCatalogExpanded);
                    if (toggleCatalogDrawerText != null)
                        toggleCatalogDrawerText.text = _isCatalogExpanded ? "Hide Catalog" : "Furniture Catalog";
                });
            }

            // Manipulation UI
            if (doneDeselectButton != null)
            {
                doneDeselectButton.onClick.AddListener(() =>
                {
                    if (manipulationController != null) manipulationController.Deselect();
                });
            }

            if (rotationSlider != null)
            {
                rotationSlider.minValue = 0f;
                rotationSlider.maxValue = 360f;
                rotationSlider.onValueChanged.AddListener(val =>
                {
                    if (!_suppressSliderEvents && manipulationController != null)
                        manipulationController.SetSelectedRotation(val);
                });
            }

            if (rotateLeftButton != null)
            {
                rotateLeftButton.onClick.AddListener(() =>
                {
                    if (manipulationController != null) manipulationController.RotateSelectedBy(-45f);
                });
            }

            if (rotateRightButton != null)
            {
                rotateRightButton.onClick.AddListener(() =>
                {
                    if (manipulationController != null) manipulationController.RotateSelectedBy(45f);
                });
            }

            if (snapToggleButton != null)
            {
                snapToggleButton.onClick.AddListener(() =>
                {
                    if (manipulationController == null) return;
                    manipulationController.SetAngleSnap(!manipulationController.IsAngleSnapEnabled);
                    UpdateSnapToggleLabel();
                });
            }

            if (scaleSlider != null)
            {
                scaleSlider.minValue = PlacedFurnitureItem.MinScale;
                scaleSlider.maxValue = PlacedFurnitureItem.MaxScale;
                scaleSlider.onValueChanged.AddListener(val =>
                {
                    if (!_suppressSliderEvents && manipulationController != null)
                        manipulationController.SetSelectedScale(val);
                });
            }

            if (scaleDownButton != null)
            {
                scaleDownButton.onClick.AddListener(() =>
                {
                    if (manipulationController != null) manipulationController.AdjustSelectedScaleBy(-0.10f);
                });
            }

            if (scaleUpButton != null)
            {
                scaleUpButton.onClick.AddListener(() =>
                {
                    if (manipulationController != null) manipulationController.AdjustSelectedScaleBy(0.10f);
                });
            }

            if (resetScaleButton != null)
            {
                resetScaleButton.onClick.AddListener(() =>
                {
                    if (manipulationController != null) manipulationController.ResetSelectedScale();
                });
            }

            if (repositionButton != null)
            {
                repositionButton.onClick.AddListener(() =>
                {
                    if (manipulationController != null) manipulationController.ToggleRepositionMode();
                });
            }

            if (duplicateButton != null)
            {
                duplicateButton.onClick.AddListener(() =>
                {
                    if (manipulationController != null) manipulationController.DuplicateSelected();
                });
            }

            if (deleteButton != null)
            {
                deleteButton.onClick.AddListener(() =>
                {
                    if (manipulationController != null) manipulationController.DeleteSelected();
                });
            }
        }

        private void BuildCategoryTabs()
        {
            if (categoryTabsContainer == null || categoryTabButtonPrefab == null)
                return;

            foreach (Transform child in categoryTabsContainer)
                Destroy(child.gameObject);
            _categoryButtons.Clear();

            FurnitureCategory[] categories = new[]
            {
                FurnitureCategory.All,
                FurnitureCategory.Seating,
                FurnitureCategory.Tables,
                FurnitureCategory.Bedroom,
                FurnitureCategory.Storage,
                FurnitureCategory.Decor
            };

            foreach (var cat in categories)
            {
                var btn = Instantiate(categoryTabButtonPrefab, categoryTabsContainer);
                btn.gameObject.SetActive(true);
                btn.name = $"Tab_{cat}";
                var label = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = cat.ToString();

                var captured = cat;
                btn.onClick.AddListener(() =>
                {
                    _activeCategory = captured;
                    UpdateCategoryTabHighlights();
                    PopulateCatalogCards(_activeCategory);
                });
                _categoryButtons[cat] = btn;
            }

            UpdateCategoryTabHighlights();
        }

        private void UpdateCategoryTabHighlights()
        {
            foreach (var kv in _categoryButtons)
            {
                var img = kv.Value.GetComponent<Image>();
                if (img != null)
                    img.color = kv.Key == _activeCategory ? TabActiveColor : TabInactiveColor;
            }
        }

        private void PopulateCatalogCards(FurnitureCategory category)
        {
            if (catalogCardsContainer == null || catalogCardPrefab == null || placementController == null || placementController.Catalog == null)
                return;

            foreach (Transform child in catalogCardsContainer)
                Destroy(child.gameObject);
            _spawnedCards.Clear();

            var items = placementController.Catalog.GetByCategory(category);
            for (int i = 0; i < items.Count; i++)
            {
                var card = Instantiate(catalogCardPrefab, catalogCardsContainer);
                card.gameObject.SetActive(true);
                card.name = $"Card_{items[i].id}";
                card.Bind(items[i], item =>
                {
                    placementController.SelectCatalogItem(item);
                });
                _spawnedCards.Add(card);
            }

            UpdateSelectedCatalogCardHighlight();
        }

        private void UpdateSelectedCatalogCardHighlight()
        {
            var active = placementController != null ? placementController.ActiveCatalogItem : null;
            for (int i = 0; i < _spawnedCards.Count; i++)
            {
                _spawnedCards[i].SetSelected(_spawnedCards[i].Item == active);
            }
        }

        private void HandleSessionStatusChanged(string message, bool isError)
        {
            if (errorBannerPanel != null)
            {
                bool showBanner = !string.IsNullOrEmpty(message);
                errorBannerPanel.SetActive(showBanner && isError);
                if (errorBannerText != null) errorBannerText.text = message;
                if (grantPermissionButton != null && sessionStatus != null)
                    grantPermissionButton.gameObject.SetActive(!sessionStatus.HasCameraPermission);
            }
            RefreshTopStatus();
        }

        private void HandleFloorDetectedChanged(bool detected)
        {
            RefreshTopStatus();
        }

        private void HandleActiveCatalogChanged(FurnitureCatalogItem item)
        {
            UpdateSelectedCatalogCardHighlight();
        }

        private void HandlePlacedCountChanged(int count)
        {
            RefreshTopStatus();
            if (clearAllButton != null)
                clearAllButton.interactable = count > 0;
        }

        private void HandleSelectionChanged(PlacedFurnitureItem selected)
        {
            RefreshModePanels(selected);
            RefreshManipulationReadout(selected);
        }

        private void HandleSelectedTransformUpdated(PlacedFurnitureItem selected)
        {
            RefreshManipulationReadout(selected);
        }

        private void HandleRepositionModeChanged(bool repositionActive)
        {
            if (repositionButtonBg != null)
                repositionButtonBg.color = repositionActive ? RepositionActiveColor : RepositionNormalColor;
            if (repositionButtonText != null)
                repositionButtonText.text = repositionActive ? "Tap Floor..." : "Move";
            if (manipulationHintText != null)
            {
                manipulationHintText.text = repositionActive
                    ? "Tap anywhere on the floor to move this item there"
                    : "Drag item to move  \u2022  Twist/Pinch to rotate & resize";
            }
        }

        private void RefreshModePanels(PlacedFurnitureItem selected)
        {
            bool hasSelection = selected != null;
            if (placementPanelRoot != null) placementPanelRoot.SetActive(!hasSelection);
            if (manipulationPanelRoot != null) manipulationPanelRoot.SetActive(hasSelection);
            HandleRepositionModeChanged(manipulationController != null && manipulationController.IsRepositionMode);
        }

        private void RefreshManipulationReadout(PlacedFurnitureItem selected)
        {
            if (selected == null) return;

            if (selectedNameText != null && selected.CatalogItem != null)
                selectedNameText.text = selected.CatalogItem.displayName;

            if (selectedDimensionsText != null)
                selectedDimensionsText.text = selected.GetFormattedDimensions();

            if (selectedScalePercentText != null)
                selectedScalePercentText.text = $"{Mathf.RoundToInt(selected.CurrentScaleFactor * 100f)}%";

            if (selectedRotationDegreesText != null)
                selectedRotationDegreesText.text = $"{Mathf.RoundToInt(selected.CurrentYawDegrees)}\u00b0";

            _suppressSliderEvents = true;
            if (rotationSlider != null) rotationSlider.value = selected.CurrentYawDegrees;
            if (scaleSlider != null) scaleSlider.value = selected.CurrentScaleFactor;
            _suppressSliderEvents = false;
        }

        private void RefreshTopStatus()
        {
            bool floorDetected = placementController != null && placementController.HasDetectedFloor;
            int count = placementController != null ? placementController.PlacedItems.Count : 0;

            if (scanningHintPanel != null)
            {
                bool showScanPrompt = !floorDetected && count == 0;
                scanningHintPanel.SetActive(showScanPrompt);
                if (scanningHintText != null)
                    scanningHintText.text = "Move your phone slowly, pointing at the floor to scan the room";
            }

            if (statusDotImage != null)
                statusDotImage.color = floorDetected ? ActiveAccent : WarningAccent;

            if (statusBadgeText != null)
            {
                if (!floorDetected)
                    statusBadgeText.text = "Scanning floor...";
                else if (count == 0)
                    statusBadgeText.text = "Floor detected \u2022 Tap to place";
                else
                    statusBadgeText.text = count == 1 ? "1 item placed" : $"{count} items placed";
            }

            if (clearAllButton != null)
                clearAllButton.interactable = count > 0;
        }

        private void UpdateGridToggleLabel()
        {
            if (floorGridToggleText != null)
                floorGridToggleText.text = ARFloorPlaneVisualizer.ShowFloorGrid ? "Grid: ON" : "Grid: OFF";
        }

        private void UpdateSnapToggleLabel()
        {
            if (snapToggleText != null && manipulationController != null)
                snapToggleText.text = manipulationController.IsAngleSnapEnabled ? "15\u00b0 Snap: ON" : "15\u00b0 Snap: OFF";
        }
    }
}
