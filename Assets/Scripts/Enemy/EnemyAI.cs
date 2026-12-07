using UnityEngine;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(Combat))]
    public sealed class EnemyAI : MonoBehaviour
    {
        public enum Behaviour { Patrol, Chase, Attack, Return, Dead }

        [SerializeField] private bool boss;
        [SerializeField] private float speed = 2;
        [SerializeField] private float sight = 4;
        [SerializeField] private float loseSight = 6;
        [SerializeField] private float reach = 1.15f;
        [SerializeField] private int damage = 10;
        [SerializeField] private int xp = 10;
        [SerializeField] private ItemPickup drop;
        [SerializeField] private LineRenderer warning;
        private ActorAnimation animationView;
        private Combat combat;
        private Rigidbody2D body;
        private Vector2 home, direction, facing = Vector2.down;
        private float patrolTime, cooldown, strikeAt, recoverAt;
        private int patrolSide = 1;
        private bool secondPhase, shockwave, useShockwave = true;
        private Vector2 waveCenter;
        private const float WaveRadius = 2.55f;

        public bool IsBoss => boss;
        public bool SecondPhase => secondPhase;
        public Health Health { get; private set; }
        public Behaviour Current { get; private set; }

        private void Awake()
        {
            Health = GetComponent<Health>();
            body = GetComponent<Rigidbody2D>();
            animationView = GetComponent<ActorAnimation>();
            combat = GetComponent<Combat>();
            home = body.position;
            Health.Died += Die;
        }

        private void Update()
        {
            var game = GameManager.Instance;
            if (!game.Playing || !Health.Alive || !game.Player || !game.Player.Health.Alive)
            {
                direction = Vector2.zero;
                if (warning && !game.Playing && game.Current != GameManager.State.Paused) warning.enabled = false;
                return;
            }

            if (boss && !secondPhase && Health.Current * 2 <= Health.Max)
            {
                secondPhase = true;
                game.Notify("Orc General nổi giận!");
            }

            Vector2 position = body.position;
            Vector2 toPlayer = (Vector2)game.Player.transform.position - position;
            float distance = toPlayer.magnitude;
            bool visible = distance <= loseSight && !combat.Blocked(game.Player.transform.position);
            if (Current == Behaviour.Attack)
            {
                if (shockwave && Time.time >= strikeAt)
                {
                    shockwave = false;
                    warning.enabled = false;
                    animationView.Attack(.5f);
                    if (Vector2.Distance(waveCenter, game.Player.transform.position) <= WaveRadius && visible)
                        game.Player.Health.TakeDamage(damage);
                }
                if (Time.time >= recoverAt) Current = Behaviour.Chase;
                return;
            }

            if (visible && (Current == Behaviour.Chase || distance <= sight))
            {
                Current = Behaviour.Chase;
                direction = toPlayer.normalized;
                if (distance <= reach + (secondPhase && useShockwave ? .75f : 0))
                {
                    direction = Vector2.zero;
                    if (Time.time >= cooldown) BeginAttack(toPlayer);
                }
            }
            else if (Current != Behaviour.Patrol)
            {
                Current = Behaviour.Return;
                direction = home - position;
                if (direction.sqrMagnitude < .12f)
                {
                    direction = Vector2.zero;
                    Current = Behaviour.Patrol;
                    patrolTime = Time.time + 1;
                }
            }
            else if (!boss)
            {
                var destination = home + Vector2.right * (.75f * patrolSide);
                direction = destination - position;
                if (Time.time < patrolTime || direction.sqrMagnitude < .045f || combat.Blocked(destination))
                {
                    if (Time.time >= patrolTime)
                    {
                        patrolSide = -patrolSide;
                        patrolTime = Time.time + .65f;
                    }
                    direction = Vector2.zero;
                }
            }

            if (direction != Vector2.zero)
            {
                facing = direction;
                animationView.Face(facing);
            }
            animationView.Move(direction != Vector2.zero);
        }

        private void BeginAttack(Vector2 target)
        {
            if (animationView.Busy) return;
            facing = target.sqrMagnitude > .01f ? target.normalized : facing;
            animationView.Face(facing);
            Current = Behaviour.Attack;
            if (secondPhase && useShockwave)
            {
                shockwave = true;
                useShockwave = false;
                waveCenter = body.position;
                strikeAt = Time.time + .8f;
                recoverAt = strikeAt + 1f;
                cooldown = recoverAt;
                for (int i = 0; i < warning.positionCount; i++)
                {
                    float angle = i * Mathf.PI * 2 / warning.positionCount;
                    warning.SetPosition(i, (Vector3)waveCenter + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * WaveRadius);
                }
                warning.enabled = true;
                return;
            }

            useShockwave = true;
            cooldown = Time.time + (boss ? 1.1f : 1.25f);
            recoverAt = Time.time + .58f;
            combat.TryAttack(facing, damage, reach * .55f, reach * .58f, .6f);
        }

        private void FixedUpdate()
        {
            body.linearVelocity = GameManager.Instance.Playing && Health.Alive && !animationView.Busy
                ? direction.normalized * speed * (secondPhase ? 1.28f : 1f) : Vector2.zero;
        }

        private void Die()
        {
            Current = Behaviour.Dead;
            direction = Vector2.zero;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            if (warning) warning.enabled = false;
            var game = GameManager.Instance;
            game.Reward(xp, boss);
            if (drop) Instantiate(drop, transform.position + Vector3.down * .12f, Quaternion.identity);
            if (boss) game.Notify("Orc General đã gục. Hãy nhặt viên đá!");
        }
    }
}
