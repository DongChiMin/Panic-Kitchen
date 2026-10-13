namespace DongChiMin.Shared
{
    public interface IInteractable
    {
        bool CanInteract { get; }
        void OnStartInteract();
        void OnEndInteract();
    }
}