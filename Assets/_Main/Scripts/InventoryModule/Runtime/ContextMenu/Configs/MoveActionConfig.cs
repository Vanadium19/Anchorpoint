using Zenject;

namespace InventoryModule.ContextMenu.Configs
{
    [System.Serializable]
    public class MoveActionConfig : ActionConfigBase
    {
        public override string ActionType => "Move";

        public override IContextAction Create(DiContainer container, ItemTable item)
        {
            var quickMoveService = container.TryResolve<IQuickMoveService>();
            return new Actions.MoveAction(item, GetDisplayName(), quickMoveService);
        }
    }
}
