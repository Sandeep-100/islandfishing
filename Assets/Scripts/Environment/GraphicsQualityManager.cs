using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IslandFishing.Environment
{
    public enum AndroidQualityTier
    {
        Low,
        Medium,
        High
    }

    /// <summary>
    /// Scalable Android quality preset controller for URP render scale, shadow distance,
    /// and post-processing.
    /// </summary>
    public class GraphicsQualityManager : MonoBehaviour
    {
        [SerializeField] private AndroidQualityTier defaultTier = AndroidQualityTier.High;
        [SerializeField] private UniversalAdditionalCameraData mainCameraData;
        [SerializeField] private Volume globalVolume;

        public AndroidQualityTier CurrentTier { get; private set; }

        private void Awake()
        {
            ApplyQualityTier(Application.isMobilePlatform ? AndroidQualityTier.Medium : defaultTier);
        }

        public void ApplyQualityTier(AndroidQualityTier tier)
        {
            CurrentTier = tier;
            UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

            switch (tier)
            {
                case AndroidQualityTier.Low:
                    if (urp != null)
                    {
                        urp.renderScale = 0.72f;
                        urp.shadowDistance = 38f;
                    }
                    if (mainCameraData != null)
                    {
                        mainCameraData.renderPostProcessing = false;
                        mainCameraData.antialiasing = AntialiasingMode.None;
                    }
                    if (globalVolume != null) globalVolume.enabled = false;
                    break;

                case AndroidQualityTier.Medium:
                    if (urp != null)
                    {
                        urp.renderScale = 0.85f;
                        urp.shadowDistance = 65f;
                    }
                    if (mainCameraData != null)
                    {
                        mainCameraData.renderPostProcessing = true;
                        mainCameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                    }
                    if (globalVolume != null) globalVolume.enabled = true;
                    break;

                case AndroidQualityTier.High:
                    if (urp != null)
                    {
                        urp.renderScale = 1.0f;
                        urp.shadowDistance = 95f;
                    }
                    if (mainCameraData != null)
                    {
                        mainCameraData.renderPostProcessing = true;
                        mainCameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                    }
                    if (globalVolume != null) globalVolume.enabled = true;
                    break;
            }
        }
    }
}
