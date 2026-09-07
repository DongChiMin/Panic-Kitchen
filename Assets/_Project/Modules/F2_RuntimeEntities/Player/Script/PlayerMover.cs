using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PanicKitchen.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerMover : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 8f;
        [SerializeField] private float rotateSpeed = 15f;
        [SerializeField] private Rigidbody rb;
        private Vector3 currentMoveDirection;

        #region Public Methods
        public void SetMoveDirection(Vector3 moveDirection)
        {
            currentMoveDirection = moveDirection;
        }
        #endregion

        private void FixedUpdate()
        {
            HandleMovement();
            HandleRotation();
        }

        #region Physics Movement
        private void HandleMovement()
        {
            // Giữ nguyên vận tốc Y hiện tại (để lực hấp dẫn/trọng lực hoạt động bình thường)
            Vector3 targetVelocity = new Vector3(
                currentMoveDirection.x * moveSpeed,
                rb.linearVelocity.y,
                currentMoveDirection.z * moveSpeed
            );

            // Gán trực tiếp Linear Velocity
            rb.linearVelocity = targetVelocity;
        }

        private void HandleRotation()
        {
            if (currentMoveDirection.sqrMagnitude < 0.01f)
            {
                rb.angularVelocity = Vector3.zero;
                return;
            }

            // Tính toán hướng xoay mục tiêu
            Quaternion targetRotation = Quaternion.LookRotation(currentMoveDirection, Vector3.up);
            
            // Xoay mượt bằng MoveRotation của Rigidbody (chuẩn vật lý)
            Quaternion nextRotation = Quaternion.Slerp(rb.rotation, targetRotation, rotateSpeed * Time.fixedDeltaTime);
            rb.MoveRotation(nextRotation);
        }
        #endregion
    }
}
