using UnityEngine;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public sealed class Trap : MonoBehaviour
    {
        [SerializeField] private Sprite[] phases;
        [SerializeField] private float phaseOffset;
        [SerializeField] private float rest = 1.5f;
        [SerializeField] private float warning = .6f;
        [SerializeField] private float active = .7f;
        [SerializeField] private int damage = 15;
        private float clock, damagedAt;
        private bool armed;
        private SpriteRenderer picture;

        private void Awake()
        {
            picture = GetComponent<SpriteRenderer>();
            clock = phaseOffset;
            picture.sprite = phases[0];
        }

        private void Update()
        {
            if (!GameManager.Instance.Playing) return;
            float cycle = rest + warning + active;
            clock = Mathf.Repeat(clock + Time.deltaTime, cycle);
            armed = clock >= rest + warning;
            picture.sprite = phases[armed ? 2 : clock >= rest ? 1 : 0];
            picture.color = armed ? new Color(1f, .68f, .61f)
                : clock >= rest ? new Color(1f, .84f, .47f) : Color.white;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!armed || Time.time < damagedAt || !other.TryGetComponent<PlayerController>(out var player)) return;
            if (player.Health.TakeDamage(damage)) damagedAt = Time.time + active;
        }
    }
}
