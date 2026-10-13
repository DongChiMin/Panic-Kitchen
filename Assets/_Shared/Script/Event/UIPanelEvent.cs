using UnityEngine;

namespace DongChiMin.Shared
{
    [CreateAssetMenu(fileName = "OnUIPanelOpened", menuName = "Events/UI/UI Panel Event")]
    public class UIPanelEvent : GameEvent<BasePanel> { }
}