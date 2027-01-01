using UnityEngine;

namespace CatchUp
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float preferredOrthographicSize = 4.1f;
        [SerializeField, Tooltip("Player offset from viewport center in 1920 × 1080 reference pixels, positive Y up.")]
        private Vector2 viewportOffsetPixels;

        private Camera view;
        private Transform target;

        public void Follow(Transform player, Vector2 offsetPixels)
        {
            target = player;
            viewportOffsetPixels = offsetPixels;
            view = GetComponent<Camera>();
            view.orthographic = true;
            Reframe();
        }

        private void LateUpdate()
        {
            if (target != null)
                Reframe();
        }

        private void Reframe()
        {
            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            float width = 1920f * scale / Mathf.Max(1, Screen.width);
            float height = 820f * scale / Mathf.Max(1, Screen.height);
            float centerY = 0.5f + 30f * scale / Mathf.Max(1, Screen.height);
            view.rect = new Rect((1f - width) * 0.5f, centerY - height * 0.5f, width, height);
            view.ResetAspect();
            Rect bounds = HouseLayoutData.Bounds;
            float aspect = view.aspect;
            float halfHeight = Mathf.Min(preferredOrthographicSize, bounds.height * 0.5f,
                bounds.width * 0.5f / aspect);
            float halfWidth = halfHeight * aspect;
            view.orthographicSize = halfHeight;

            Vector2 offset = new Vector2(viewportOffsetPixels.x * halfWidth / 960f,
                viewportOffsetPixels.y * halfHeight / 540f);
            Vector2 desired = (Vector2)target.position - offset;
            transform.SetPositionAndRotation(new Vector3(
                Mathf.Clamp(desired.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth),
                Mathf.Clamp(desired.y, bounds.yMin + halfHeight, bounds.yMax - halfHeight),
                -10f), Quaternion.identity);
        }
    }
}
