using UnityEngine;
using UnityEngine.InputSystem;

namespace Lab1.FSM
{
    /// <summary>
    /// Управление персонажем игрока (WASD / стрелки / левый стик геймпада).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float moveSpeed = 5.4f;
        public float turnSpeed = 960f;
        public float knockbackDamping = 10f;

        CharacterController controller;
        Vector3 knockback;
        float verticalVelocity;

        public Vector3 Velocity { get; private set; }
        public bool InputEnabled { get; set; } = true;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        void Update()
        {
            Vector2 input = InputEnabled ? ReadMoveInput() : Vector2.zero;
            Vector3 move = new Vector3(input.x, 0f, input.y) * moveSpeed;

            if (controller.isGrounded) verticalVelocity = -1f;
            else verticalVelocity += Physics.gravity.y * Time.deltaTime;

            Vector3 total = move + knockback + Vector3.up * verticalVelocity;
            controller.Move(total * Time.deltaTime);
            knockback = Vector3.Lerp(knockback, Vector3.zero, knockbackDamping * Time.deltaTime);

            Velocity = move;

            if (move.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(move), turnSpeed * Time.deltaTime);
            }
        }

        static Vector2 ReadMoveInput()
        {
            Vector2 v = Vector2.zero;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1f;
            }
            var g = Gamepad.current;
            if (g != null) v += g.leftStick.ReadValue();
            return Vector2.ClampMagnitude(v, 1f);
        }

        public void AddKnockback(Vector3 impulse)
        {
            impulse.y = 0f;
            knockback += impulse;
        }

        public void TeleportTo(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            knockback = Vector3.zero;
        }
    }
}
