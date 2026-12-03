using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

namespace ARInteriorDesigner.Editor
{
    public static class ARInteriorProjectSetup
    {
        private const string ScenePath = "Assets/Scenes/ARInteriorDesigner.unity";
        private const string ApkOutputPath = "Builds/ARInteriorDesigner.apk";

        [MenuItem("AtelierAR/Setup Complete Project")]
        public static void SetupProject()
        {
            ImportTmpEssentialsIfMissing();
            ConfigureInputAndPlayerSettings();
            ConfigureURPWithARBackground();
            ConfigureXRManagementAndARCore();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var mats = ProceduralTexturesAndMaterials.GenerateAll();
            ProceduralFurnitureFactory.GenerateCatalogAndPrefabs(mats);

            CreateFloorPlanePrefab(mats);
            CreatePlacementReticlePrefab(mats);
            CreateSelectionIndicatorPrefab(mats);

            BuildMainScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ARInteriorProjectSetup] Complete AR Interior Designer project configured successfully.");
        }

        public static void SetupAndBuildAndroidAPK()
        {
            SetupProject();
            BuildAndroidAPK();
        }

        [MenuItem("AtelierAR/Build Android APK")]
        public static void BuildAndroidAPK()
        {
            if (!File.Exists(ScenePath))
            {
                SetupProject();
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            string buildDir = Path.GetDirectoryName(ApkOutputPath);
            if (!string.IsNullOrEmpty(buildDir) && !Directory.Exists(buildDir))
                Directory.CreateDirectory(buildDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkOutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError($"[ARInteriorProjectSetup] Android build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[ARInteriorProjectSetup] Android APK built successfully at {Path.GetFullPath(ApkOutputPath)} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
        }

        private static void ImportTmpEssentialsIfMissing()
        {
            if (AssetDatabase.FindAssets("t:TMP_FontAsset").Length > 0)
                return;

            string[] matches = Directory.GetFiles(
                Path.GetFullPath("Library/PackageCache"),
                "TMP Essential Resources.unitypackage",
                SearchOption.AllDirectories);

            if (matches.Length > 0 && File.Exists(matches[0]))
            {
                AssetDatabase.ImportPackage(matches[0], false);
                AssetDatabase.Refresh();
                Debug.Log($"[ARInteriorProjectSetup] Imported TMP Essential Resources from {matches[0]}.");
            }
            else
            {
                Debug.LogWarning("[ARInteriorProjectSetup] TMP Essential Resources.unitypackage not found; will generate fallback SDF font.");
            }
        }

        private static void ConfigureInputAndPlayerSettings()
        {
            // Enable Both Old & New Input System so EnhancedTouch & UI work seamlessly
            SerializedObject psAsset = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var activeInputProp = psAsset.FindProperty("activeInputHandler");
            if (activeInputProp != null && activeInputProp.intValue != 2)
            {
                activeInputProp.intValue = 2;
                psAsset.ApplyModifiedPropertiesWithoutUndo();
            }

            PlayerSettings.companyName = "AtelierAR";
            PlayerSettings.productName = "Atelier AR Designer";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.atelierar.interiordesigner");
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // ARCore requirements on Android
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        }

        private static void ConfigureURPWithARBackground()
        {
            ProceduralTexturesAndMaterials.EnsureFolder("Assets/Settings");

            const string rendererPath = "Assets/Settings/AR_UniversalRenderer.asset";
            const string urpAssetPath = "Assets/Settings/AR_URPAsset.asset";

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(rendererData, rendererPath);
                ResourceReloader.ReloadAllNullIn(rendererData, "Packages/com.unity.render-pipelines.universal");
            }

            if (!rendererData.rendererFeatures.OfType<ARBackgroundRendererFeature>().Any())
            {
                var arBgFeature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
                arBgFeature.name = "ARBackgroundRendererFeature";
                AssetDatabase.AddObjectToAsset(arBgFeature, rendererData);
                rendererData.rendererFeatures.Add(arBgFeature);
                rendererData.SetDirty();
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpAssetPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, urpAssetPath);
            }

            urpAsset.shadowDistance = 12f;
            urpAsset.supportsCameraOpaqueTexture = false;
            urpAsset.supportsCameraDepthTexture = false;
            EditorUtility.SetDirty(urpAsset);

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureXRManagementAndARCore()
        {
            ProceduralTexturesAndMaterials.EnsureFolder("Assets/XR");
            ProceduralTexturesAndMaterials.EnsureFolder("Assets/XR/Settings");

            const string generalSettingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
            var perBuildTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(generalSettingsPath);
            if (perBuildTarget == null)
            {
                perBuildTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perBuildTarget, generalSettingsPath);
            }

            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perBuildTarget, true);

            if (!perBuildTarget.HasSettingsForBuildTarget(BuildTargetGroup.Android))
                perBuildTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);

            var androidSettings = perBuildTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            androidSettings.InitManagerOnStart = true;

            if (!perBuildTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
                perBuildTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);

            var manager = perBuildTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!manager.activeLoaders.Any(l => l != null && l.GetType().FullName == "UnityEngine.XR.ARCore.ARCoreLoader"))
            {
                bool assigned = XRPackageMetadataStore.AssignLoader(manager, "UnityEngine.XR.ARCore.ARCoreLoader", BuildTargetGroup.Android);
                if (!assigned)
                {
                    Debug.LogWarning("[ARInteriorProjectSetup] Could not assign ARCoreLoader via metadata store; attempting direct asset creation.");
                }
            }

            // Configure ARCoreSettings as Optional so APK installs on all Android test devices while enabling full ARCore on supported devices
            const string arCoreSettingsPath = "Assets/XR/Settings/ARCoreSettings.asset";
            var arCoreSettings = AssetDatabase.LoadAssetAtPath<ARCoreSettings>(arCoreSettingsPath);
            if (arCoreSettings == null)
            {
                arCoreSettings = ScriptableObject.CreateInstance<ARCoreSettings>();
                AssetDatabase.CreateAsset(arCoreSettings, arCoreSettingsPath);
            }
            arCoreSettings.requirement = ARCoreSettings.Requirement.Optional;
            arCoreSettings.depth = ARCoreSettings.Requirement.Optional;
            EditorUtility.SetDirty(arCoreSettings);
            EditorBuildSettings.AddConfigObject("UnityEditor.XR.ARCore.ARCoreSettings", arCoreSettings, true);

            EditorUtility.SetDirty(perBuildTarget);
            EditorUtility.SetDirty(androidSettings);
            EditorUtility.SetDirty(manager);
            AssetDatabase.SaveAssets();
        }

        private static GameObject CreateFloorPlanePrefab(ProceduralTexturesAndMaterials.MaterialSet mats)
        {
            ProceduralTexturesAndMaterials.EnsureFolder("Assets/Prefabs/AR");

            var go = new GameObject("ARFloorPlane");
            go.AddComponent<ARPlane>();
            go.AddComponent<ARPlaneMeshVisualizer>();
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mats.FloorPlaneGrid;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.AddComponent<MeshCollider>();

            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = mats.LineCyan;
            line.startWidth = 0.012f;
            line.endWidth = 0.012f;
            line.useWorldSpace = false;
            line.loop = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;

            var vis = go.AddComponent<ARFloorPlaneVisualizer>();
            var so = new SerializedObject(vis);
            so.FindProperty("boundaryLine").objectReferenceValue = line;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/AR/ARFloorPlane.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static ARPlacementReticle CreatePlacementReticlePrefab(ProceduralTexturesAndMaterials.MaterialSet mats)
        {
            ProceduralTexturesAndMaterials.EnsureFolder("Assets/Prefabs/AR");

            var root = new GameObject("ARPlacementReticle");
            var visualRoot = new GameObject("CenterVisual");
            visualRoot.transform.SetParent(root.transform, false);

            var disc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            disc.name = "ReticleDisc";
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.transform.SetParent(visualRoot.transform, false);
            disc.transform.localPosition = Vector3.zero;
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
            var discRenderer = disc.GetComponent<MeshRenderer>();
            discRenderer.sharedMaterial = mats.ReticleCenter;
            discRenderer.shadowCastingMode = ShadowCastingMode.Off;
            discRenderer.receiveShadows = false;

            var footprintGo = new GameObject("FootprintOutline");
            footprintGo.transform.SetParent(root.transform, false);
            var footprintLine = footprintGo.AddComponent<LineRenderer>();
            footprintLine.sharedMaterial = mats.LineEmerald;
            footprintLine.startWidth = 0.014f;
            footprintLine.endWidth = 0.014f;
            footprintLine.useWorldSpace = false;
            footprintLine.loop = true;
            footprintLine.shadowCastingMode = ShadowCastingMode.Off;

            var arrowGo = new GameObject("FrontArrow");
            arrowGo.transform.SetParent(root.transform, false);
            var arrowLine = arrowGo.AddComponent<LineRenderer>();
            arrowLine.sharedMaterial = mats.LineEmerald;
            arrowLine.startWidth = 0.016f;
            arrowLine.endWidth = 0.016f;
            arrowLine.useWorldSpace = false;
            arrowLine.loop = false;
            arrowLine.shadowCastingMode = ShadowCastingMode.Off;

            var reticle = root.AddComponent<ARPlacementReticle>();
            var so = new SerializedObject(reticle);
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            so.FindProperty("centerDiscRenderer").objectReferenceValue = discRenderer;
            so.FindProperty("footprintLine").objectReferenceValue = footprintLine;
            so.FindProperty("frontArrowLine").objectReferenceValue = arrowLine;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/AR/ARPlacementReticle.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ARPlacementReticle>();
        }

        private static SelectionIndicator CreateSelectionIndicatorPrefab(ProceduralTexturesAndMaterials.MaterialSet mats)
        {
            ProceduralTexturesAndMaterials.EnsureFolder("Assets/Prefabs/AR");

            var root = new GameObject("SelectionIndicator");

            var outlineGo = new GameObject("FootprintOutline");
            outlineGo.transform.SetParent(root.transform, false);
            var outlineLine = outlineGo.AddComponent<LineRenderer>();
            outlineLine.sharedMaterial = mats.LineCyan;
            outlineLine.startWidth = 0.018f;
            outlineLine.endWidth = 0.018f;
            outlineLine.useWorldSpace = false;
            outlineLine.loop = true;
            outlineLine.shadowCastingMode = ShadowCastingMode.Off;

            var ringGo = new GameObject("InnerRing");
            ringGo.transform.SetParent(root.transform, false);
            var ringLine = ringGo.AddComponent<LineRenderer>();
            ringLine.sharedMaterial = mats.LineCyan;
            ringLine.startWidth = 0.012f;
            ringLine.endWidth = 0.012f;
            ringLine.useWorldSpace = false;
            ringLine.loop = true;
            ringLine.shadowCastingMode = ShadowCastingMode.Off;

            var indicator = root.AddComponent<SelectionIndicator>();
            var so = new SerializedObject(indicator);
            so.FindProperty("outlineRenderer").objectReferenceValue = outlineLine;
            so.FindProperty("innerRingRenderer").objectReferenceValue = ringLine;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/AR/SelectionIndicator.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<SelectionIndicator>();
        }

        private static void BuildMainScene()
        {
            ProceduralTexturesAndMaterials.EnsureFolder("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>("Assets/ScriptableObjects/FurnitureCatalog.asset");
            var floorPlanePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AR/ARFloorPlane.prefab");
            var reticlePrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AR/ARPlacementReticle.prefab");
            var selectionIndicatorPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AR/SelectionIndicator.prefab");
            var selectionIndicatorPrefab = selectionIndicatorPrefabGo.GetComponent<SelectionIndicator>();

            // 1. Directional Light + Ambient Setup
            var lightGo = new GameObject("Directional Light", typeof(Light));
            var dirLight = lightGo.GetComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.2f;
            dirLight.color = new Color(1f, 0.97f, 0.93f);
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.60f);

            // 2. AR Session
            var arSessionGo = new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));
            var arSession = arSessionGo.GetComponent<ARSession>();

            // 3. XR Origin + Camera Offset + Main AR Camera
            var xrOriginGo = new GameObject("XR Origin", typeof(XROrigin));
            var xrOrigin = xrOriginGo.GetComponent<XROrigin>();

            var camOffsetGo = new GameObject("Camera Offset");
            camOffsetGo.transform.SetParent(xrOriginGo.transform, false);
            xrOrigin.CameraFloorOffsetObject = camOffsetGo;

            var camGo = new GameObject(
                "Main Camera",
                typeof(Camera),
                typeof(AudioListener),
                typeof(ARCameraManager),
                typeof(ARCameraBackground),
                typeof(TrackedPoseDriver));
            camGo.transform.SetParent(camOffsetGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.45f, -2.5f);
            camGo.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);

            var cam = camGo.GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.12f, 0.16f, 1f);
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 30f;
            xrOrigin.Camera = cam;

            var camMgr = camGo.GetComponent<ARCameraManager>();
            camMgr.autoFocusRequested = true;
            camMgr.requestedFacingDirection = CameraFacingDirection.World;
            camMgr.requestedLightEstimation = LightEstimation.AmbientIntensity |
                                              LightEstimation.AmbientColor |
                                              LightEstimation.MainLightDirection |
                                              LightEstimation.MainLightIntensity;

            var tpd = camGo.GetComponent<TrackedPoseDriver>();
            var posAction = new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            posAction.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotAction = new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rotAction.AddBinding("<HandheldARInputDevice>/deviceRotation");
            tpd.positionInput = new InputActionProperty(posAction);
            tpd.rotationInput = new InputActionProperty(rotAction);

            var planeMgr = xrOriginGo.AddComponent<ARPlaneManager>();
            planeMgr.planePrefab = floorPlanePrefab;
            planeMgr.requestedDetectionMode = PlaneDetectionMode.Horizontal;

            var raycastMgr = xrOriginGo.AddComponent<ARRaycastManager>();
            var anchorMgr = xrOriginGo.AddComponent<ARAnchorManager>();

            // 4. Reticle Instance
            var reticleInstance = ((GameObject)PrefabUtility.InstantiatePrefab(reticlePrefabGo)).GetComponent<ARPlacementReticle>();

            // 5. Controllers
            var controllersGo = new GameObject("ARControllers");
            var statusCtrl = controllersGo.AddComponent<ARSessionStatusController>();
            var lightCtrl = controllersGo.AddComponent<ARLightEstimationController>();
            var placementCtrl = controllersGo.AddComponent<ARFloorPlacementController>();
            var manipCtrl = controllersGo.AddComponent<FurnitureManipulationController>();

            var statusSo = new SerializedObject(statusCtrl);
            statusSo.FindProperty("arSession").objectReferenceValue = arSession;
            statusSo.FindProperty("arCameraManager").objectReferenceValue = camMgr;
            statusSo.ApplyModifiedPropertiesWithoutUndo();

            var lightSo = new SerializedObject(lightCtrl);
            lightSo.FindProperty("arCameraManager").objectReferenceValue = camMgr;
            lightSo.FindProperty("sceneDirectionalLight").objectReferenceValue = dirLight;
            lightSo.ApplyModifiedPropertiesWithoutUndo();

            var placeSo = new SerializedObject(placementCtrl);
            placeSo.FindProperty("arCamera").objectReferenceValue = cam;
            placeSo.FindProperty("raycastManager").objectReferenceValue = raycastMgr;
            placeSo.FindProperty("planeManager").objectReferenceValue = planeMgr;
            placeSo.FindProperty("anchorManager").objectReferenceValue = anchorMgr;
            placeSo.FindProperty("placementReticle").objectReferenceValue = reticleInstance;
            placeSo.FindProperty("catalog").objectReferenceValue = catalog;
            placeSo.FindProperty("selectionIndicatorPrefab").objectReferenceValue = selectionIndicatorPrefab;
            placeSo.ApplyModifiedPropertiesWithoutUndo();

            var manipSo = new SerializedObject(manipCtrl);
            manipSo.FindProperty("arCamera").objectReferenceValue = cam;
            manipSo.FindProperty("placementController").objectReferenceValue = placementCtrl;
            manipSo.ApplyModifiedPropertiesWithoutUndo();

            // 6. Complete UI Canvas
            UISceneBuilder.BuildCompleteUI(statusCtrl, placementCtrl, manipCtrl, reticleInstance);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
