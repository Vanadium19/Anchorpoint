using System.Collections.Generic;
using UnityEngine;

namespace InventoryModule
{
    public sealed class QuickMoveService : IQuickMoveService
    {
        private readonly IInventoryManager _inventoryManager;
        private readonly IEquipmentSlotService _slotService;
        private readonly ExternalUIManager _externalUIManager;
        private readonly IGridService _gridService;

        public QuickMoveService(
            IInventoryManager inventoryManager,
            IEquipmentSlotService slotService,
            ExternalUIManager externalUIManager,
            IGridService gridService)
        {
            _inventoryManager = inventoryManager;
            _slotService = slotService;
            _externalUIManager = externalUIManager;
            _gridService = gridService;
        }

        public bool CanQuickMove(ItemTable item) => TryResolveTarget(item, out _, out _);

        public bool TryQuickMove(ItemTable item)
        {
            if (!TryResolveTarget(item, out var targetGrids, out var targetSlot))
                return false;

            if (targetSlot != null)
                return TryEquip(item, targetSlot);

            if (targetGrids == null || targetGrids.Count == 0)
                return false;

            if (!CanMoveToGrids(item, targetGrids))
                return false;

            var equippedSlot = _slotService != null ? _slotService.GetSlotForItem(item) : null;

            if (equippedSlot != null)
            {
                _slotService.Unequip(equippedSlot);

                if (MoveToGrids(item, targetGrids))
                    return true;

                _slotService.TryEquip(equippedSlot, item);
                return false;
            }

            return MoveToGrids(item, targetGrids);
        }

        public bool TryQuickAction(ItemTable item)
        {
            if (item == null || item.ItemDataSo == null)
                return false;

            var equippedSlot = _slotService != null ? _slotService.GetSlotForItem(item) : null;

            if (equippedSlot != null)
                return TryMoveEquippedItem(item, equippedSlot);

            if (item.ItemDataSo.IsEquippable)
            {
                var targetSlot = FindAvailableSlot(item);

                if (targetSlot != null && TryEquip(item, targetSlot))
                    return true;
            }

            return TryQuickMove(item);
        }

        private bool TryMoveEquippedItem(ItemTable item, EquipmentSlot equippedSlot)
        {
            var externalGrids = GetExternalGrids();

            if (externalGrids.Count > 0 && CanMoveToGrids(item, externalGrids))
                return UnequipAndMove(item, equippedSlot, externalGrids);

            var playerGrids = GetPlayerGrids();

            if (playerGrids.Count > 0 && CanMoveToGrids(item, playerGrids))
                return UnequipAndMove(item, equippedSlot, playerGrids);

            return false;
        }

        private bool UnequipAndMove(ItemTable item, EquipmentSlot slot, IReadOnlyList<GridTable> grids)
        {
            _slotService.Unequip(slot);

            if (MoveToGrids(item, grids))
                return true;

            _slotService.TryEquip(slot, item);
            return false;
        }

        private bool TryResolveTarget(
            ItemTable item,
            out IReadOnlyList<GridTable> targetGrids,
            out EquipmentSlot targetSlot)
        {
            targetGrids = null;
            targetSlot = null;

            if (item == null || item.ItemDataSo == null)
                return false;

            var sourceGrid = item.CurrentGrid;
            var equippedSlot = _slotService != null ? _slotService.GetSlotForItem(item) : null;
            var externalGrids = GetExternalGrids();
            var playerGrids = GetPlayerGrids();

            if (IsInGrids(sourceGrid, externalGrids))
            {
                targetGrids = ExcludeGrid(playerGrids, sourceGrid);
                return targetGrids.Count > 0;
            }

            if (externalGrids.Count > 0)
            {
                targetGrids = externalGrids;
                return true;
            }

            if (equippedSlot != null)
            {
                targetGrids = playerGrids;
                return targetGrids.Count > 0;
            }

            if (sourceGrid != null)
            {
                var otherPlayerGrids = ExcludeGrid(playerGrids, sourceGrid);

                if (otherPlayerGrids.Count > 0)
                {
                    targetGrids = otherPlayerGrids;
                    return true;
                }
            }

            if (item.ItemDataSo.IsEquippable)
            {
                targetSlot = FindAvailableSlot(item);

                if (targetSlot != null)
                    return true;
            }

            return false;
        }

        private List<GridTable> GetExternalGrids()
        {
            var grids = new List<GridTable>();
            var current = _externalUIManager != null ? _externalUIManager.Current : null;

            if (current is IInventoryGridView inventoryView && inventoryView.Grids != null)
            {
                foreach (var grid in inventoryView.Grids)
                    AddUnique(grids, grid);
            }

            if (current is ISearchableTarget searchableTarget && searchableTarget.Sections != null)
            {
                foreach (var section in searchableTarget.Sections)
                    AddUnique(grids, section != null ? section.Grid : null);
            }

            return grids;
        }

        private List<GridTable> GetPlayerGrids()
        {
            var grids = new List<GridTable>();
            var mainGrid = _inventoryManager != null ? _inventoryManager.MainGrid : null;

            AddUnique(grids, mainGrid);

            if (_slotService == null)
                return grids;

            foreach (var slot in _slotService.GetAllSlots())
            {
                var item = slot != null ? slot.EquippedItem : null;

                if (item == null || !item.IsContainer)
                    continue;

                var metadata = item.GetMetadata<ContainerMetadata>();

                if (metadata?.Inventories == null)
                    continue;

                foreach (var grid in metadata.Inventories)
                    AddUnique(grids, grid);
            }

            return grids;
        }

        private static void AddUnique(List<GridTable> grids, GridTable grid)
        {
            if (grid == null || grids.Contains(grid))
                return;

            grids.Add(grid);
        }

        private static bool IsInGrids(GridTable grid, IReadOnlyList<GridTable> grids)
        {
            if (grid == null || grids == null)
                return false;

            for (var i = 0; i < grids.Count; i++)
            {
                if (ReferenceEquals(grids[i], grid))
                    return true;
            }

            return false;
        }

        private static List<GridTable> ExcludeGrid(IReadOnlyList<GridTable> grids, GridTable excluded)
        {
            var result = new List<GridTable>();

            if (grids == null)
                return result;

            for (var i = 0; i < grids.Count; i++)
            {
                if (!ReferenceEquals(grids[i], excluded))
                    result.Add(grids[i]);
            }

            return result;
        }

        private EquipmentSlot FindAvailableSlot(ItemTable item)
        {
            if (_slotService == null)
                return null;

            foreach (var slot in _slotService.GetAllSlots())
            {
                if (!slot.IsEquipped && _slotService.CanEquip(slot, item))
                    return slot;
            }

            return null;
        }

        private bool TryEquip(ItemTable item, EquipmentSlot slot)
        {
            if (_slotService == null || slot == null)
                return false;

            if (!_slotService.TryEquip(slot, item))
                return false;

            item.RemoveItselfFromLocation();
            return true;
        }

        private bool CanMoveToGrids(ItemTable item, IReadOnlyList<GridTable> grids)
        {
            if (item == null || grids == null)
                return false;

            var remaining = GetRemainingAfterStacking(item, grids);

            if (remaining <= 0)
                return true;

            foreach (var grid in grids)
            {
                if (!IsTargetAllowed(item, grid))
                    continue;

                if (grid.CanPlaceItemAnyDirection(item))
                    return true;
            }

            return false;
        }

        private bool MoveToGrids(ItemTable item, IReadOnlyList<GridTable> grids)
        {
            if (item == null || grids == null)
                return false;

            var remaining = item.StackCount;

            if (item.IsStackable)
            {
                foreach (var grid in grids)
                {
                    if (!IsTargetAllowed(item, grid))
                        continue;

                    var items = grid.GetAllItems();

                    foreach (var existing in items)
                    {
                        if (remaining <= 0)
                            break;

                        if (ReferenceEquals(existing, item))
                            continue;

                        if (existing.ItemDataSo != item.ItemDataSo
                            || !existing.IsStackable
                            || existing.StackCount >= existing.MaxStack)
                            continue;

                        remaining = existing.TryAddToStack(remaining);
                    }

                    if (remaining <= 0)
                        break;
                }
            }

            if (remaining <= 0)
            {
                item.RemoveItselfFromLocation();
                return true;
            }

            item.StackCount = remaining;

            foreach (var grid in grids)
            {
                if (!IsTargetAllowed(item, grid))
                    continue;

                var position = grid.FindSpaceForObjectAnyDirection(item);

                if (position == null)
                    continue;

                var response = grid.PlaceItem(item, position.Value.x, position.Value.y);
                return response == GridResponse.Inserted;
            }

            return false;
        }

        private int GetRemainingAfterStacking(ItemTable item, IReadOnlyList<GridTable> grids)
        {
            var remaining = item.StackCount;

            if (!item.IsStackable)
                return remaining;

            foreach (var grid in grids)
            {
                if (!IsTargetAllowed(item, grid))
                    continue;

                var items = grid.GetAllItems();

                foreach (var existing in items)
                {
                    if (remaining <= 0)
                        return 0;

                    if (ReferenceEquals(existing, item))
                        continue;

                    if (existing.ItemDataSo != item.ItemDataSo
                        || !existing.IsStackable
                        || existing.StackCount >= existing.MaxStack)
                        continue;

                    remaining -= Mathf.Min(remaining, existing.MaxStack - existing.StackCount);
                }
            }

            return Mathf.Max(0, remaining);
        }

        private bool IsTargetAllowed(ItemTable item, GridTable grid)
        {
            if (grid == null)
                return false;

            if (ReferenceEquals(grid, item.CurrentGrid))
                return false;

            if (!CanPlaceInGrid(grid))
                return false;

            if (!item.IsContainer)
                return true;

            var metadata = item.GetMetadata<ContainerMetadata>();

            return metadata == null || !metadata.IsInsertingInsideYourself(grid);
        }

        private bool CanPlaceInGrid(GridTable grid)
        {
            if (_gridService == null)
                return true;

            foreach (var gridView in _gridService.GetAllGrids())
            {
                if (gridView == null || !ReferenceEquals(gridView.Grid, grid))
                    continue;

                var gate = gridView.GetComponentInParent<IItemPlacementGate>();

                return gate == null || gate.CanPlaceItems;
            }

            return true;
        }
    }
}
