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
    /// skybox exposure, and a lightweight star dome.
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
        [SerializeField] private float dayStartHour = 7.5f;
        [SerializeField] private float sunsetStartHour = 17.5f;
        [SerializeField] private float nightStartHour = 19.5f;

        [Header("Lights")]
        [SerializeField] private Light sunLight;
        [SerializeField] private Light moonLight;
        [SerializeField] private float maxSunIntensity = 1.25f;
        [SerializeField] private float maxMoonIntensity = 0.34f;
        [SerializeField] private float sunYawAngle = -38f;

        [Header("Sun Colors")]
        [SerializeField] private Color daySunColor = new Color(1.0f, 0.95f, 0.85f);
        [SerializeField] private Color sunriseSunsetSunColor = new Color(1.0f, 0.62f, 0.38f);
        [SerializeField] private Color moonColor = new Color(0.62f, 0.76f, 0.96f);

        [Header("Ambient Colors (Trilight)")]
        [SerializeField] private Color daySkyAmbient = new Color(0.64f, 0.82f, 0.96f);
        [SerializeField] private Color sunsetSkyAmbient = new Color(0.74f, 0.56f, 0.62f);
        [SerializeField] private Color nightSkyAmbient = new Color(0.18f, 0.25f, 0.42f);

        [SerializeField] private Color dayEquatorAmbient = new Color(0.77f, 0.79f, 0.71f);
        [SerializeField] private Color sunsetEquatorAmbient = new Color(0.78f, 0.58f, 0.44f);
        [SerializeField] private Color nightEquatorAmbient = new Color(0.16f, 0.22f, 0.34f);

        [SerializeField] private Color dayGroundAmbient = new Color(0.46f, 0.43f, 0.37f);
        [SerializeField] private Color nightGroundAmbient = new Color(0.10f, 0.13f, 0.20f);

        [Header("Skybox & Stars")]
        [SerializeField] private float daySkyboxExposure = 1.15f;
        [SerializeField] private float sunsetSkyboxExposure = 0.92f;
        [SerializeField] private float nightSkyboxExposure = 0.32f;
        [SerializeField] private Color daySkyTint = new Color(0.50f, 0.50f, 0.50f);
        [SerializeField] private Color sunsetSkyTint = new Color(0.68f, 0.48f, 0.42f);
        [SerializeField] private Color nightSkyTint = new Color(0.14f, 0.20f, 0.36f);
        [SerializeField] private Renderer starDomeRenderer;

        public event Action<float, TimePhase> OnTimeUpdated;

        public float CurrentHour { get; private set; }
        public int DayNumber { get; private set; } = 1;
        public TimePhase CurrentPhase { get; private set; } = TimePhase.Day;

        private Material _runtimeSkybox;
        private MaterialPropertyBlock _starBlock;
        private int _lastBroadcastMinute = -1;
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private static readonly int SkyTintId = Shader.PropertyToID("_SkyTint");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            CurrentHour = Mathf.Repeat(startingHour, 24f);
            _starBlock = new MaterialPropertyBlock();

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
            {
                Destroy(_runtimeSkybox);
            }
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
            // Compute smooth blend weights: dayFactor (0=night, 1=full day) & twilightFactor (sunrise/sunset warmth)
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

            // Sun rotation & light
            float sunNormalized = Mathf.InverseLerp(sunriseStartHour, nightStartHour, hour);
            float sunPitch = Mathf.Lerp(5f, 175f, sunNormalized);
            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(sunPitch, sunYawAngle, 0f);
                sunLight.color = Color.Lerp(daySunColor, sunriseSunsetSunColor, twilightFactor);
                float sunArc = Mathf.Clamp01(Mathf.Sin(sunNormalized * Mathf.PI) * 1.35f);
                sunLight.intensity = maxSunIntensity * dayFactor * (hour >= sunriseStartHour && hour <= nightStartHour ? Mathf.Max(0.25f, sunArc) : 0f);
            }

            // Subtle moon light opposite the sun at night
            if (moonLight != null)
            {
                float moonFactor = 1f - dayFactor;
                moonLight.transform.rotation = Quaternion.Euler(48f, sunYawAngle + 180f, 0f);
                moonLight.color = moonColor;
                moonLight.intensity = maxMoonIntensity * moonFactor;
            }

            // Ambient trilight
            Color skyAmb = Color.Lerp(nightSkyAmbient, daySkyAmbient, dayFactor);
            skyAmb = Color.Lerp(skyAmb, sunsetSkyAmbient, twilightFactor * 0.65f);

            Color eqAmb = Color.Lerp(nightEquatorAmbient, dayEquatorAmbient, dayFactor);
            eqAmb = Color.Lerp(eqAmb, sunsetEquatorAmbient, twilightFactor * 0.70f);

            Color grAmb = Color.Lerp(nightGroundAmbient, dayGroundAmbient, dayFactor);

            RenderSettings.ambientSkyColor = skyAmb;
            RenderSettings.ambientEquatorColor = eqAmb;
            RenderSettings.ambientGroundColor = grAmb;

            // Skybox exposure & tint
            if (_runtimeSkybox != null)
            {
                float exposure = Mathf.Lerp(nightSkyboxExposure, daySkyboxExposure, dayFactor);
                exposure = Mathf.Lerp(exposure, sunsetSkyboxExposure, twilightFactor * 0.55f);
                if (_runtimeSkybox.HasProperty(ExposureId))
                {
                    _runtimeSkybox.SetFloat(ExposureId, exposure);
                }

                if (_runtimeSkybox.HasProperty(SkyTintId))
                {
                    Color tint = Color.Lerp(nightSkyTint, daySkyTint, dayFactor);
                    tint = Color.Lerp(tint, sunsetSkyTint, twilightFactor * 0.75f);
                    _runtimeSkybox.SetColor(SkyTintId, tint);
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
