using System.Collections.Generic;

namespace InventoryModule
{
    public interface ISearchSection
    {
        string DisplayName { get; }

        GridTable Grid { get; }

        IReadOnlyList<ItemTable> Items { get; }
    }
}

