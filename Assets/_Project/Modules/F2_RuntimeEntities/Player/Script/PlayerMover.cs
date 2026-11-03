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

        [Header("Dash Settings")]
        [SerializeField] private float dashSpeed = 20f;
        [SerializeField] private float dashDuration = 0.2f;
        [SerializeField] private float dashCooldown = 1.5f;
        private Vector3 dashDirection;
        private float dashEndTime;
        private float nextDashTime;

        public bool IsDashing => Time.time < dashEndTime;

        #region Public Methods
        public void SetMoveDirection(Vector3 moveDirection)
        {
            currentMoveDirection = moveDirection;
        }

        // Hướng dash = hướng đang di chuyển, đứng yên thì dash theo hướng nhìn
        public bool TryStartDash()
        {
            if (IsDashing || Time.time < nextDashTime) return false;

            dashDirection = currentMoveDirection.sqrMagnitude > 0.01f
                ? currentMoveDirection.normalized
                : transform.forward;
            dashEndTime = Time.time + dashDuration;
            nextDashTime = Time.time + dashCooldown;
            return true;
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
            if (IsDashing)
            {
                rb.linearVelocity = new Vector3(
                    dashDirection.x * dashSpeed,
                    rb.linearVelocity.y,
                    dashDirection.z * dashSpeed
                );
                return;
            }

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
            // Khoá xoay trong lúc dash, nhân vật đã quay sẵn theo hướng chạy
            if (IsDashing)
            {
                rb.angularVelocity = Vector3.zero;
                return;
            }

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
