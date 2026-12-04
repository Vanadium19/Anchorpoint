using System;
using System.Collections.Generic;

namespace InventoryModule
{
    public interface ISearchableTarget : IExternalUI
    {
        IReadOnlyList<ISearchSection> Sections { get; }

        bool IsFullySearched { get; }

        float ElapsedTime { get; }

        ItemTable CurrentItem { get; }

        event Action<ItemTable> ItemRevealed;

        event Action SearchCompleted;

        bool IsRevealed(ItemTable item);

        bool IsSearchItem(ItemTable item);

        void StartSearch();

        void StopSearch();

        void TickSearch(float deltaTime);
    }
}

