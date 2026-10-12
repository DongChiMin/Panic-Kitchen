using System.Collections.Generic;
using UnityEngine;
using PanicKitchen.Menu.Presentation;
namespace PanicKitchen.Menu.Runtime
{
    public class LeaderBoardController : MonoBehaviour
    {
        [SerializeField] private LeaderBoardView view;

        private void OnEnable()
        { 
            if (view != null && view.BackBtn != null)
                view.BackBtn.onClick.AddListener(OnBackClicked);
        }

        private void OnDisable()
        { 
            if (view != null && view.BackBtn != null)
                view.BackBtn.onClick.RemoveListener(OnBackClicked);
        }

        private void Start()
        { }

        private void LoadLeaderBoard()
        { }

        private void OnBackClicked()
        { 
            gameObject.SetActive(false);
        }
    }

}
