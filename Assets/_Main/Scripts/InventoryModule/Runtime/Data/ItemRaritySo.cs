using UnityEngine;
using UtilsModule;

namespace InventoryModule
{
    [CreateAssetMenu(fileName = "ItemRarity", menuName = "Game/Configs/Inventory/ItemRarity")]
    public sealed class ItemRaritySo : ScriptableObject
    {
        [Header("Display")]
        [SerializeField] private string displayNameKey = "";

        [Header("Background")]
        [SerializeField] private Gradient gradient;

        [Header("Layout")]
        [SerializeField] private Vector2 padding = new(2f, 2f);

        public string DisplayName =>
            string.IsNullOrEmpty(displayNameKey) ? name : LocalizedText.Get(displayNameKey);

        public Gradient Gradient => gradient;
        public Vector2 Padding => padding;
    }
}
