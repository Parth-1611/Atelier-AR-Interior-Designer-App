using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ARInteriorDesigner.Editor
{
    public static class UISceneBuilder
    {
        private static readonly Color PanelDark = new Color(0.07f, 0.09f, 0.13f, 0.88f);
        private static readonly Color CardSurface = new Color(0.12f, 0.15f, 0.21f, 0.94f);
        private static readonly Color ButtonSecondary = new Color(0.18f, 0.23f, 0.31f, 0.96f);
        private static readonly Color AccentEmerald = new Color(0.06f, 0.73f, 0.51f, 1f);
        private static readonly Color AccentCyan = new Color(0.22f, 0.74f, 0.97f, 1f);
        private static readonly Color AccentCrimson = new Color(0.86f, 0.24f, 0.28f, 1f);
        private static readonly Color TextPrimary = new Color(0.96f, 0.97f, 0.99f, 1f);
        private static readonly Color TextMuted = new Color(0.68f, 0.74f, 0.82f, 1f);

        private static TMP_FontAsset _font;
        private static Sprite _roundedSprite;
        private static Sprite _circleSprite;

        public static void BuildCompleteUI(
            ARSessionStatusController sessionStatus,
            ARFloorPlacementController placementCtrl,
            FurnitureManipulationController manipulationCtrl,
            ARPlacementReticle reticle)
        {
            _font = null;
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (guids.Length > 0)
            {
                _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            if (_font == null && TMP_Settings.instance != null)
            {
                _font = TMP_Settings.defaultFontAsset;
            }
            if (_font == null)
            {
                Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (builtinFont != null)
                {
                    _font = TMP_FontAsset.CreateFontAsset(builtinFont);
                    ProceduralTexturesAndMaterials.EnsureFolder("Assets/Fonts");
                    AssetDatabase.CreateAsset(_font, "Assets/Fonts/RuntimeDefaultSDF.asset");
                    AssetDatabase.SaveAssets();
                }
            }
            _roundedSprite = ProceduralTexturesAndMaterials.RoundedCardSprite;
            _circleSprite = ProceduralTexturesAndMaterials.CircleSprite;

            // EventSystem with Input System UI Module
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");

            // Main Canvas
            var canvasGo = new GameObject("UICanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Safe Area root container
            var safeGo = CreateUIObject("SafeArea", canvasGo.transform);
            StretchFull(safeGo.GetComponent<RectTransform>());
            safeGo.AddComponent<SafeAreaFitter>();

            var uiController = canvasGo.AddComponent<InteriorDesignerUI>();

            // 1. Top HUD Bar
            var topBar = CreatePanel("TopBar", safeGo.transform, PanelDark, 0f, 1f, 1f, 1f, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(-36f, 118f));
            var topH = topBar.AddComponent<HorizontalLayoutGroup>();
            topH.padding = new RectOffset(24, 24, 16, 16);
            topH.spacing = 14f;
            topH.childAlignment = TextAnchor.MiddleLeft;
            topH.childControlWidth = false;
            topH.childControlHeight = true;
            topH.childForceExpandWidth = false;
            topH.childForceExpandHeight = false;

            // Brand + Status Column
            var brandCol = CreateUIObject("BrandStatusCol", topBar.transform);
            var brandLe = brandCol.AddComponent<LayoutElement>();
            brandLe.flexibleWidth = 1f;
            brandLe.preferredWidth = 480f;
            var brandV = brandCol.AddComponent<VerticalLayoutGroup>();
            brandV.spacing = 4f;
            brandV.childControlWidth = true;
            brandV.childControlHeight = true;
            brandV.childForceExpandHeight = false;

            CreateTMP("AppTitle", brandCol.transform, "Atelier AR", 30f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.MidlineLeft);

            var statusRow = CreateUIObject("StatusRow", brandCol.transform);
            var statusH = statusRow.AddComponent<HorizontalLayoutGroup>();
            statusH.spacing = 10f;
            statusH.childAlignment = TextAnchor.MiddleLeft;
            statusH.childControlWidth = false;
            statusH.childControlHeight = false;

            var dotGo = CreateUIObject("StatusDot", statusRow.transform);
            dotGo.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 18f);
            var statusDotImg = dotGo.AddComponent<Image>();
            statusDotImg.sprite = _circleSprite;
            statusDotImg.color = AccentEmerald;

            var statusText = CreateTMP("StatusBadgeText", statusRow.transform, "Scanning floor...", 22f, FontStyles.Normal, TextMuted, TextAlignmentOptions.MidlineLeft);
            statusText.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 34f);

            // Grid Toggle Button + Clear Button
            var (gridBtn, gridTxt) = CreatePillButton("GridToggleBtn", topBar.transform, "Grid: ON", ButtonSecondary, TextPrimary, 154f, 66f, 22f);
            var (clearBtn, _) = CreatePillButton("ClearAllBtn", topBar.transform, "Clear", new Color(0.32f, 0.16f, 0.18f, 0.95f), new Color(1f, 0.72f, 0.74f), 120f, 66f, 22f);

            // 2. Center Scanning Hint Pill
            var scanPanel = CreatePanel("ScanningHintPanel", safeGo.transform, PanelDark, 0.5f, 0.54f, 0.5f, 0.54f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 110f));
            var scanTxt = CreateTMP("ScanningHintText", scanPanel.transform, "Move your phone slowly, pointing at the floor to scan the room", 25f, FontStyles.Normal, TextPrimary, TextAlignmentOptions.Center);
            StretchWithPadding(scanTxt.GetComponent<RectTransform>(), 24f, 12f);

            // 3. Error / Permission Banner
            var errPanel = CreatePanel("ErrorBannerPanel", safeGo.transform, new Color(0.28f, 0.10f, 0.12f, 0.95f), 0.5f, 0.78f, 0.5f, 0.78f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 150f));
            var errV = errPanel.AddComponent<VerticalLayoutGroup>();
            errV.padding = new RectOffset(24, 24, 16, 16);
            errV.spacing = 12f;
            errV.childAlignment = TextAnchor.MiddleCenter;
            errV.childControlWidth = true;
            errV.childControlHeight = false;
            var errTxt = CreateTMP("ErrorBannerText", errPanel.transform, "Camera permission is required.", 24f, FontStyles.Normal, TextPrimary, TextAlignmentOptions.Center);
            errTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(820f, 44f);
            var (permBtn, _) = CreatePillButton("GrantPermissionBtn", errPanel.transform, "Grant Camera Permission", AccentCyan, new Color(0.05f, 0.08f, 0.12f), 380f, 56f, 23f);

            // 4. Feature 1: Placement & Catalog Bottom Root
            var placementRoot = CreateUIObject("PlacementPanelRoot", safeGo.transform);
            var pRect = placementRoot.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0f, 0f);
            pRect.anchorMax = new Vector2(1f, 0f);
            pRect.pivot = new Vector2(0.5f, 0f);
            pRect.anchoredPosition = new Vector2(0f, 16f);
            pRect.sizeDelta = new Vector2(-28f, 560f);

            var pV = placementRoot.AddComponent<VerticalLayoutGroup>();
            pV.spacing = 14f;
            pV.childAlignment = TextAnchor.LowerCenter;
            pV.childControlWidth = true;
            pV.childControlHeight = false;
            pV.childForceExpandWidth = true;
            pV.childForceExpandHeight = false;

            // Floating Action Row above Drawer (Place Here + Hide/Show Catalog)
            var actionBar = CreateUIObject("PlacementActionBar", placementRoot.transform);
            actionBar.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 84f);
            var actionH = actionBar.AddComponent<HorizontalLayoutGroup>();
            actionH.spacing = 14f;
            actionH.childAlignment = TextAnchor.MiddleCenter;
            actionH.childControlWidth = true;
            actionH.childControlHeight = true;
            actionH.childForceExpandWidth = false;

            var (placeBtn, placeBtnTxt) = CreatePillButton("PlaceAtReticleBtn", actionBar.transform, "Place Furniture", AccentEmerald, new Color(0.04f, 0.10f, 0.08f), 640f, 82f, 27f);
            placeBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var (toggleDrawerBtn, toggleDrawerTxt) = CreatePillButton("ToggleCatalogBtn", actionBar.transform, "Hide Catalog", PanelDark, TextPrimary, 250f, 82f, 23f);

            // Catalog Drawer Body
            var drawerBody = CreatePanel("CatalogDrawerBody", placementRoot.transform, PanelDark, 0f, 0f, 1f, 0f, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 440f));
            var drawerV = drawerBody.AddComponent<VerticalLayoutGroup>();
            drawerV.padding = new RectOffset(18, 18, 18, 18);
            drawerV.spacing = 14f;
            drawerV.childControlWidth = true;
            drawerV.childControlHeight = false;

            // Category Tabs Scroll/Row
            var tabsScroll = CreateHorizontalScrollArea("CategoryTabsScroll", drawerBody.transform, 64f, out Transform tabsContainer);
            var tabsH = tabsContainer.GetComponent<HorizontalLayoutGroup>();
            tabsH.spacing = 10f;

            // Catalog Cards Horizontal Scroll
            var cardsScroll = CreateHorizontalScrollArea("CatalogCardsScroll", drawerBody.transform, 326f, out Transform cardsContainer);
            var cardsH = cardsContainer.GetComponent<HorizontalLayoutGroup>();
            cardsH.spacing = 16f;

            // Templates (Inactive inside drawer)
            var tabTemplateBtn = CreateCategoryTabTemplate(drawerBody.transform);
            var cardTemplate = CreateCatalogCardTemplate(drawerBody.transform);

            // 5. Feature 2: Manipulation Inspector Root
            var manipRoot = CreatePanel("ManipulationPanelRoot", safeGo.transform, PanelDark, 0f, 0f, 1f, 0f, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(-28f, 490f));
            var mV = manipRoot.AddComponent<VerticalLayoutGroup>();
            mV.padding = new RectOffset(24, 24, 20, 20);
            mV.spacing = 14f;
            mV.childControlWidth = true;
            mV.childControlHeight = false;

            // Header Row: Name + Dimensions + Done
            var mHeader = CreateUIObject("ManipHeader", manipRoot.transform);
            mHeader.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 76f);
            var mHeaderH = mHeader.AddComponent<HorizontalLayoutGroup>();
            mHeaderH.spacing = 12f;
            mHeaderH.childAlignment = TextAnchor.MiddleLeft;
            mHeaderH.childControlWidth = false;
            mHeaderH.childControlHeight = true;

            var mTitleCol = CreateUIObject("TitleCol", mHeader.transform);
            mTitleCol.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var mTitleV = mTitleCol.AddComponent<VerticalLayoutGroup>();
            mTitleV.spacing = 4f;
            mTitleV.childControlWidth = true;
            mTitleV.childControlHeight = true;
            var selNameTxt = CreateTMP("SelectedNameText", mTitleCol.transform, "Nordic 3-Seater Sofa", 30f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.MidlineLeft);
            var selDimsTxt = CreateTMP("SelectedDimsText", mTitleCol.transform, "210 \u00d7 90 \u00d7 82 cm", 22f, FontStyles.Normal, AccentCyan, TextAlignmentOptions.MidlineLeft);

            var (doneBtn, _) = CreatePillButton("DoneDeselectBtn", mHeader.transform, "Done \u2713", AccentEmerald, new Color(0.04f, 0.10f, 0.08f), 170f, 66f, 24f);

            // Gesture Hint Line
            var manipHintTxt = CreateTMP("ManipulationHintText", manipRoot.transform, "Drag item to move  \u2022  Twist/Pinch to rotate & resize", 21f, FontStyles.Italic, TextMuted, TextAlignmentOptions.MidlineLeft);
            manipHintTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 30f);

            // Rotate Control Row
            var rotRow = CreateUIObject("RotateRow", manipRoot.transform);
            rotRow.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 70f);
            var rotH = rotRow.AddComponent<HorizontalLayoutGroup>();
            rotH.spacing = 10f;
            rotH.childAlignment = TextAnchor.MiddleLeft;
            rotH.childControlWidth = false;
            rotH.childControlHeight = true;

            var rotLbl = CreateTMP("RotateLabel", rotRow.transform, "Rotate", 22f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.MidlineLeft);
            rotLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 64f);
            var (rotLeftBtn, _) = CreatePillButton("RotateLeftBtn", rotRow.transform, "-45\u00b0", ButtonSecondary, TextPrimary, 92f, 64f, 22f);
            var rotSlider = CreateSlider("RotationSlider", rotRow.transform, AccentCyan);
            rotSlider.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var (rotRightBtn, _) = CreatePillButton("RotateRightBtn", rotRow.transform, "+45\u00b0", ButtonSecondary, TextPrimary, 92f, 64f, 22f);
            var rotDegTxt = CreateTMP("RotationDegText", rotRow.transform, "0\u00b0", 22f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
            rotDegTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(78f, 64f);
            var (snapBtn, snapTxt) = CreatePillButton("SnapToggleBtn", rotRow.transform, "15\u00b0 Snap: OFF", ButtonSecondary, TextMuted, 168f, 64f, 19f);

            // Scale Control Row
            var scaleRow = CreateUIObject("ScaleRow", manipRoot.transform);
            scaleRow.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 70f);
            var scaleH = scaleRow.AddComponent<HorizontalLayoutGroup>();
            scaleH.spacing = 10f;
            scaleH.childAlignment = TextAnchor.MiddleLeft;
            scaleH.childControlWidth = false;
            scaleH.childControlHeight = true;

            var scaleLbl = CreateTMP("ScaleLabel", scaleRow.transform, "Size", 22f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.MidlineLeft);
            scaleLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 64f);
            var (scaleDownBtn, _) = CreatePillButton("ScaleDownBtn", scaleRow.transform, "\u2212", ButtonSecondary, TextPrimary, 78f, 64f, 28f);
            var scaleSlider = CreateSlider("ScaleSlider", scaleRow.transform, AccentEmerald);
            scaleSlider.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var (scaleUpBtn, _) = CreatePillButton("ScaleUpBtn", scaleRow.transform, "+", ButtonSecondary, TextPrimary, 78f, 64f, 28f);
            var scalePctTxt = CreateTMP("ScalePctText", scaleRow.transform, "100%", 22f, FontStyles.Bold, AccentEmerald, TextAlignmentOptions.Center);
            scalePctTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(86f, 64f);
            var (resetScaleBtn, _) = CreatePillButton("ResetScaleBtn", scaleRow.transform, "Reset 100%", ButtonSecondary, TextPrimary, 168f, 64f, 20f);

            // Bottom Action Row: Move, Duplicate, Delete
            var actRow = CreateUIObject("ManipActionsRow", manipRoot.transform);
            actRow.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 76f);
            var actH = actRow.AddComponent<HorizontalLayoutGroup>();
            actH.spacing = 14f;
            actH.childAlignment = TextAnchor.MiddleCenter;
            actH.childControlWidth = true;
            actH.childControlHeight = true;
            actH.childForceExpandWidth = true;

            var (repoBtn, repoTxt) = CreatePillButton("RepositionBtn", actRow.transform, "Move", ButtonSecondary, TextPrimary, 200f, 74f, 24f);
            var (dupBtn, _) = CreatePillButton("DuplicateBtn", actRow.transform, "Duplicate", ButtonSecondary, TextPrimary, 200f, 74f, 24f);
            var (delBtn, _) = CreatePillButton("DeleteBtn", actRow.transform, "Delete", AccentCrimson, TextPrimary, 200f, 74f, 24f);

            // 6. Clear Confirmation Modal
            var modalOverlay = CreateUIObject("ClearConfirmModal", safeGo.transform);
            StretchFull(modalOverlay.GetComponent<RectTransform>());
            var modalDim = modalOverlay.AddComponent<Image>();
            modalDim.color = new Color(0f, 0f, 0f, 0.65f);

            var modalCard = CreatePanel("ModalCard", modalOverlay.transform, new Color(0.11f, 0.14f, 0.19f, 0.98f), 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 340f));
            var modalV = modalCard.AddComponent<VerticalLayoutGroup>();
            modalV.padding = new RectOffset(36, 36, 32, 32);
            modalV.spacing = 20f;
            modalV.childAlignment = TextAnchor.MiddleCenter;
            modalV.childControlWidth = true;
            modalV.childControlHeight = false;

            var modalTitle = CreateTMP("ModalTitle", modalCard.transform, "Clear All Furniture?", 32f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center);
            modalTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(700f, 44f);
            var modalDesc = CreateTMP("ModalDesc", modalCard.transform, "This removes all placed items from your room view.", 24f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
            modalDesc.GetComponent<RectTransform>().sizeDelta = new Vector2(700f, 64f);

            var modalBtns = CreateUIObject("ModalButtons", modalCard.transform);
            modalBtns.GetComponent<RectTransform>().sizeDelta = new Vector2(700f, 76f);
            var modalBtnsH = modalBtns.AddComponent<HorizontalLayoutGroup>();
            modalBtnsH.spacing = 20f;
            modalBtnsH.childControlWidth = true;
            modalBtnsH.childControlHeight = true;
            modalBtnsH.childForceExpandWidth = true;

            var (cancelClearBtn, _) = CreatePillButton("CancelClearBtn", modalBtns.transform, "Cancel", ButtonSecondary, TextPrimary, 280f, 72f, 24f);
            var (confirmClearBtn, _) = CreatePillButton("ConfirmClearBtn", modalBtns.transform, "Clear Room", AccentCrimson, TextPrimary, 280f, 72f, 24f);

            // Wire all SerializedFields on InteriorDesignerUI
            var so = new SerializedObject(uiController);
            so.FindProperty("sessionStatus").objectReferenceValue = sessionStatus;
            so.FindProperty("placementController").objectReferenceValue = placementCtrl;
            so.FindProperty("manipulationController").objectReferenceValue = manipulationCtrl;
            so.FindProperty("placementReticle").objectReferenceValue = reticle;

            so.FindProperty("statusBadgeText").objectReferenceValue = statusText;
            so.FindProperty("statusDotImage").objectReferenceValue = statusDotImg;
            so.FindProperty("floorGridToggleButton").objectReferenceValue = gridBtn;
            so.FindProperty("floorGridToggleText").objectReferenceValue = gridTxt;
            so.FindProperty("clearAllButton").objectReferenceValue = clearBtn;

            so.FindProperty("scanningHintPanel").objectReferenceValue = scanPanel;
            so.FindProperty("scanningHintText").objectReferenceValue = scanTxt;
            so.FindProperty("errorBannerPanel").objectReferenceValue = errPanel;
            so.FindProperty("errorBannerText").objectReferenceValue = errTxt;
            so.FindProperty("grantPermissionButton").objectReferenceValue = permBtn;

            so.FindProperty("placementPanelRoot").objectReferenceValue = placementRoot;
            so.FindProperty("placeAtReticleButton").objectReferenceValue = placeBtn;
            so.FindProperty("placeAtReticleButtonText").objectReferenceValue = placeBtnTxt;
            so.FindProperty("toggleCatalogDrawerButton").objectReferenceValue = toggleDrawerBtn;
            so.FindProperty("toggleCatalogDrawerText").objectReferenceValue = toggleDrawerTxt;
            so.FindProperty("catalogDrawerBody").objectReferenceValue = drawerBody;
            so.FindProperty("categoryTabsContainer").objectReferenceValue = tabsContainer;
            so.FindProperty("catalogCardsContainer").objectReferenceValue = cardsContainer;
            so.FindProperty("catalogCardPrefab").objectReferenceValue = cardTemplate;
            so.FindProperty("categoryTabButtonPrefab").objectReferenceValue = tabTemplateBtn;

            so.FindProperty("manipulationPanelRoot").objectReferenceValue = manipRoot;
            so.FindProperty("selectedNameText").objectReferenceValue = selNameTxt;
            so.FindProperty("selectedDimensionsText").objectReferenceValue = selDimsTxt;
            so.FindProperty("selectedScalePercentText").objectReferenceValue = scalePctTxt;
            so.FindProperty("selectedRotationDegreesText").objectReferenceValue = rotDegTxt;
            so.FindProperty("manipulationHintText").objectReferenceValue = manipHintTxt;
            so.FindProperty("doneDeselectButton").objectReferenceValue = doneBtn;
            so.FindProperty("rotationSlider").objectReferenceValue = rotSlider;
            so.FindProperty("rotateLeftButton").objectReferenceValue = rotLeftBtn;
            so.FindProperty("rotateRightButton").objectReferenceValue = rotRightBtn;
            so.FindProperty("snapToggleButton").objectReferenceValue = snapBtn;
            so.FindProperty("snapToggleText").objectReferenceValue = snapTxt;
            so.FindProperty("scaleSlider").objectReferenceValue = scaleSlider;
            so.FindProperty("scaleDownButton").objectReferenceValue = scaleDownBtn;
            so.FindProperty("scaleUpButton").objectReferenceValue = scaleUpBtn;
            so.FindProperty("resetScaleButton").objectReferenceValue = resetScaleBtn;
            so.FindProperty("repositionButton").objectReferenceValue = repoBtn;
            so.FindProperty("repositionButtonBg").objectReferenceValue = repoBtn.GetComponent<Image>();
            so.FindProperty("repositionButtonText").objectReferenceValue = repoTxt;
            so.FindProperty("duplicateButton").objectReferenceValue = dupBtn;
            so.FindProperty("deleteButton").objectReferenceValue = delBtn;

            so.FindProperty("clearConfirmModal").objectReferenceValue = modalOverlay;
            so.FindProperty("confirmClearButton").objectReferenceValue = confirmClearBtn;
            so.FindProperty("cancelClearButton").objectReferenceValue = cancelClearBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreatePanel(
            string name, Transform parent, Color bgColor,
            float minX, float minY, float maxX, float maxY,
            Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var img = go.AddComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;
            return go;
        }

        private static (Button, TextMeshProUGUI) CreatePillButton(
            string name, Transform parent, string label, Color bgColor, Color textColor,
            float width, float height, float fontSize)
        {
            var go = CreateUIObject(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
            var img = go.AddComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateTMP("Label", go.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            StretchWithPadding(txt.GetComponent<RectTransform>(), 10f, 6f);
            return (btn, txt);
        }

        private static TextMeshProUGUI CreateTMP(
            string name, Transform parent, string text, float fontSize,
            FontStyles style, Color color, TextAlignmentOptions alignment)
        {
            var go = CreateUIObject(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }

        private static Slider CreateSlider(string name, Transform parent, Color fillColor)
        {
            var root = CreateUIObject(name, parent);
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 56f);

            var bgGo = CreateUIObject("Background", root.transform);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.36f);
            bgRt.anchorMax = new Vector2(1f, 0.64f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = _roundedSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.22f, 0.27f, 0.36f, 1f);

            var fillArea = CreateUIObject("Fill Area", root.transform);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.36f);
            faRt.anchorMax = new Vector2(1f, 0.64f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            var fill = CreateUIObject("Fill", fillArea.transform);
            StretchFull(fill.GetComponent<RectTransform>());
            var fillImg = fill.AddComponent<Image>();
            fillImg.sprite = _roundedSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = fillColor;

            var handleArea = CreateUIObject("Handle Slide Area", root.transform);
            StretchFull(handleArea.GetComponent<RectTransform>());
            var handle = CreateUIObject("Handle", handleArea.transform);
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(38f, 38f);
            var handleImg = handle.AddComponent<Image>();
            handleImg.sprite = _circleSprite;
            handleImg.color = Color.white;

            var slider = root.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handleImg;
            return slider;
        }

        private static GameObject CreateHorizontalScrollArea(string name, Transform parent, float height, out Transform contentTransform)
        {
            var scrollGo = CreateUIObject(name, parent);
            scrollGo.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);

            var viewport = CreateUIObject("Viewport", scrollGo.transform);
            StretchFull(viewport.GetComponent<RectTransform>());
            viewport.AddComponent<RectMask2D>();

            var content = CreateUIObject("Content", viewport.transform);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 0f);
            cRt.anchorMax = new Vector2(0f, 1f);
            cRt.pivot = new Vector2(0f, 0.5f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(0f, 0f);

            var hlg = content.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            var sr = scrollGo.AddComponent<ScrollRect>();
            sr.viewport = viewport.GetComponent<RectTransform>();
            sr.content = cRt;
            sr.horizontal = true;
            sr.vertical = false;
            sr.movementType = ScrollRect.MovementType.Elastic;

            contentTransform = content.transform;
            return scrollGo;
        }

        private static Button CreateCategoryTabTemplate(Transform parent)
        {
            var (btn, _) = CreatePillButton("CategoryTabTemplate", parent, "Category", ButtonSecondary, TextPrimary, 152f, 54f, 22f);
            btn.gameObject.SetActive(false);
            return btn;
        }

        private static CatalogCardView CreateCatalogCardTemplate(Transform parent)
        {
            var cardGo = CreateUIObject("CatalogCardTemplate", parent);
            cardGo.GetComponent<RectTransform>().sizeDelta = new Vector2(248f, 310f);

            var borderImg = cardGo.AddComponent<Image>();
            borderImg.sprite = _roundedSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = new Color(1f, 1f, 1f, 0.14f);

            var bgGo = CreateUIObject("CardBg", cardGo.transform);
            StretchWithPadding(bgGo.GetComponent<RectTransform>(), 4f, 4f);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = _roundedSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = CardSurface;

            var vlg = bgGo.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            var thumbGo = CreateUIObject("Thumbnail", bgGo.transform);
            thumbGo.GetComponent<RectTransform>().sizeDelta = new Vector2(212f, 168f);
            var thumbImg = thumbGo.AddComponent<Image>();
            thumbImg.preserveAspect = true;

            var styleTxt = CreateTMP("StyleText", bgGo.transform, "Scandinavian", 17f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.MidlineLeft);
            styleTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(212f, 24f);

            var titleTxt = CreateTMP("TitleText", bgGo.transform, "Nordic Sofa", 21f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.MidlineLeft);
            titleTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(212f, 48f);

            var dimsTxt = CreateTMP("DimsText", bgGo.transform, "210 \u00d7 90 \u00d7 82 cm", 17f, FontStyles.Normal, TextMuted, TextAlignmentOptions.MidlineLeft);
            dimsTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(212f, 24f);

            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = bgImg;

            var cardView = cardGo.AddComponent<CatalogCardView>();
            var so = new SerializedObject(cardView);
            so.FindProperty("button").objectReferenceValue = btn;
            so.FindProperty("cardBackground").objectReferenceValue = bgImg;
            so.FindProperty("selectionBorder").objectReferenceValue = borderImg;
            so.FindProperty("thumbnailImage").objectReferenceValue = thumbImg;
            so.FindProperty("titleText").objectReferenceValue = titleTxt;
            so.FindProperty("dimensionsText").objectReferenceValue = dimsTxt;
            so.FindProperty("styleText").objectReferenceValue = styleTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            cardGo.SetActive(false);
            return cardView;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void StretchWithPadding(RectTransform rt, float px, float py)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(px, py);
            rt.offsetMax = new Vector2(-px, -py);
        }
    }
}
