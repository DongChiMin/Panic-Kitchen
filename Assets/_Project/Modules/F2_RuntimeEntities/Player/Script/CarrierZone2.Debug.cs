using System.Collections.Generic;
using PanicKitchen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Player
{
    public partial class CarrierZone2 : MonoBehaviour
    {
        [Header("DEBUG")]
        [SerializeField] private List<GameObject> _debugCarrierObjectsInZone = new List<GameObject>();
        [SerializeField] private GameObject _nearestObjectDebug = null;
    }
}
