

using System;
using DongChiMin.Shared;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public class LoadingView : BasePanel
    {
        [SerializeField] private Image loadingIcon;
        [SerializeField] private float rolationSpeed = 180f;

        public void Update()
        {
            loadingIcon.transform.Rotate(Vector3.forward * (Time.deltaTime * rolationSpeed));
        }
    }
}