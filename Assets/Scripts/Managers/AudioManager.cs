using UnityEngine;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioManager : MonoBehaviour
    {
        private const string VolumeKey = "DungeonOfDarkness.Volume";
        public static float Volume => PlayerPrefs.GetFloat(VolumeKey, .75f);

        private void Awake()
        {
            AudioListener.volume = Volume;
            var source = GetComponent<AudioSource>();
            source.clip = CreateAmbience();
            source.Play();
        }

        public static void SetVolume(float value)
        {
            AudioListener.volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
            PlayerPrefs.Save();
        }

        // A loop of low drone tones for the dungeon. Event sounds are the supplied Kenney clips.
        private static AudioClip CreateAmbience()
        {
            const int sampleRate = 22050;
            const int duration = 8;
            var samples = new float[sampleRate * duration];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / sampleRate;
                float pulse = .55f + .21f * Mathf.Sin(2 * Mathf.PI * time / duration);
                samples[i] = pulse * (.13f * Tone(time, 55) + .07f * Tone(time, 82.5f)
                    + .045f * Tone(time, 110.25f) + .024f * Tone(time, 164.75f));
            }
            var clip = AudioClip.Create("Dungeon ambience", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Tone(float time, float frequency) => Mathf.Sin(2 * Mathf.PI * time * frequency);
    }
}
