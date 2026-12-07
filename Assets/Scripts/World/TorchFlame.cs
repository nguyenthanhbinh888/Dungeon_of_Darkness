using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Light2D))]
    public sealed class TorchFlame : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        private SpriteRenderer picture;
        private Light2D lightSource;
        private float phase, intensity;

        private void Awake()
        {
            picture = GetComponent<SpriteRenderer>();
            lightSource = GetComponent<Light2D>();
            intensity = lightSource.intensity;
            phase = transform.position.x * 1.13f;
        }

        private void Update()
        {
            float clock = Time.time + phase;
            picture.sprite = frames[Mathf.FloorToInt(Mathf.Repeat(clock * 7, frames.Length))];
            lightSource.intensity = intensity * (1f + Mathf.Sin(clock * 4.8f) * .095f);
        }
    }
}
