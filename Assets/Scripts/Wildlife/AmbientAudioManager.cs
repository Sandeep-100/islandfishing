using IslandFishing.Environment;
using UnityEngine;

namespace IslandFishing.Wildlife
{
    /// <summary>
    /// Lightweight procedural ambient audio manager (zero external audio asset dependencies).
    /// Blends ocean breeze, nighttime crickets, and spaced daytime bird chirps smoothly.
    /// </summary>
    public class AmbientAudioManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private Transform playerTransform;

        [Header("Volume Controls")]
        [Range(0f, 0.5f)] [SerializeField] private float oceanVolume = 0.14f;
        [Range(0f, 0.5f)] [SerializeField] private float cricketsNightVolume = 0.11f;
        [Range(0f, 0.5f)] [SerializeField] private float birdChirpVolume = 0.12f;

        private AudioSource _oceanSource;
        private AudioSource _cricketsSource;
        private AudioSource _chirpSource;
        private AudioClip _chirpClip;

        private float _nextChirpTime;
        private const int SampleRate = 22050;

        private void Awake()
        {
            _oceanSource = CreateLoopSource("OceanAmbience", CreateSoftOceanClip());
            _cricketsSource = CreateLoopSource("CricketsAmbience", CreateCricketsClip());
            _chirpSource = gameObject.AddComponent<AudioSource>();
            _chirpSource.playOnAwake = false;
            _chirpSource.loop = false;
            _chirpSource.spatialBlend = 0f;
            _chirpClip = CreateBirdChirpClip();

            _oceanSource.Play();
            _cricketsSource.Play();
            _nextChirpTime = Time.time + Random.Range(3f, 8f);
        }

        private void Update()
        {
            bool isNight = dayNightCycle != null && dayNightCycle.CurrentPhase == TimePhase.Night;
            bool isTwilight = dayNightCycle != null && (dayNightCycle.CurrentPhase == TimePhase.Dawn || dayNightCycle.CurrentPhase == TimePhase.Sunset);

            float targetOcean = oceanVolume;
            float targetCrickets = isNight ? cricketsNightVolume : (isTwilight ? cricketsNightVolume * 0.45f : 0f);

            _oceanSource.volume = Mathf.Lerp(_oceanSource.volume, targetOcean, Time.deltaTime * 1.5f);
            _cricketsSource.volume = Mathf.Lerp(_cricketsSource.volume, targetCrickets, Time.deltaTime * 1.2f);

            if (!isNight && Time.time >= _nextChirpTime && !_chirpSource.isPlaying)
            {
                _chirpSource.pitch = Random.Range(0.90f, 1.22f);
                _chirpSource.PlayOneShot(_chirpClip, birdChirpVolume * (isTwilight ? 0.65f : 1.0f));
                _nextChirpTime = Time.time + Random.Range(5.5f, 12.5f);
            }
        }

        private AudioSource CreateLoopSource(string label, AudioClip clip)
        {
            GameObject go = new GameObject(label);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = 0f;
            src.spatialBlend = 0f;
            return src;
        }

        private AudioClip CreateSoftOceanClip()
        {
            int samples = SampleRate * 4;
            float[] data = new float[samples];
            float last = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float white = Random.Range(-1f, 1f);
                last = Mathf.Lerp(last, white, 0.04f); // Low-pass soft surf noise
                float waveEnv = 0.55f + 0.45f * Mathf.Sin(t * (Mathf.PI * 2f / 4f));
                data[i] = last * waveEnv * 0.85f;
            }
            AudioClip clip = AudioClip.Create("Procedural_OceanSurf", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateCricketsClip()
        {
            int samples = SampleRate * 2;
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float pulse = Mathf.Sin(t * 24f) > 0.3f ? 1f : 0f;
                float phrase = Mathf.Sin(t * Mathf.PI) > 0.1f ? 1f : 0f;
                data[i] = Mathf.Sin(t * 2f * Mathf.PI * 3900f) * pulse * phrase * 0.12f;
            }
            AudioClip clip = AudioClip.Create("Procedural_Crickets", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateBirdChirpClip()
        {
            int samples = (int)(SampleRate * 0.28f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float n = t / 0.28f;
                float env = Mathf.Sin(n * Mathf.PI);
                float freq = Mathf.Lerp(2100f, 3400f, Mathf.Sin(n * Mathf.PI * 0.8f));
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.25f;
            }
            AudioClip clip = AudioClip.Create("Procedural_BirdChirp", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
