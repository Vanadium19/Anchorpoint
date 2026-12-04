namespace InventoryModule
{
    public interface IQuickMoveService
    {
        bool CanQuickMove(ItemTable item);
        bool TryQuickMove(ItemTable item);
        bool TryQuickAction(ItemTable item);
    }
}
