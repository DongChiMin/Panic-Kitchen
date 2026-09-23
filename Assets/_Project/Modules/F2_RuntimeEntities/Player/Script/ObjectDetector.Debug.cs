using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Player
{
    /// <summary>
    /// Trả về ICarrier đầu tiên được phát hiện trong danh sách các Carrier trong vùng
    /// </summary>
    public partial class ObjectDetector : MonoBehaviour
    {
        [Header("DEBUG")]
        [SerializeField] private List<GameObject> _debugCarrierObjectsInZone = new List<GameObject>();
        [SerializeField] private GameObject _nearestObjectDebug = null;
    }
}
