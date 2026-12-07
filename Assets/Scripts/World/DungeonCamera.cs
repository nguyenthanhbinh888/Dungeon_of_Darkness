using UnityEngine;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(Camera))]
    public sealed class DungeonCamera : MonoBehaviour
    {
        [SerializeField] private Vector2 minimum;
        [SerializeField] private Vector2 maximum;
        private Camera view;

        private void Awake() => view = GetComponent<Camera>();

        private void LateUpdate()
        {
            var player = GameManager.Instance.Player;
            if (!player) return;
            float height = view.orthographicSize;
            float width = height * view.aspect;
            Vector3 target = player.transform.position;
            target.x = Constrain(target.x, minimum.x, maximum.x, width);
            target.y = Constrain(target.y, minimum.y, maximum.y, height);
            target.z = -10;
            transform.position = target;
        }

        private static float Constrain(float value, float min, float max, float halfView) =>
            max - min > halfView * 2 ? Mathf.Clamp(value, min + halfView, max - halfView) : (min + max) * .5f;
    }
}
