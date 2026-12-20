using UnityEngine;

namespace PanicKitchen.Feel
{
    /// <summary>
    /// Đánh dấu một Button chỉ phát tiếng click thường, dù chữ/tên nút khớp từ khoá "quan trọng" (leave/return/start…).
    /// UiButtonSound (khu _Menu) đọc marker này; dùng cho nút chỉ mở hộp xác nhận, tiếng kèn để dành cho nút xác nhận.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlainClickSound : MonoBehaviour { }
}
