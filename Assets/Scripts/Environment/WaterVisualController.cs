using UnityEngine;

namespace IslandFishing.Environment
{
    /// <summary>
    /// Applies a reusable WaterProfile and scalable Android quality keywords to any water body renderer.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class WaterVisualController : MonoBehaviour
    {
        [SerializeField] private WaterProfile waterProfile;
        [SerializeField] private WaterQualityTier defaultQuality = WaterQualityTier.High;

        private Renderer _renderer;

        public WaterQualityTier CurrentQuality { get; private set; }

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            ApplyProfile();
            SetQuality(Application.isMobilePlatform ? WaterQualityTier.Medium : defaultQuality);
        }

        public void ApplyProfile()
        {
            if (waterProfile == null || _renderer == null || _renderer.sharedMaterial == null)
                return;

            waterProfile.ApplyToMaterial(_renderer.sharedMaterial);
        }

        public void SetQuality(WaterQualityTier tier)
        {
            CurrentQuality = tier;
            if (_renderer == null || _renderer.sharedMaterial == null)
                return;

            Material mat = _renderer.sharedMaterial;
            mat.DisableKeyword("_WATER_QUALITY_LOW");
            mat.DisableKeyword("_WATER_QUALITY_MEDIUM");
            mat.DisableKeyword("_WATER_QUALITY_HIGH");

            switch (tier)
            {
                case WaterQualityTier.Low:
                    mat.EnableKeyword("_WATER_QUALITY_LOW");
                    break;
                case WaterQualityTier.Medium:
                    mat.EnableKeyword("_WATER_QUALITY_MEDIUM");
                    break;
                case WaterQualityTier.High:
                    mat.EnableKeyword("_WATER_QUALITY_HIGH");
                    break;
            }
        }
    }
}
