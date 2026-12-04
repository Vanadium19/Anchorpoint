
namespace InventoryModule
{
    internal sealed class SearchEntry
    {
        public SearchEntry(ISearchSection section, ItemTable item, float duration)
        {
            Section = section;
            Item = item;
            Duration = duration;
        }

        public ISearchSection Section { get; }

        public ItemTable Item { get; }

        public float Duration { get; }
    }
}

