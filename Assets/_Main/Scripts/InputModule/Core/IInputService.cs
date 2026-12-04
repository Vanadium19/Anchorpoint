namespace InputModule
{
    public interface IInputService
    {
        bool IsModalUIOpen { get; }

        void Enable();
        void Disable();
        void SetUIMode(bool isActive);
        void SetBuildMode(bool isActive);
        void SetModalUIOpen(bool isOpen);
        bool TryConsumePause();
        void Reset();
    }
}
