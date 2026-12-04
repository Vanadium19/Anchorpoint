using System;
using InventoryModule;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LootContainerModule
{
    [Serializable]
    public sealed class LootContainerEntry
    {
        [SerializeField] private ItemDataSo item;
        [SerializeField, Min(1)] private int weight = 1;
        [SerializeField, Min(1)] private int minCount = 1;
        [SerializeField, Min(1)] private int maxCount = 1;

        public ItemDataSo Item => item;
        public int Weight => weight;

        public int RollCount()
        {
            var min = Mathf.Max(1, minCount);
            var max = Mathf.Max(min, maxCount);

            return Random.Range(min, max + 1);
        }

        public bool IsValid => item != null && weight > 0;
    }
}

