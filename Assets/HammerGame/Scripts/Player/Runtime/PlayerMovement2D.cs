using UnityEngine;
using UnityEngine.InputSystem;

namespace HammerGame.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class PlayerMovement2D : MonoBehaviour
    {
        [Header("移動設定")]
        [SerializeField, Tooltip("プレイヤー移動に使用するInput Systemのアクションです。未設定の場合はWASDキーで移動します。")]
        private InputActionReference moveAction;
        [SerializeField, Min(0f), Tooltip("プレイヤーが1秒間に移動する距離です。値を大きくすると速く移動します。")]
        private float movementSpeed = 5f;

        private Rigidbody2D body;
        private Vector2 moveInput;

        public Vector2 FacingDirection { get; private set; } = Vector2.right;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = false;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void OnEnable()
        {
            moveAction?.action.Enable();
        }

        private void OnDisable()
        {
            moveAction?.action.Disable();
            moveInput = Vector2.zero;
        }

        private void Update()
        {
            moveInput = ReadMoveInput();
            moveInput = Vector2.ClampMagnitude(moveInput, 1f);
            if (moveInput.sqrMagnitude > 0.0001f)
            {
                FacingDirection = moveInput.normalized;
            }
        }

        private void FixedUpdate()
        {
            body.MovePosition(body.position + moveInput * (movementSpeed * Time.fixedDeltaTime));
        }

        private Vector2 ReadMoveInput()
        {
            var actionInput = moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
            var fallbackInput = ReadFallbackInput();
            return actionInput.sqrMagnitude >= fallbackInput.sqrMagnitude ? actionInput : fallbackInput;
        }

        private static Vector2 ReadFallbackInput()
        {
            var keyboardInput = ReadKeyboard();
            var gamepad = Gamepad.current;
            var gamepadInput = gamepad != null ? gamepad.leftStick.ReadValue() : Vector2.zero;
            return gamepadInput.sqrMagnitude > keyboardInput.sqrMagnitude ? gamepadInput : keyboardInput;
        }

        private static Vector2 ReadKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            var x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            var y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
        }
    }
}
