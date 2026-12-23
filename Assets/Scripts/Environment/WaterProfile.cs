using UnityEngine;

namespace IslandFishing.Environment
{
    public enum WaterQualityTier
    {
        Low,
        Medium,
        High
    }

    /// <summary>
    /// Reusable water visual profile for oceans, ponds, lakes, and future water bodies.
    /// </summary>
    [CreateAssetMenu(fileName = "WaterProfile_New", menuName = "IslandFishing/Water Profile")]
    public class WaterProfile : ScriptableObject
    {
        [Header("Colors")]
        public Color shallowColor = new Color(0.16f, 0.80f, 0.78f, 0.56f);
        public Color deepColor = new Color(0.03f, 0.22f, 0.44f, 0.96f);
        public Color foamColor = new Color(0.95f, 0.99f, 1.0f, 0.86f);

        [Header("Depth & Shoreline")]
        [Range(0.05f, 3.0f)] public float absorptionRate = 0.42f;
        [Range(0.05f, 2.0f)] public float shoreFadeDistance = 0.55f;
        [Range(0.05f, 3.5f)] public float foamDistance = 1.15f;

        [Header("Waves")]
        [Range(0f, 3.0f)] public float waveSpeed = 0.65f;
        [Range(0.02f, 4.0f)] public float waveScale = 0.22f;
        [Range(0f, 0.6f)] public float waveHeight = 0.14f;
        [Range(0f, 1.5f)] public float normalStrength = 0.42f;

        [Header("Reflections & Highlights")]
        [Range(1f, 8f)] public float fresnelPower = 4.0f;
        [Range(0f, 1f)] public float reflectionStrength = 0.65f;
        [Range(0f, 1f)] public float probeBlend = 0.45f;
        [Range(16f, 512f)] public float specularPower = 220f;
        [Range(0f, 4f)] public float specularIntensity = 1.85f;
        [Range(0f, 2.5f)] public float sparkleStrength = 0.90f;

        [Header("Caustics")]
        [Range(0f, 1.5f)] public float causticsStrength = 0.36f;
        [Range(0.05f, 3f)] public float causticsScale = 0.65f;

        public void ApplyToMaterial(Material mat)
        {
            if (mat == null) return;
            mat.SetColor("_ShallowColor", shallowColor);
            mat.SetColor("_DeepColor", deepColor);
            mat.SetColor("_FoamColor", foamColor);
            mat.SetFloat("_AbsorptionRate", absorptionRate);
            mat.SetFloat("_ShoreFadeDistance", shoreFadeDistance);
            mat.SetFloat("_FoamDistance", foamDistance);
            mat.SetFloat("_WaveSpeed", waveSpeed);
            mat.SetFloat("_WaveScale", waveScale);
            mat.SetFloat("_WaveHeight", waveHeight);
            mat.SetFloat("_NormalStrength", normalStrength);
            mat.SetFloat("_FresnelPower", fresnelPower);
            mat.SetFloat("_ReflectionStrength", reflectionStrength);
            mat.SetFloat("_ProbeBlend", probeBlend);
            mat.SetFloat("_SpecularPower", specularPower);
            mat.SetFloat("_SpecularIntensity", specularIntensity);
            mat.SetFloat("_SparkleStrength", sparkleStrength);
            mat.SetFloat("_CausticsStrength", causticsStrength);
            mat.SetFloat("_CausticsScale", causticsScale);
        }
    }
}
