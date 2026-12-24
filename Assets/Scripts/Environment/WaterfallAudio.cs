using UnityEngine;

namespace IslandFishing.Environment
{
    /// <summary>
    /// Lightweight procedural 3D spatial waterfall/stream ambience (zero external audio dependencies).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class WaterfallAudio : MonoBehaviour
    {
        [SerializeField] private float volume = 0.24f;
        [SerializeField] private float minDistance = 4f;
        [SerializeField] private float maxDistance = 28f;

        private const int SampleRate = 22050;

        private void Awake()
        {
            AudioSource src = GetComponent<AudioSource>();
            src.clip = CreateWaterfallClip();
            src.loop = true;
            src.volume = volume;
            src.spatialBlend = 1.0f; // 3D positional audio
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = minDistance;
            src.maxDistance = maxDistance;
            src.Play();
        }

        private AudioClip CreateWaterfallClip()
        {
            int samples = SampleRate * 3;
            float[] data = new float[samples];
            float smooth = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = Random.Range(-1f, 1f);
                smooth = Mathf.Lerp(smooth, white, 0.22f);
                float subtleRumble = 0.85f + 0.15f * Mathf.Sin(i / (float)SampleRate * Mathf.PI * 2f);
                data[i] = smooth * subtleRumble * 0.55f;
            }

            AudioClip clip = AudioClip.Create("Procedural_Waterfall", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
