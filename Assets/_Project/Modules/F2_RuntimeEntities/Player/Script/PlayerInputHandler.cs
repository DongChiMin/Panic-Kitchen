using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PanicKitchen.Player
{
    public class PlayerInputHandler : MonoBehaviour
    {
        public Vector2 MovementInput { get; private set; }
        public event Action OnInteractPressed;
        public event Action OnPickDropPressed;

        
        PlayerInputActions inputActions;

        private void Awake()
        {
            inputActions = new PlayerInputActions();
        }

        private void OnEnable()
        {
            inputActions.Enable();

            inputActions.Player.Movement.performed += OnMovePerformed;
            inputActions.Player.Movement.canceled += OnMoveCanceled;

            inputActions.Player.Interact.performed += OnInteractPerformed;
            inputActions.Player.PickDrop.performed += OnPickDropPerformed;
        }

        private void OnDisable()
        {
            inputActions.Player.Movement.performed -= OnMovePerformed;
            inputActions.Player.Movement.canceled -= OnMoveCanceled;

            inputActions.Player.Interact.performed -= OnInteractPerformed;
            inputActions.Player.PickDrop.performed -= OnPickDropPerformed;

            inputActions.Disable();
        }

        private void OnMovePerformed(InputAction.CallbackContext ctx) => MovementInput = ctx.ReadValue<Vector2>();
        private void OnMoveCanceled(InputAction.CallbackContext ctx) => MovementInput = Vector2.zero;

        private void OnInteractPerformed(InputAction.CallbackContext ctx) => OnInteractPressed?.Invoke();
        private void OnPickDropPerformed(InputAction.CallbackContext ctx) => OnPickDropPressed?.Invoke();
    }
}

