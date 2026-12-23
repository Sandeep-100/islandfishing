using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandFishing.Environment
{
    public enum TimePhase
    {
        Dawn,
        Day,
        Sunset,
        Night
    }

    /// <summary>
    /// Smooth, Android-friendly day/night cycle controlling sun, moon, ambient trilight,
    /// procedural sky & clouds, atmospheric horizon haze, water sky-reflections, forest god rays, and stars.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [Header("Cycle Timing")]
        [Min(10f)]
        [SerializeField] private float dayDurationSeconds = 240f;
        [Range(0f, 24f)]
        [SerializeField] private float startingHour = 10.5f;
        [SerializeField] private bool pauseTime;

        [Header("Phase Hours")]
        [SerializeField] private float sunriseStartHour = 5.5f;
        [SerializeField] private float dayStartHour = 7.8f;
        [SerializeField] private float sunsetStartHour = 16.8f;
        [SerializeField] private float nightStartHour = 19.6f;

        [Header("Lights")]
        [SerializeField] private Light sunLight;
        [SerializeField] private Light moonLight;
        [SerializeField] private float maxSunIntensity = 1.45f;
        [SerializeField] private float maxMoonIntensity = 0.36f;
        [SerializeField] private float sunYawAngle = -38f;

        [Header("Sun & Moon Colors")]
        [SerializeField] private Color daySunColor = new Color(1.0f, 0.96f, 0.88f);
        [SerializeField] private Color goldenHourSunColor = new Color(1.0f, 0.64f, 0.36f);
        [SerializeField] private Color moonColor = new Color(0.62f, 0.78f, 1.0f);

        [Header("Sky & Cloud Palette")]
        [SerializeField] private Color dayZenith = new Color(0.14f, 0.44f, 0.84f);
        [SerializeField] private Color sunsetZenith = new Color(0.32f, 0.24f, 0.52f); // Lavender-twilight
        [SerializeField] private Color nightZenith = new Color(0.03f, 0.06f, 0.14f);

        [SerializeField] private Color dayHorizon = new Color(0.70f, 0.87f, 0.98f);
        [SerializeField] private Color sunsetHorizon = new Color(0.98f, 0.56f, 0.46f); // Warm coral-pink
        [SerializeField] private Color nightHorizon = new Color(0.09f, 0.14f, 0.26f);

        [SerializeField] private Color dayCloud = new Color(1.0f, 0.98f, 0.95f);
        [SerializeField] private Color sunsetCloud = new Color(1.0f, 0.74f, 0.62f);
        [SerializeField] private Color nightCloud = new Color(0.20f, 0.26f, 0.40f);

        [Header("Ambient Trilight")]
        [SerializeField] private Color daySkyAmbient = new Color(0.56f, 0.76f, 0.95f);
        [SerializeField] private Color sunsetSkyAmbient = new Color(0.72f, 0.48f, 0.58f);
        [SerializeField] private Color nightSkyAmbient = new Color(0.16f, 0.23f, 0.40f);

        [SerializeField] private Color dayEquatorAmbient = new Color(0.68f, 0.72f, 0.66f);
        [SerializeField] private Color sunsetEquatorAmbient = new Color(0.80f, 0.54f, 0.42f);
        [SerializeField] private Color nightEquatorAmbient = new Color(0.13f, 0.18f, 0.30f);

        [SerializeField] private Color dayGroundAmbient = new Color(0.36f, 0.34f, 0.28f);
        [SerializeField] private Color nightGroundAmbient = new Color(0.08f, 0.11f, 0.17f);

        [Header("Atmospheric Haze")]
        [SerializeField] private bool useAtmosphericHaze = true;
        [SerializeField] private float dayFogDensity = 0.0022f;
        [SerializeField] private float sunsetFogDensity = 0.0032f;
        [SerializeField] private float nightFogDensity = 0.0028f;

        [Header("Linked Scene Elements")]
        [SerializeField] private Renderer starDomeRenderer;
        [SerializeField] private Renderer[] waterRenderers;
        [SerializeField] private Renderer[] lightShaftRenderers;
        [SerializeField] private Transform lightShaftRoot;

        public event Action<float, TimePhase> OnTimeUpdated;

        public float CurrentHour { get; private set; }
        public int DayNumber { get; private set; } = 1;
        public TimePhase CurrentPhase { get; private set; } = TimePhase.Day;

        private Material _runtimeSkybox;
        private MaterialPropertyBlock _starBlock;
        private MaterialPropertyBlock _waterBlock;
        private MaterialPropertyBlock _shaftBlock;
        private int _lastBroadcastMinute = -1;

        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private static readonly int ZenithColorId = Shader.PropertyToID("_ZenithColor");
        private static readonly int HorizonColorId = Shader.PropertyToID("_HorizonColor");
        private static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
        private static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        private static readonly int SunGlowColorId = Shader.PropertyToID("_SunGlowColor");
        private static readonly int CloudColorId = Shader.PropertyToID("_CloudColor");
        private static readonly int CloudShadowColorId = Shader.PropertyToID("_CloudShadowColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SkyReflectColorId = Shader.PropertyToID("_SkyReflectColor");
        private static readonly int ShaftColorId = Shader.PropertyToID("_Color");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        private void Awake()
        {
            CurrentHour = Mathf.Repeat(startingHour, 24f);
            _starBlock = new MaterialPropertyBlock();
            _waterBlock = new MaterialPropertyBlock();
            _shaftBlock = new MaterialPropertyBlock();

            if (RenderSettings.skybox != null)
            {
                _runtimeSkybox = new Material(RenderSettings.skybox);
                RenderSettings.skybox = _runtimeSkybox;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            ApplyLightingForHour(CurrentHour);
            BroadcastTimeIfChanged(force: true);
        }

        private void OnDestroy()
        {
            if (_runtimeSkybox != null)
                Destroy(_runtimeSkybox);
        }

        private void Update()
        {
            if (!pauseTime && dayDurationSeconds > 0f)
            {
                float hoursPerSecond = 24f / dayDurationSeconds;
                CurrentHour += hoursPerSecond * Time.deltaTime;
                if (CurrentHour >= 24f)
                {
                    CurrentHour -= 24f;
                    DayNumber++;
                }
            }

            ApplyLightingForHour(CurrentHour);
            BroadcastTimeIfChanged(force: false);
        }

        public void SetHour(float hour)
        {
            CurrentHour = Mathf.Repeat(hour, 24f);
            ApplyLightingForHour(CurrentHour);
            BroadcastTimeIfChanged(force: true);
        }

        private void ApplyLightingForHour(float hour)
        {
            float dayFactor;
            float twilightFactor = 0f;

            if (hour >= dayStartHour && hour < sunsetStartHour)
            {
                dayFactor = 1f;
                CurrentPhase = TimePhase.Day;
            }
            else if (hour >= sunriseStartHour && hour < dayStartHour)
            {
                float t = Mathf.InverseLerp(sunriseStartHour, dayStartHour, hour);
                dayFactor = Mathf.SmoothStep(0f, 1f, t);
                twilightFactor = Mathf.Sin(t * Mathf.PI);
                CurrentPhase = TimePhase.Dawn;
            }
            else if (hour >= sunsetStartHour && hour < nightStartHour)
            {
                float t = Mathf.InverseLerp(sunsetStartHour, nightStartHour, hour);
                dayFactor = Mathf.SmoothStep(1f, 0f, t);
                twilightFactor = Mathf.Sin(t * Mathf.PI);
                CurrentPhase = TimePhase.Sunset;
            }
            else
            {
                dayFactor = 0f;
                CurrentPhase = TimePhase.Night;
            }

            // Sun rotation & golden-hour color
            float sunNormalized = Mathf.InverseLerp(sunriseStartHour, nightStartHour, hour);
            float sunPitch = Mathf.Lerp(10f, 170f, sunNormalized);
            Color currentSunColor = Color.Lerp(daySunColor, goldenHourSunColor, twilightFactor);

            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(sunPitch, sunYawAngle, 0f);
                sunLight.color = currentSunColor;
                float sunArc = Mathf.Clamp01(Mathf.Sin(sunNormalized * Mathf.PI) * 1.45f);
                sunLight.intensity = maxSunIntensity * dayFactor * (hour >= sunriseStartHour && hour <= nightStartHour ? Mathf.Max(0.30f, sunArc) : 0f);
            }

            // Moon light at night
            if (moonLight != null)
            {
                float moonFactor = 1f - dayFactor;
                moonLight.transform.rotation = Quaternion.Euler(46f, sunYawAngle + 180f, 0f);
                moonLight.color = moonColor;
                moonLight.intensity = maxMoonIntensity * moonFactor;
            }

            // Sky palette
            Color zenith = Color.Lerp(nightZenith, dayZenith, dayFactor);
            zenith = Color.Lerp(zenith, sunsetZenith, twilightFactor * 0.85f);

            Color horizon = Color.Lerp(nightHorizon, dayHorizon, dayFactor);
            horizon = Color.Lerp(horizon, sunsetHorizon, twilightFactor * 0.90f);

            Color cloudCol = Color.Lerp(nightCloud, dayCloud, dayFactor);
            cloudCol = Color.Lerp(cloudCol, sunsetCloud, twilightFactor * 0.85f);

            Color cloudShadow = Color.Lerp(nightZenith * 1.5f, new Color(0.62f, 0.74f, 0.88f), dayFactor);
            cloudShadow = Color.Lerp(cloudShadow, new Color(0.62f, 0.40f, 0.50f), twilightFactor * 0.75f);

            // Ambient trilight
            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(nightSkyAmbient, daySkyAmbient, dayFactor), sunsetSkyAmbient, twilightFactor * 0.65f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(nightEquatorAmbient, dayEquatorAmbient, dayFactor), sunsetEquatorAmbient, twilightFactor * 0.70f);
            RenderSettings.ambientGroundColor = Color.Lerp(nightGroundAmbient, dayGroundAmbient, dayFactor);

            // Horizon haze fog
            if (useAtmosphericHaze)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = horizon;
                float fogDens = Mathf.Lerp(nightFogDensity, dayFogDensity, dayFactor);
                RenderSettings.fogDensity = Mathf.Lerp(fogDens, sunsetFogDensity, twilightFactor * 0.7f);
            }

            // Procedural skybox
            if (_runtimeSkybox != null)
            {
                if (_runtimeSkybox.HasProperty(ZenithColorId)) _runtimeSkybox.SetColor(ZenithColorId, zenith);
                if (_runtimeSkybox.HasProperty(HorizonColorId)) _runtimeSkybox.SetColor(HorizonColorId, horizon);
                if (_runtimeSkybox.HasProperty(GroundColorId)) _runtimeSkybox.SetColor(GroundColorId, horizon * 0.55f);
                if (_runtimeSkybox.HasProperty(SunColorId)) _runtimeSkybox.SetColor(SunColorId, currentSunColor);
                if (_runtimeSkybox.HasProperty(SunGlowColorId)) _runtimeSkybox.SetColor(SunGlowColorId, Color.Lerp(goldenHourSunColor, new Color(1.0f, 0.48f, 0.34f), twilightFactor));
                if (_runtimeSkybox.HasProperty(CloudColorId)) _runtimeSkybox.SetColor(CloudColorId, cloudCol);
                if (_runtimeSkybox.HasProperty(CloudShadowColorId)) _runtimeSkybox.SetColor(CloudShadowColorId, cloudShadow);
                if (_runtimeSkybox.HasProperty(ExposureId))
                {
                    float exposure = Mathf.Lerp(0.45f, 1.05f, dayFactor);
                    exposure = Mathf.Lerp(exposure, 0.96f, twilightFactor * 0.5f);
                    _runtimeSkybox.SetFloat(ExposureId, exposure);
                }
            }

            // Sync water sky-reflection tint
            if (waterRenderers != null && waterRenderers.Length > 0)
            {
                Color reflectTint = Color.Lerp(horizon, zenith, 0.32f);
                _waterBlock.SetColor(SkyReflectColorId, reflectTint);
                for (int i = 0; i < waterRenderers.Length; i++)
                {
                    if (waterRenderers[i] != null)
                        waterRenderers[i].SetPropertyBlock(_waterBlock);
                }
            }

            // Forest God Rays / Light Shafts (strongest in morning/golden hour, off at night)
            if (lightShaftRenderers != null && lightShaftRenderers.Length > 0)
            {
                float shaftIntensity = Mathf.Clamp01(dayFactor * 0.45f + twilightFactor * 0.65f);
                bool showShafts = shaftIntensity > 0.05f;
                if (lightShaftRoot != null)
                {
                    lightShaftRoot.gameObject.SetActive(showShafts);
                }
                if (showShafts)
                {
                    Color shaftColor = Color.Lerp(new Color(1f, 0.94f, 0.76f, 0.14f), new Color(1f, 0.68f, 0.40f, 0.18f), twilightFactor);
                    _shaftBlock.SetColor(ShaftColorId, shaftColor);
                    _shaftBlock.SetFloat(IntensityId, shaftIntensity);
                    for (int i = 0; i < lightShaftRenderers.Length; i++)
                    {
                        if (lightShaftRenderers[i] != null)
                            lightShaftRenderers[i].SetPropertyBlock(_shaftBlock);
                    }
                }
            }

            // Stars fade in smoothly at night
            if (starDomeRenderer != null)
            {
                float starAlpha = Mathf.Clamp01(1f - dayFactor * 1.45f);
                bool showStars = starAlpha > 0.02f;
                starDomeRenderer.gameObject.SetActive(showStars);
                if (showStars)
                {
                    _starBlock.SetColor(BaseColorId, new Color(0.92f, 0.96f, 1.0f, starAlpha));
                    starDomeRenderer.SetPropertyBlock(_starBlock);
                }
            }
        }

        private void BroadcastTimeIfChanged(bool force)
        {
            int totalMinutes = Mathf.FloorToInt(CurrentHour * 60f);
            if (!force && totalMinutes == _lastBroadcastMinute)
                return;

            _lastBroadcastMinute = totalMinutes;
            OnTimeUpdated?.Invoke(CurrentHour, CurrentPhase);
        }
    }
}
