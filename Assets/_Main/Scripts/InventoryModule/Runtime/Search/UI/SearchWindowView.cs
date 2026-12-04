using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace InventoryModule
{
    public sealed class SearchWindowView : MonoBehaviour, IItemPlacementGate
    {
        [Header("Layout")]
        [SerializeField] private RectTransform gridContainer;
        [SerializeField] private InventoryGrid gridPrefab;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text timerText;

        [Header("Magnifier")]
        [SerializeField] private Sprite magnifierSprite;
        [SerializeField] private SearchMagnifierMotion magnifierMotion = SearchMagnifierMotion.Circle;
        [SerializeField, Min(0f)] private float magnifierRadius = 12f;
        [SerializeField, Min(0f)] private float magnifierSpeed = 2f;

        [Header("Mask")]
        [SerializeField] private Color maskBackground = new(0.07f, 0.07f, 0.08f, 1f);
        [SerializeField] private Color maskStripe = new(0.13f, 0.13f, 0.15f, 1f);
        [SerializeField, Min(1f)] private float maskStripeSpacing = 14f;
        [SerializeField] private float maskStripeAngle = 45f;
        [SerializeField, Range(0f, 0.2f)] private float maskNoise = 0.03f;

        private readonly List<InventoryGrid> _grids = new();
        private readonly Dictionary<InventoryGrid, RectTransform> _maskLayers = new();
        private readonly Dictionary<ItemTable, SearchItemMask> _masks = new();

        private ISearchableTarget _target;
        private DiContainer _diContainer;
        private float _lastTimerValue = float.MinValue;

        public bool CanPlaceItems => _target != null;

        public void Initialize(ISearchableTarget target, DiContainer diContainer)
        {
            if (target == null)
                return;

            _diContainer = diContainer;

            if (_target == target)
            {
                RefreshMasks();
                UpdateTimerText();
                return;
            }

            Unsubscribe();
            ClearGrids();

            _target = target;
            _lastTimerValue = float.MinValue;
            EnsureLayout();
            BuildGrids();
            Subscribe();

            if (titleText != null)
                titleText.text = _target.DisplayName;

            RefreshMasks();
            UpdateTimerText();
        }

        private void Update() => UpdateTimerText();

        private void OnDestroy()
        {
            Unsubscribe();
            UnsubscribeGrids();
        }

        private void EnsureLayout()
        {
            if (gridContainer == null)
            {
                var containerObject = new GameObject("GridContainer", typeof(RectTransform));
                containerObject.layer = gameObject.layer;
                containerObject.transform.SetParent(transform, false);

                gridContainer = containerObject.GetComponent<RectTransform>();
                gridContainer.anchorMin = Vector2.zero;
                gridContainer.anchorMax = Vector2.one;
                gridContainer.pivot = new Vector2(0.5f, 0.5f);
                gridContainer.offsetMin = new Vector2(12f, 12f);
                gridContainer.offsetMax = new Vector2(-12f, -52f);
            }

            if (titleText == null)
                titleText = CreateText("Title", TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(360f, 40f));
        }

        private TMP_Text CreateText(
            string objectName,
            TextAlignmentOptions alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 size)
        {
            var textObject = new GameObject(objectName, typeof(RectTransform));
            textObject.layer = gameObject.layer;
            textObject.transform.SetParent(transform, false);

            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMax;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.alignment = alignment;
            text.fontSize = 28f;
            text.color = Color.white;
            text.raycastTarget = false;

            return text;
        }

        private void BuildGrids()
        {
            if (gridPrefab == null || gridContainer == null)
                return;

            foreach (var section in _target.Sections)
            {
                var grid = _diContainer != null
                    ? _diContainer.InstantiatePrefabForComponent<InventoryGrid>(gridPrefab, gridContainer)
                    : Instantiate(gridPrefab, gridContainer);

                if (grid == null)
                    continue;

                grid.SetGridTableOnly(section.Grid);
                _grids.Add(grid);
                _maskLayers[grid] = CreateMaskLayer(grid);

                if (section.Grid != null)
                    section.Grid.ItemRemoved += OnItemRemoved;
            }
        }

        private RectTransform CreateMaskLayer(InventoryGrid grid)
        {
            var layerObject = new GameObject("SearchMaskLayer", typeof(RectTransform));
            layerObject.layer = grid.gameObject.layer;
            layerObject.transform.SetParent(grid.transform, false);

            var rect = layerObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            layerObject.transform.SetAsLastSibling();

            return rect;
        }

        private void RefreshMasks()
        {
            if (_target == null)
                return;

            foreach (var grid in _grids)
            {
                if (grid == null)
                    continue;

                if (!_maskLayers.TryGetValue(grid, out var maskLayer) || maskLayer == null)
                {
                    maskLayer = CreateMaskLayer(grid);
                    _maskLayers[grid] = maskLayer;
                }

                var itemViews = grid.GetComponentsInChildren<InventoryItem>(true);

                foreach (var itemView in itemViews)
                {
                    if (itemView == null || itemView.Item == null)
                        continue;

                    var item = itemView.Item;
                    var isRevealed = _target.IsFullySearched || !_target.IsSearchItem(item) || _target.IsRevealed(item);
                    var isCurrent = !isRevealed && _target.CurrentItem == item;

                    if (isRevealed)
                    {
                        RemoveMask(item);
                        SetItemViewActive(itemView, true);
                        continue;
                    }

                    SetItemViewActive(itemView, false);

                    if (!_masks.TryGetValue(item, out var mask) || mask == null)
                    {
                        mask = CreateMask(grid, item, maskLayer);
                        _masks[item] = mask;
                    }

                    mask.Apply(false, isCurrent);

                    if (isCurrent)
                        mask.transform.SetAsLastSibling();
                }

                maskLayer.SetAsLastSibling();
            }
        }

        private static void SetItemViewActive(InventoryItem itemView, bool isActive)
        {
            if (itemView == null || itemView.gameObject.activeSelf == isActive)
                return;

            itemView.gameObject.SetActive(isActive);
        }

        private SearchItemMask CreateMask(AbstractGrid grid, ItemTable item, RectTransform maskLayer)
        {
            var tileSize = grid.TileSize;
            var width = Mathf.Max(1, item.PlacedWidth > 0 ? item.PlacedWidth : item.Width);
            var height = Mathf.Max(1, item.PlacedHeight > 0 ? item.PlacedHeight : item.Height);
            var position = item.Position;
            var positionX = position != null ? position.X : 0;
            var positionY = position != null ? position.Y : 0;

            var maskObject = new GameObject("SearchMask", typeof(RectTransform), typeof(Image));
            maskObject.layer = grid.gameObject.layer;
            maskObject.transform.SetParent(maskLayer, false);

            var maskRect = maskObject.GetComponent<RectTransform>();
            maskRect.anchorMin = new Vector2(0f, 1f);
            maskRect.anchorMax = new Vector2(0f, 1f);
            maskRect.pivot = new Vector2(0f, 1f);
            maskRect.anchoredPosition = new Vector2(positionX * tileSize, -positionY * tileSize);
            maskRect.sizeDelta = new Vector2(width * tileSize, height * tileSize);

            var blockerImage = maskObject.GetComponent<Image>();
            blockerImage.sprite = null;
            blockerImage.type = Image.Type.Simple;
            blockerImage.preserveAspect = false;
            blockerImage.raycastTarget = true;
            blockerImage.color = new Color(0f, 0f, 0f, 0.001f);

            var pattern = SearchMaskPattern.GetPattern(maskBackground, maskStripe, maskStripeSpacing, maskStripeAngle, maskNoise);

            var canvas = grid.GetComponentInParent<Canvas>();
            var scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            var inset = Mathf.Clamp(Mathf.Max(1f, grid.LineThickness) / scale * 0.5f, 0f, tileSize * 0.4f);

            for (var row = 0; row < height; row++)
            {
                for (var column = 0; column < width; column++)
                    CreateMaskCell(maskObject.transform, pattern, column, row, tileSize, inset, maskObject.layer);
            }

            var magnifierRect = CreateMagnifier(maskObject.transform, maskObject.layer);
            var mask = maskObject.AddComponent<SearchItemMask>();
            mask.Configure(magnifierRect, magnifierMotion, magnifierRadius, magnifierSpeed);

            return mask;
        }

        private static void CreateMaskCell(
            Transform parent,
            Sprite pattern,
            int column,
            int row,
            float tileSize,
            float inset,
            int layer)
        {
            var cellObject = new GameObject($"Cell_{column}_{row}", typeof(RectTransform), typeof(Image));
            cellObject.layer = layer;
            cellObject.transform.SetParent(parent, false);

            var cellSize = Mathf.Max(1f, tileSize - inset * 2f);
            var rect = cellObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(column * tileSize + inset, -row * tileSize - inset);
            rect.sizeDelta = new Vector2(cellSize, cellSize);

            var image = cellObject.GetComponent<Image>();
            image.sprite = pattern;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.color = Color.white;
        }

        private RectTransform CreateMagnifier(Transform parent, int layer)
        {
            var magnifierObject = new GameObject("Magnifier", typeof(RectTransform));
            magnifierObject.layer = layer;
            magnifierObject.transform.SetParent(parent, false);

            var magnifierRect = magnifierObject.GetComponent<RectTransform>();
            magnifierRect.anchorMin = new Vector2(0.5f, 0.5f);
            magnifierRect.anchorMax = new Vector2(0.5f, 0.5f);
            magnifierRect.pivot = new Vector2(0.5f, 0.5f);
            magnifierRect.anchoredPosition = Vector2.zero;
            magnifierRect.sizeDelta = new Vector2(34f, 34f);

            if (magnifierSprite != null)
            {
                var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObject.layer = layer;
                iconObject.transform.SetParent(magnifierObject.transform, false);

                var iconRect = iconObject.GetComponent<RectTransform>();
                iconRect.anchorMin = Vector2.zero;
                iconRect.anchorMax = Vector2.one;
                iconRect.offsetMin = new Vector2(4f, 4f);
                iconRect.offsetMax = new Vector2(-4f, -4f);

                var iconImage = iconObject.GetComponent<Image>();
                iconImage.sprite = magnifierSprite;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                iconImage.color = Color.white;
            }

            return magnifierRect;
        }

        private void RemoveMask(ItemTable item)
        {
            if (item == null)
                return;

            if (!_masks.TryGetValue(item, out var mask))
                return;

            _masks.Remove(item);

            if (mask != null)
                Destroy(mask.gameObject);
        }

        private void OnItemRemoved(ItemTable item) => RemoveMask(item);

        private void UpdateTimerText()
        {
            if (timerText == null)
                return;

            var value = _target != null ? _target.ElapsedTime : 0f;

            if (Mathf.Approximately(_lastTimerValue, value))
                return;

            _lastTimerValue = value;
            timerText.text = value.ToString("0.0");
        }

        private void Subscribe()
        {
            if (_target == null)
                return;

            _target.ItemRevealed += OnItemRevealed;
            _target.SearchCompleted += OnSearchCompleted;
        }

        private void Unsubscribe()
        {
            if (_target == null)
                return;

            _target.ItemRevealed -= OnItemRevealed;
            _target.SearchCompleted -= OnSearchCompleted;
        }

        private void OnItemRevealed(ItemTable item) => RefreshMasks();

        private void OnSearchCompleted() => RefreshMasks();

        private void ClearGrids()
        {
            foreach (var grid in _grids)
            {
                if (grid == null)
                    continue;

                UnsubscribeGrid(grid);
                Destroy(grid.gameObject);
            }

            _grids.Clear();
            _maskLayers.Clear();
            _masks.Clear();
        }

        private void UnsubscribeGrids()
        {
            foreach (var grid in _grids)
                UnsubscribeGrid(grid);

            _grids.Clear();
            _maskLayers.Clear();
            _masks.Clear();
        }

        private void UnsubscribeGrid(InventoryGrid grid)
        {
            if (grid == null || grid.Grid == null)
                return;

            grid.Grid.ItemRemoved -= OnItemRemoved;
        }
    }
}
