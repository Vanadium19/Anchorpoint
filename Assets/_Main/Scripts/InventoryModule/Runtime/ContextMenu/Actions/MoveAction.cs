using UtilsModule;

namespace InventoryModule.ContextMenu.Actions
{
    public class MoveAction : ContextActionBase
    {
        private const string TitleKey = "action_move";

        private readonly IQuickMoveService _quickMoveService;

        public MoveAction(ItemTable item, string displayName, IQuickMoveService quickMoveService)
            : base(item, displayName)
        {
            _quickMoveService = quickMoveService;
        }

        public override string DisplayName => DisplayNameOverride ?? LocalizedText.Get(TitleKey);

        public override bool IsAvailable => _quickMoveService != null && Item != null && _quickMoveService.CanQuickMove(Item);

        public override void Execute()
        {
            _quickMoveService?.TryQuickMove(Item);
        }
    }
}
