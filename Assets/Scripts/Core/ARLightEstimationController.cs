using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARInteriorDesigner
{
    /// <summary>
    /// Applies real-world room lighting estimation from ARCameraManager
    /// to the directional light and ambient light so furniture blends naturally.
    /// </summary>
    public class ARLightEstimationController : MonoBehaviour
    {
        [SerializeField] private ARCameraManager arCameraManager;
        [SerializeField] private Light sceneDirectionalLight;
        [SerializeField] private float defaultIntensity = 1.15f;

        private void OnEnable()
        {
            if (arCameraManager != null)
                arCameraManager.frameReceived += OnCameraFrameReceived;
        }

        private void OnDisable()
        {
            if (arCameraManager != null)
                arCameraManager.frameReceived -= OnCameraFrameReceived;
        }

        private void OnCameraFrameReceived(ARCameraFrameEventArgs args)
        {
            if (sceneDirectionalLight == null)
                return;

            var le = args.lightEstimation;

            if (le.averageBrightness.HasValue)
            {
                float targetIntensity = Mathf.Clamp(le.averageBrightness.Value * 1.4f, 0.55f, 1.85f);
                sceneDirectionalLight.intensity = Mathf.Lerp(sceneDirectionalLight.intensity, targetIntensity, Time.deltaTime * 4f);
            }
            else if (le.mainLightIntensityLumens.HasValue)
            {
                float normalized = Mathf.Clamp(le.mainLightIntensityLumens.Value / 1000f, 0.6f, 1.8f);
                sceneDirectionalLight.intensity = Mathf.Lerp(sceneDirectionalLight.intensity, normalized * defaultIntensity, Time.deltaTime * 4f);
            }

            if (le.colorCorrection.HasValue)
            {
                sceneDirectionalLight.color = Color.Lerp(sceneDirectionalLight.color, le.colorCorrection.Value, Time.deltaTime * 4f);
            }
            else if (le.averageColorTemperature.HasValue)
            {
                Color tempColor = Mathf.CorrelatedColorTemperatureToRGB(Mathf.Clamp(le.averageColorTemperature.Value, 2500f, 8000f));
                sceneDirectionalLight.color = Color.Lerp(sceneDirectionalLight.color, tempColor, Time.deltaTime * 4f);
            }

            if (le.mainLightDirection.HasValue)
            {
                Quaternion targetRot = Quaternion.LookRotation(le.mainLightDirection.Value);
                sceneDirectionalLight.transform.rotation = Quaternion.Slerp(sceneDirectionalLight.transform.rotation, targetRot, Time.deltaTime * 3f);
            }
        }
    }
}
