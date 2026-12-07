using System;
using UnityEngine;

namespace DungeonOfDarkness
{
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHp = 100;
        public int Max => maxHp;
        public int Current { get; private set; }
        public bool Alive => Current > 0;
        public float InvulnerableUntil { get; set; }
        public event Action Changed;
        public event Action Hurt;
        public event Action Died;

        private void Awake() => Current = maxHp;

        public void Configure(int maximum, int current)
        {
            maxHp = Mathf.Max(1, maximum);
            Current = Mathf.Clamp(current, 0, maxHp);
            Changed?.Invoke();
        }

        public bool TakeDamage(int amount)
        {
            if (amount <= 0 || !Alive || Time.time < InvulnerableUntil ||
                (GameManager.Instance && !GameManager.Instance.Playing)) return false;
            Current = Mathf.Max(0, Current - amount);
            Changed?.Invoke();
            if (Alive) Hurt?.Invoke();
            else Died?.Invoke();
            return true;
        }

        public void Heal(int amount)
        {
            if (!Alive || amount <= 0) return;
            Current += Mathf.Min(amount, maxHp - Current);
            Changed?.Invoke();
        }
    }
}
