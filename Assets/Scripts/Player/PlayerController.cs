using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(Combat))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private float speed = 4f;
        [SerializeField] private float dashSpeed = 11f;
        [SerializeField] private float dashTime = .17f;
        [SerializeField] private float dashCooldown = .85f;
        [SerializeField] private float attackCooldown = .58f;
        private Rigidbody2D body;
        private ActorAnimation animationView;
        private Combat combat;
        private Vector2 move, dash, facing = Vector2.down;
        private float dashEnd, nextDash;
        private bool dashHeld, attackHeld, interactHeld;

        public Health Health { get; private set; }
        public Interactable Nearby { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            Health = GetComponent<Health>();
            combat = GetComponent<Combat>();
            animationView = GetComponent<ActorAnimation>();
            Health.Hurt += () => Health.InvulnerableUntil = Time.time + .38f;
            Health.Died += () =>
            {
                body.linearVelocity = Vector2.zero;
                GameManager.Instance.Lose();
            };
        }

        private void Start()
        {
            var game = GameManager.Instance;
            Health.Configure(game.MaxHp, game.SavedHp);
        }

        private void Update()
        {
            var game = GameManager.Instance;
            var keyboard = Keyboard.current;
            bool dashPressed = PressedNow(keyboard?.spaceKey.isPressed == true, ref dashHeld);
            bool attackPressed = PressedNow(Mouse.current?.leftButton.isPressed == true, ref attackHeld);
            bool interactPressed = PressedNow(keyboard?.eKey.isPressed == true, ref interactHeld);
            if (!game.Playing || !Health.Alive)
            {
                Nearby = null;
                return;
            }

            if (keyboard == null) return;
            int horizontal = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            int vertical = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            move = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1);
            if (move != Vector2.zero && !animationView.Busy && Time.time >= dashEnd)
            {
                facing = Mathf.Abs(move.x) >= Mathf.Abs(move.y)
                    ? new Vector2(Mathf.Sign(move.x), 0) : new Vector2(0, Mathf.Sign(move.y));
                animationView.Face(facing);
            }

            if (!animationView.Busy && dashPressed && Time.time >= nextDash)
            {
                dash = move != Vector2.zero ? move : facing;
                dashEnd = Time.time + dashTime;
                nextDash = Time.time + dashCooldown;
                Health.InvulnerableUntil = Mathf.Max(Health.InvulnerableUntil, dashEnd);
            }

            if (!animationView.Busy && Time.time >= dashEnd && attackPressed)
                combat.TryAttack(facing, game.Damage, .80f, .72f, attackCooldown);

            Nearby = Interactable.Closest(transform.position);
            if (interactPressed && Nearby) Nearby.Use();
            animationView.Move(move != Vector2.zero || Time.time < dashEnd);
        }

        private static bool PressedNow(bool pressed, ref bool held)
        {
            bool result = pressed && !held;
            held = pressed;
            return result;
        }

        private void FixedUpdate()
        {
            body.linearVelocity = !GameManager.Instance.Playing || !Health.Alive ? Vector2.zero
                : Time.time < dashEnd ? dash * dashSpeed
                : animationView.Busy ? Vector2.zero : move * speed;
        }
    }
}
