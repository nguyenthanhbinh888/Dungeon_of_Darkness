using UnityEngine;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class ItemPickup : MonoBehaviour
    {
        public enum Kind { Gold, Key, Potion, Stone }

        [SerializeField] private Kind kind;
        [SerializeField, Min(1)] private int value = 1;
        [SerializeField] private AudioClip collected;
        private bool consumed;

        private void OnTriggerEnter2D(Collider2D other) => Collect(other);
        private void OnTriggerStay2D(Collider2D other) => Collect(other);

        private void Collect(Collider2D other)
        {
            if (consumed || !other.GetComponent<PlayerController>()) return;
            consumed = true;
            if (!GameManager.Instance.Collect(kind, value))
            {
                consumed = false;
                return;
            }
            if (collected) AudioSource.PlayClipAtPoint(collected, transform.position, .35f);
            GetComponent<Collider2D>().enabled = false;
            Destroy(gameObject);
        }
    }
}
