using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LootContainerModule
{
    [CreateAssetMenu(menuName = "Game/Loot/Container Config", fileName = "NewLootContainerConfig")]
    public sealed class LootContainerConfig : ScriptableObject
    {
        [SerializeField] private List<LootContainerEntry> entries = new();
        [SerializeField, Min(0)] private int minItems = 1;
        [SerializeField, Min(0)] private int maxItems = 3;

        public IReadOnlyList<LootContainerEntry> Entries => entries;

        public int GetRandomItemCount()
        {
            var min = Mathf.Max(0, minItems);
            var max = Mathf.Max(min, maxItems);

            return min == max ? min : Random.Range(min, max + 1);
        }

        public bool TryGetRandomEntry(out LootContainerEntry selectedEntry)
        {
            selectedEntry = null;

            if (entries == null || entries.Count == 0)
                return false;

            var totalWeight = 0;

            foreach (var entry in entries)
            {
                if (entry != null && entry.IsValid)
                    totalWeight += entry.Weight;
            }

            if (totalWeight <= 0)
                return false;

            var roll = Random.Range(0, totalWeight);

            foreach (var entry in entries)
            {
                if (entry == null || !entry.IsValid)
                    continue;

                if (roll < entry.Weight)
                {
                    selectedEntry = entry;
                    return true;
                }

                roll -= entry.Weight;
            }

            return false;
        }
    }
}

