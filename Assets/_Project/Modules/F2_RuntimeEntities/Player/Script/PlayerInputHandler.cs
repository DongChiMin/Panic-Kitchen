using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PanicKitchen.Player
{
    public class PlayerInputHandler : MonoBehaviour
    {
        public Vector2 MovementInput { get; private set; }

        /// <summary>Tab: đổi nhân vật đang điều khiển (chỉ có tác dụng khi người chơi điều khiển nhiều nhân vật).</summary>
        public bool SwitchCharacterPressedThisFrame => Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
        public event Action OnInteractPressed;
        public event Action OnPickDropPressed;
        public event Action OnDashPressed;
        public event Action OnThrowPressed;


        PlayerInputActions inputActions;

        private void Awake()
        {
            inputActions = new PlayerInputActions();
        }

        private void OnEnable()
        {
            inputActions ??= new PlayerInputActions(); // OnEnable có thể chạy trước Awake khi object spawn lại sau lần rời trận
            inputActions.Enable();

            inputActions.Player.Movement.performed += OnMovePerformed;
            inputActions.Player.Movement.canceled += OnMoveCanceled;

            inputActions.Player.Interact.performed += OnInteractPerformed;
            inputActions.Player.PickDrop.performed += OnPickDropPerformed;
            inputActions.Player.Dash.performed += OnDashPerformed;
            inputActions.Player.Throw.performed += OnThrowPerformed;
        }

        private void OnDisable()
        {
            inputActions.Player.Movement.performed -= OnMovePerformed;
            inputActions.Player.Movement.canceled -= OnMoveCanceled;

            inputActions.Player.Interact.performed -= OnInteractPerformed;
            inputActions.Player.PickDrop.performed -= OnPickDropPerformed;
            inputActions.Player.Dash.performed -= OnDashPerformed;
            inputActions.Player.Throw.performed -= OnThrowPerformed;

            inputActions.Disable();
        }

        private void OnMovePerformed(InputAction.CallbackContext ctx) => MovementInput = ctx.ReadValue<Vector2>();
        private void OnMoveCanceled(InputAction.CallbackContext ctx) => MovementInput = Vector2.zero;

        private void OnInteractPerformed(InputAction.CallbackContext ctx) => OnInteractPressed?.Invoke();
        private void OnPickDropPerformed(InputAction.CallbackContext ctx) => OnPickDropPressed?.Invoke();
        private void OnDashPerformed(InputAction.CallbackContext ctx) => OnDashPressed?.Invoke();
        private void OnThrowPerformed(InputAction.CallbackContext ctx) => OnThrowPressed?.Invoke();
    }
}

