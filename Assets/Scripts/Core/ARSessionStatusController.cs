using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace ARInteriorDesigner
{
    /// <summary>
    /// Manages Android camera runtime permission and monitors ARSession lifecycle
    /// so the UI can display clear status and recovery prompts.
    /// </summary>
    public class ARSessionStatusController : MonoBehaviour
    {
        [SerializeField] private ARSession arSession;
        [SerializeField] private ARCameraManager arCameraManager;

        public event Action<string, bool> OnStatusChanged;

        public bool HasCameraPermission { get; private set; } = true;
        public bool IsARReady { get; private set; }

#if UNITY_ANDROID && !UNITY_EDITOR
        private bool _permissionRequested;
#endif

        private void OnEnable()
        {
            ARSession.stateChanged += HandleARSessionStateChanged;
        }

        private void OnDisable()
        {
            ARSession.stateChanged -= HandleARSessionStateChanged;
        }

        private void Start()
        {
            CheckAndRequestCameraPermission();
            EvaluateState(ARSession.state);
        }

        public void CheckAndRequestCameraPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            HasCameraPermission = Permission.HasUserAuthorizedPermission(Permission.Camera);
            if (!HasCameraPermission && !_permissionRequested)
            {
                _permissionRequested = true;
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ =>
                {
                    HasCameraPermission = true;
                    if (arSession != null) arSession.enabled = true;
                    if (arCameraManager != null) arCameraManager.enabled = true;
                    EvaluateState(ARSession.state);
                };
                callbacks.PermissionDenied += _ =>
                {
                    HasCameraPermission = false;
                    OnStatusChanged?.Invoke("Camera permission is required to view your room in AR.", true);
                };
                Permission.RequestUserPermission(Permission.Camera, callbacks);
            }
#else
            HasCameraPermission = true;
#endif
        }

        public void RequestCameraPermissionManual()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _permissionRequested = false;
#endif
            CheckAndRequestCameraPermission();
        }

        private void HandleARSessionStateChanged(ARSessionStateChangedEventArgs args)
        {
            EvaluateState(args.state);
        }

        private void EvaluateState(ARSessionState state)
        {
#if UNITY_EDITOR
            IsARReady = true;
            OnStatusChanged?.Invoke("Editor Preview Active \u2014 Virtual Floor Ready", false);
#else
            if (!HasCameraPermission)
            {
                IsARReady = false;
                OnStatusChanged?.Invoke("Camera permission required for AR room view.", true);
                return;
            }

            switch (state)
            {
                case ARSessionState.Unsupported:
                    IsARReady = false;
                    OnStatusChanged?.Invoke("ARCore is not supported on this device.", true);
                    break;
                case ARSessionState.Ready:
                case ARSessionState.SessionInitializing:
                    IsARReady = true;
                    OnStatusChanged?.Invoke("Initializing AR camera...", false);
                    break;
                case ARSessionState.SessionTracking:
                    IsARReady = true;
                    OnStatusChanged?.Invoke(string.Empty, false);
                    break;
                default:
                    IsARReady = false;
                    OnStatusChanged?.Invoke("Starting AR camera...", false);
                    break;
            }
#endif
        }
    }
}
