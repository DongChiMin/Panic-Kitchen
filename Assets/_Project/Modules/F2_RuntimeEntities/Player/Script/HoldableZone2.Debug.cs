using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Player
{
    /// <summary>
    /// Trả về IHoldable đầu tiên được phát hiện trong danh sách các Holdable trong vùng
    /// </summary>
    public partial class HoldableZone2 : MonoBehaviour
    {
        [Header("DEBUG")]
        [SerializeField] private List<GameObject> _debugHoldableObjectsInZone = new List<GameObject>();
        [SerializeField] private GameObject _nearestObjectDebug = null;
    }
}
