using System;
using UnityEditor;
using UnityEngine;

namespace ItemIconModule
{
    internal enum ItemIconLightPreset
    {
        Studio,
        Soft,
        Flat,
    }

    [Serializable]
    internal sealed class ItemIconSettings
    {
        private const string PrefsKey = "ItemIconModule.Settings";

        public int CellPixels = 256;
        public int SuperSampling = 2;
        public bool Orthographic = true;
        public bool Stretch = false;
        public float Zoom = 1f;
        public ItemIconLightPreset LightPreset = ItemIconLightPreset.Studio;
        public bool AutoAssignIcon = true;
        public bool OverwriteExisting;
        public string LastPrefabPath = string.Empty;
        public string OutputFolder = "Assets/_Main/Configs/Inventory/Items";

        public static ItemIconSettings Load()
        {
            var json = EditorPrefs.GetString(PrefsKey, string.Empty);

            if (string.IsNullOrEmpty(json))
                return new ItemIconSettings();

            try
            {
                return JsonUtility.FromJson<ItemIconSettings>(json) ?? new ItemIconSettings();
            }
            catch
            {
                return new ItemIconSettings();
            }
        }

        public void Save() => EditorPrefs.SetString(PrefsKey, JsonUtility.ToJson(this));
    }
}
