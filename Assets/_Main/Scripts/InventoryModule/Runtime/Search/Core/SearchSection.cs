using System.Collections.Generic;

namespace InventoryModule
{
    public sealed class SearchSection : ISearchSection
    {
        private readonly List<ItemTable> _items = new();

        public SearchSection(string displayName, GridTable grid)
        {
            DisplayName = displayName;
            Grid = grid;
        }

        public string DisplayName { get; }

        public GridTable Grid { get; }

        public IReadOnlyList<ItemTable> Items => _items;

        public void AddItem(ItemTable item)
        {
            if (item == null || _items.Contains(item))
                return;

            _items.Add(item);
        }
    }
}

