using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchUp
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        private Rigidbody2D body;
        private bool canMove = true;

        public Vector2 NormalizedHousePosition => HouseLayoutData.Normalize(transform.position);

        public bool CanMove
        {
            get => canMove;
            set
            {
                canMove = value;
                if (!value && body != null)
                    body.linearVelocity = Vector2.zero;
            }
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            GetComponent<CircleCollider2D>().radius = HouseLayoutData.PlayerDiameter * 0.5f;
        }

        private void FixedUpdate()
        {
            body.linearVelocity = CanMove && GameManager.Instance?.IsPaused != true
                ? ReadDirection() * ScavengingRules.MoveSpeed
                : Vector2.zero;
        }

        private void OnDisable() => body.linearVelocity = Vector2.zero;

        internal static Vector2 ReadDirection()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return Vector2.zero;

            int right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0;
            int left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0;
            int up = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0;
            int down = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0;
            return new Vector2(right - left, up - down).normalized;
        }
    }
}
