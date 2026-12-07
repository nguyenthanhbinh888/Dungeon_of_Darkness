using UnityEngine;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(Animator), typeof(Health), typeof(SpriteRenderer))]
    public sealed class ActorAnimation : MonoBehaviour
    {
        private Animator animator;
        private SpriteRenderer picture;
        private Health health;
        private int direction;
        private float lockedUntil;
        private string playing;

        public bool Busy => Time.time < lockedUntil;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            picture = GetComponent<SpriteRenderer>();
            health = GetComponent<Health>();
            health.Hurt += OnHurt;
            health.Died += OnDeath;
        }

        private void LateUpdate() => picture.sortingOrder = 500 - Mathf.RoundToInt(transform.position.y * 8f);

        public void Face(Vector2 facing)
        {
            if (facing == Vector2.zero) return;
            direction = Mathf.Abs(facing.x) >= Mathf.Abs(facing.y)
                ? (facing.x > 0 ? 2 : 1) : (facing.y > 0 ? 3 : 0);
        }

        public void Move(bool moving)
        {
            if (health.Alive && !Busy) Play(moving ? "Run" : "Idle");
        }

        public void Attack(float duration)
        {
            lockedUntil = Time.time + duration;
            Play("Attack", true);
        }

        private void OnHurt()
        {
            if (Busy) return;
            lockedUntil = Time.time + .23f;
            Play("Hurt", true);
        }

        private void OnDeath() => Play("Death", true);

        private void Play(string action, bool restart = false)
        {
            var state = action + direction;
            if (restart || state != playing) animator.Play(state, 0, 0);
            playing = state;
        }
    }
}
