using System.Collections.Generic;
using UnityEngine;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(Health), typeof(ActorAnimation))]
    public sealed class Combat : MonoBehaviour
    {
        [SerializeField] private LayerMask targets;
        [SerializeField] private LayerMask walls;
        [SerializeField] private AudioClip swing;
        [SerializeField] private AudioClip hit;
        private Health health;
        private ActorAnimation animationView;
        private AudioSource audioSource;
        private Vector2 facing;
        private float radius, offset, readyAt, fallbackHitAt;
        private int damage;
        private bool pending;
        private readonly HashSet<Health> seen = new();

        private void Awake()
        {
            health = GetComponent<Health>();
            animationView = GetComponent<ActorAnimation>();
            audioSource = GetComponent<AudioSource>();
            health.Died += () => pending = false;
        }

        private void Update()
        {
            // Recover the strike if a stalled frame skips the clip's impact event.
            if (pending && Time.time >= fallbackHitAt && GameManager.Instance.Playing)
                ApplyHit();
        }

        public bool TryAttack(Vector2 direction, int amount, float reach, float size, float cooldown)
        {
            if (!health.Alive || !GameManager.Instance.Playing || Time.time < readyAt || pending) return false;
            facing = direction.normalized;
            damage = amount;
            offset = reach;
            radius = size;
            readyAt = Time.time + cooldown;
            fallbackHitAt = Time.time + .37f;
            pending = true;
            animationView.Face(facing);
            animationView.Attack(.5f);
            if (swing) audioSource.PlayOneShot(swing, .46f);
            return true;
        }

        // Called at the impact frame of each directional attack clip.
        public void ApplyHit()
        {
            if (!pending) return;
            pending = false;
            if (!health.Alive || !GameManager.Instance.Playing) return;
            Vector2 origin = transform.position;
            seen.Clear();
            bool connected = false;
            foreach (var contact in Physics2D.OverlapCircleAll(origin + facing * offset, radius, targets))
            {
                var target = contact.GetComponentInParent<Health>();
                if (!target || !seen.Add(target) || Blocked(target.transform.position)) continue;
                connected |= target.TakeDamage(damage);
            }
            if (connected && hit) audioSource.PlayOneShot(hit, .48f);
        }

        public bool Blocked(Vector2 destination) =>
            Physics2D.Linecast(transform.position, destination, walls).collider;
    }
}
