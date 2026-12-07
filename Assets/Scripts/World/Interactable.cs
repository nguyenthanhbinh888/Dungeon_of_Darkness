using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Interactable : MonoBehaviour
    {
        public enum Kind { Chest, Exit, ArenaGate }

        [SerializeField] private Kind kind;
        [SerializeField] private Sprite opened;
        [SerializeField] private Sprite[] openFrames;
        [SerializeField] private ItemPickup reward;
        [SerializeField] private AudioClip sound;
        private bool used;

        private static readonly HashSet<Interactable> Active = new();
        public string Prompt => kind == Kind.Chest ? "[ E ]  Mở rương" : "[ E ]  Mở cửa";

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        public static Interactable Closest(Vector2 position)
        {
            Interactable result = null;
            float best = 1.55f * 1.55f;
            foreach (var item in Active)
            {
                if (item.used) continue;
                float distance = ((Vector2)item.transform.position - position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    result = item;
                }
            }
            return result;
        }

        public void Use()
        {
            var game = GameManager.Instance;
            if (used || !game.Playing || !game.Player ||
                Vector2.Distance(game.Player.transform.position, transform.position) >= 1.55f) return;
            if (kind != Kind.Chest && !game.TryOpenDoor()) return;
            used = true;
            if (sound) AudioSource.PlayClipAtPoint(sound, transform.position, .6f);
            StartCoroutine(Open(game));
        }

        private IEnumerator Open(GameManager game)
        {
            var sprite = GetComponent<SpriteRenderer>();
            foreach (var frame in openFrames)
            {
                sprite.sprite = frame;
                yield return new WaitForSeconds(.065f);
            }
            sprite.sprite = opened;
            if (!game.Playing) yield break;
            if (kind == Kind.Exit) game.LeaveStage();
            if (kind == Kind.ArenaGate && TryGetComponent<Collider2D>(out var blocker)) blocker.enabled = false;
            if (reward) Instantiate(reward, transform.position + Vector3.down * .75f, Quaternion.identity);
        }
    }
}
