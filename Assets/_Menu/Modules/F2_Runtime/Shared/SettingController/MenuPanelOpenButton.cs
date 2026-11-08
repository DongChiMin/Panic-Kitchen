using PanicKitchen.Menu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Runtime
{
    /// <summary>Nút bấm mở một panel menu qua MenuPanelEvent (dùng để mở SettingPanel từ scene gameplay).</summary>
    [RequireComponent(typeof(Button))]
    public sealed class MenuPanelOpenButton : MonoBehaviour
    {
        [SerializeField] private MenuPanelEvent panelEvent;

        private void OnEnable() => GetComponent<Button>().onClick.AddListener(Open);
        private void OnDisable() => GetComponent<Button>().onClick.RemoveListener(Open);

        private void Open() => panelEvent.Raise(new MenuPanelCommand(MenuPanelAction.Open));
    }
}
