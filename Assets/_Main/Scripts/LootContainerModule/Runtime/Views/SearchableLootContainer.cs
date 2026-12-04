using InventoryModule;
using UnityEngine;
using UtilsModule;

namespace LootContainerModule
{
    public sealed class SearchableLootContainer : SearchableTargetBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string displayName = "Container";
        [SerializeField] private string nameKey = "";
        [SerializeField] private GameObject uiPrefab;

        [Header("Grid")]
        [SerializeField, Min(1)] private int gridWidth = 6;
        [SerializeField, Min(1)] private int gridHeight = 4;

        [Header("Loot")]
        [SerializeField] private LootContainerConfig lootConfig;

        [Header("Lid")]
        [SerializeField] private LootContainerLidView lid;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip searchLoopClip;
        [SerializeField] private AudioClip revealClip;

        public override string DisplayName =>
            string.IsNullOrEmpty(nameKey) ? displayName : LocalizedText.Get(nameKey);

        public override GameObject UIPrefab => uiPrefab;

        private void Awake()
        {
            var grid = new GridTable(gridWidth, gridHeight);
            var section = new SearchSection(DisplayName, grid);

            AddSection(section);
            RollLoot(section);
            BuildSearchQueue();
        }

        protected override void OnSearchStarted()
        {
            lid?.Open();

            if (IsFullySearched)
                return;

            if (audioSource == null || searchLoopClip == null)
                return;

            audioSource.clip = searchLoopClip;
            audioSource.loop = true;
            audioSource.Play();
        }

        protected override void OnSearchStopped()
        {
            lid?.Close();
            StopSearchLoop();
        }

        protected override void OnItemRevealed(ItemTable item)
        {
            if (audioSource != null && revealClip != null)
                audioSource.PlayOneShot(revealClip);
        }

        protected override void OnSearchCompleted() => StopSearchLoop();

        private void RollLoot(SearchSection section)
        {
            if (lootConfig == null)
                return;

            var itemCount = lootConfig.GetRandomItemCount();

            for (var index = 0; index < itemCount; index++)
            {
                if (!lootConfig.TryGetRandomEntry(out var entry))
                    return;

                var item = entry.Item;
                var count = entry.RollCount();

                if (item.IsStackable)
                {
                    while (count > 0)
                    {
                        var stack = Mathf.Min(count, item.MaxStackSize);
                        var itemTable = new ItemTable(item) { StackCount = stack };

                        if (!TryPlaceItem(section, itemTable))
                            return;

                        count -= stack;
                    }

                    continue;
                }

                for (var itemIndex = 0; itemIndex < count; itemIndex++)
                {
                    var itemTable = new ItemTable(item);

                    if (!TryPlaceItem(section, itemTable))
                        return;
                }
            }
        }

        private bool TryPlaceItem(SearchSection section, ItemTable itemTable)
        {
            var position = section.Grid.FindSpaceForObjectAnyDirection(itemTable);

            if (position == null)
                return false;

            var response = section.Grid.PlaceItem(itemTable, position.Value.x, position.Value.y);

            if (response != GridResponse.Inserted)
                return false;

            section.AddItem(itemTable);
            return true;
        }

        private void StopSearchLoop()
        {
            if (audioSource != null && audioSource.loop)
                audioSource.Stop();
        }
    }
}

