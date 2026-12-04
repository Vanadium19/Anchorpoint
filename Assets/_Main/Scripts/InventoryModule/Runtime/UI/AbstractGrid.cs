using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace InventoryModule
{
    public abstract class AbstractGrid : MonoBehaviour
    {
        private const float MinRefreshInterval = 0.01f;
        private const string GridBackgroundName = "GridBackground";
        private const string GridLineName = "GridLine";

        [Header("Grid Configuration")]
        [SerializeField] protected int gridWidth = 10;
        [SerializeField] protected int gridHeight = 10;
        [SerializeField] protected float tileSize = 50f;

        private readonly List<AbstractItem> _itemUIs = new();

        private RectTransform _rectTransform;
        private Image _backgroundImage;
        private Image _highlightImage;
        private Image _highlightBorderImage;

        public GridTable Grid { get; private set; }
        public int GridWidth => gridWidth;
        public int GridHeight => gridHeight;
        public float TileSize => tileSize;
        public float LineThickness => _style != null ? _style.LineThickness : 1f;

        private bool _gridDrawn;
        private Vector2Int _drawnGridSize;
        private int _lastItemsHash;
        private float _lastRefreshTime;

        private readonly List<GridLine> _gridLines = new();
        private Canvas _canvas;
        private float _lastGridScale = -1f;

        private IGridService _gridService;
        private DiContainer _diContainer;
        private GridStyleSo _style;

        protected DiContainer DiContainer => _diContainer;

        [Inject]
        public void Construct(IGridService gridService, DiContainer container, GridStyleSo style)
        {
            _gridService = gridService;
            _diContainer = container;
            _style = style;
        }

        private void Awake()
        {
            if (_gridService != null)
                _gridService.RegisterGrid(this);

            _rectTransform = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();

            _rectTransform.anchorMin = new(0, 1);
            _rectTransform.anchorMax = new(0, 1);
            _rectTransform.pivot = new(0, 1);
        }

        private void OnEnable()
        {
            if (Grid == null)
                return;

            Grid.ItemInserted += HandleItemInserted;
            Grid.ItemRemoved += HandleItemRemoved;
            Grid.Resized += HandleGridResized;
            RebuildGridUISmart();
        }

        private void Start()
        {
            if (Grid == null)
                InitializeGrid();
            else
                DrawGrid();

            EnablePixelPerfect();
            CreateHighlightImage();
        }

        private void OnDisable()
        {
            if (Grid == null)
                return;

            Grid.ItemInserted -= HandleItemInserted;
            Grid.ItemRemoved -= HandleItemRemoved;
            Grid.Resized -= HandleGridResized;
        }

        private void OnDestroy() => _gridService?.UnregisterGrid(this);

        public RectTransform GetRectTransform() => _rectTransform;

        public void UpdateItemPosition(AbstractItem itemUI)
        {
            if (itemUI?.Item?.Position == null)
                return;

            var itemRect = itemUI.GetComponent<RectTransform>();

            itemRect.anchorMin = new Vector2(0.5f, 0.5f);
            itemRect.anchorMax = new Vector2(0.5f, 0.5f);
            itemRect.pivot = new Vector2(0.5f, 0.5f);

            var itemW = itemUI.Item.Width;
            var itemH = itemUI.Item.Height;

            var x = itemUI.Item.Position.X * tileSize + (itemW * tileSize) / 2f;
            var y = -(itemUI.Item.Position.Y * tileSize) - (itemH * tileSize) / 2f;

            itemRect.localPosition = new Vector3(x, y, 0);
        }

        public Vector2Int GetGridPosition(Vector2 worldPosition)
        {
            var x = Mathf.FloorToInt(worldPosition.x / tileSize);
            var y = Mathf.FloorToInt(-worldPosition.y / tileSize);
            return new(x, y);
        }

        public void HideHighlight()
        {
            if (_highlightImage != null)
                _highlightImage.gameObject.SetActive(false);
        }

        public GridResponse TryPlaceItem(ItemTable item, int x, int y) => Grid.PlaceItem(item, x, y, item);

        public void RefreshGridFromTable(GridTable newTable)
        {
            var now = Time.unscaledTime;

            if (now - _lastRefreshTime < MinRefreshInterval)
                return;

            _lastRefreshTime = now;

            InternalRefreshGridFromTable(newTable, true);
        }

        public void ShowHighlight(int x, int y, int width, int height, bool isValid)
        {
            if (_highlightImage == null)
                return;

            x = Mathf.Clamp(x, 0, Mathf.Max(0, gridWidth - 1));
            y = Mathf.Clamp(y, 0, Mathf.Max(0, gridHeight - 1));

            width = Mathf.Clamp(width, 0, Mathf.Max(0, gridWidth - x));
            height = Mathf.Clamp(height, 0, Mathf.Max(0, gridHeight - y));

            if (width <= 0 || height <= 0)
            {
                HideHighlight();
                return;
            }

            _highlightImage.gameObject.SetActive(true);
            _highlightImage.color = isValid ? _style.HighlightColor : _style.ErrorColor;
            _highlightImage.rectTransform.anchoredPosition = GetWorldPosition(x, y);
            _highlightImage.rectTransform.sizeDelta = new Vector2(width * tileSize, height * tileSize);

            if (_highlightBorderImage != null)
                _highlightBorderImage.color = isValid ? _style.HighlightBorderColor : _style.ErrorBorderColor;
        }

        public void SetGridTableOnly(GridTable newTable)
        {
            if (newTable == null)
                return;

            if (Grid != null && isActiveAndEnabled)
            {
                Grid.ItemInserted -= HandleItemInserted;
                Grid.ItemRemoved -= HandleItemRemoved;
                Grid.Resized -= HandleGridResized;
            }

            Grid = newTable;

            if (isActiveAndEnabled)
            {
                Grid.ItemInserted += HandleItemInserted;
                Grid.ItemRemoved += HandleItemRemoved;
                Grid.Resized += HandleGridResized;
            }

            OverrideGridSize(newTable.Width, newTable.Height);

            EnsureGridDrawn();

            RebuildGridUISmart();
        }

        public void OverrideGridSize(int width, int height)
        {
            gridWidth = width;
            gridHeight = height;

            if (_rectTransform != null)
            {
                _rectTransform.sizeDelta = new Vector2(gridWidth * tileSize, gridHeight * tileSize);
            }
        }

        protected abstract AbstractItem InstantiateItemPrefab();

        private void InitializeGrid()
        {
            Grid = new(gridWidth, gridHeight);

            if (isActiveAndEnabled)
            {
                Grid.ItemInserted += HandleItemInserted;
                Grid.ItemRemoved += HandleItemRemoved;
                Grid.Resized += HandleGridResized;
            }

            _rectTransform.sizeDelta = new Vector2(gridWidth * tileSize, gridHeight * tileSize);
            _rectTransform.anchoredPosition = Vector2.zero;
            DrawGrid();
        }

        private void DrawGrid()
        {
            if (transform.Find(GridBackgroundName) != null)
                return;

            EnablePixelPerfect();

            var gridW = gridWidth * tileSize;
            var gridH = gridHeight * tileSize;

            var bgObj = new GameObject(GridBackgroundName, typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(transform, false);
            _backgroundImage = bgObj.GetComponent<Image>();
            var bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0, 1);
            bgRect.anchorMax = new Vector2(0, 1);
            bgRect.pivot = new Vector2(0, 1);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(gridW, gridH);

            for (var i = 0; i <= gridHeight; i++)
                CreateGridLine(false, -i * tileSize, i == gridHeight, i == 0 || i == gridHeight);

            for (var i = 0; i <= gridWidth; i++)
                CreateGridLine(true, i * tileSize, i == gridWidth, i == 0 || i == gridWidth);

            OrderGridVisuals(bgObj.transform);
            ApplyBackgroundStyle();
            _drawnGridSize = new Vector2Int(gridWidth, gridHeight);
            _gridDrawn = true;
            _lastGridScale = -1f;
            UpdateGridGeometry();
        }

        private void ApplyBackgroundStyle()
        {
            if (_backgroundImage == null)
                return;

            var pattern = _style.BackgroundPattern;

            if (pattern == GridBackgroundPattern.Solid)
            {
                _backgroundImage.sprite = null;
                _backgroundImage.type = Image.Type.Simple;

                var color = _style.BackgroundColor;
                color.a *= _style.BackgroundOpacity;
                _backgroundImage.color = color;
                return;
            }

            var primary = _style.BackgroundColor;
            primary.a = 1f;
            var secondary = _style.PatternColor;
            secondary.a = 1f;

            var alpha = _style.BackgroundColor.a * _style.BackgroundOpacity;

            _backgroundImage.sprite = GridPatternSprites.Get(pattern, primary, secondary);
            _backgroundImage.type = Image.Type.Tiled;
            _backgroundImage.color = new Color(1f, 1f, 1f, alpha);
        }

        private void EnablePixelPerfect()
        {
            var canvas = _canvas != null ? _canvas : GetComponentInParent<Canvas>();

            if (canvas == null || canvas.renderMode == RenderMode.WorldSpace)
                return;

            _canvas = canvas;
            canvas.pixelPerfect = true;
        }

        private void CreateGridLine(bool vertical, float position, bool atEnd, bool isBorder)
        {
            var lineObj = new GameObject(GridLineName, typeof(RectTransform), typeof(Image));
            lineObj.transform.SetParent(transform, false);
            var lineImage = lineObj.GetComponent<Image>();
            lineImage.color = isBorder ? _style.BorderColor : _style.LineColor;

            var lineRect = lineObj.GetComponent<RectTransform>();
            lineRect.anchorMin = new Vector2(0, 1);
            lineRect.anchorMax = new Vector2(0, 1);
            lineRect.pivot = new Vector2(0, 1);

            _gridLines.Add(new GridLine(lineRect, vertical, position, atEnd, isBorder));
        }

        private void OrderGridVisuals(Transform background)
        {
            background.SetSiblingIndex(0);

            var index = 1;

            foreach (var line in _gridLines)
            {
                if (line.IsBorder)
                    continue;

                line.Rect.SetSiblingIndex(index++);
            }

            foreach (var line in _gridLines)
            {
                if (!line.IsBorder)
                    continue;

                line.Rect.SetSiblingIndex(index++);
            }
        }

        private void LateUpdate()
        {
            UpdateGridGeometry();
        }

        private void UpdateGridGeometry()
        {
            if (_style == null || _gridLines.Count == 0)
                return;

            var canvas = _canvas != null ? _canvas : GetComponentInParent<Canvas>();

            if (canvas == null || canvas.scaleFactor <= 0f)
                return;

            _canvas = canvas;

            var scale = canvas.scaleFactor;

            if (Mathf.Approximately(scale, _lastGridScale))
                return;

            _lastGridScale = scale;

            if (_backgroundImage != null && _backgroundImage.sprite != null)
            {
                var cell = Mathf.Max(1, _style.PatternCellSize);
                _backgroundImage.pixelsPerUnitMultiplier =
                    canvas.referencePixelsPerUnit * scale / (_backgroundImage.sprite.pixelsPerUnit * cell);
            }

            var innerThickness = Mathf.Max(1f, _style.LineThickness) / scale;
            var borderThickness = Mathf.Max(1f, _style.BorderThickness) / scale;
            var gridW = gridWidth * tileSize;
            var gridH = gridHeight * tileSize;

            foreach (var line in _gridLines)
            {
                var thickness = line.IsBorder ? borderThickness : innerThickness;

                if (line.Vertical)
                {
                    var x = line.AtEnd ? line.Position - thickness : line.Position;
                    line.Rect.anchoredPosition = new Vector2(x, 0f);
                    line.Rect.sizeDelta = new Vector2(thickness, gridH);
                }
                else
                {
                    var y = line.AtEnd ? line.Position + thickness : line.Position;
                    line.Rect.anchoredPosition = new Vector2(0f, y);
                    line.Rect.sizeDelta = new Vector2(gridW, thickness);
                }
            }
        }

        private void CreateHighlightImage()
        {
            var highlightObj = new GameObject("Highlight", typeof(RectTransform), typeof(Image));
            highlightObj.transform.SetParent(transform, false);
            _highlightImage = highlightObj.GetComponent<Image>();
            _highlightImage.color = _style.HighlightColor;
            _highlightImage.raycastTarget = false;

            var highlightRect = highlightObj.GetComponent<RectTransform>();
            highlightRect.anchorMin = new Vector2(0, 1);
            highlightRect.anchorMax = new Vector2(0, 1);
            highlightRect.pivot = new Vector2(0, 1);
            highlightRect.anchoredPosition = Vector2.zero;

            highlightObj.SetActive(false);

            var borderObj = new GameObject("HighlightBorder", typeof(RectTransform), typeof(Image));
            borderObj.transform.SetParent(highlightObj.transform, false);
            _highlightBorderImage = borderObj.GetComponent<Image>();
            _highlightBorderImage.sprite = ItemBorderSprites.Get();
            _highlightBorderImage.type = Image.Type.Sliced;
            _highlightBorderImage.preserveAspect = false;
            _highlightBorderImage.color = _style.HighlightBorderColor;
            _highlightBorderImage.raycastTarget = false;

            var borderRect = borderObj.GetComponent<RectTransform>();
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.offsetMin = new Vector2(0, 0);
            borderRect.offsetMax = new Vector2(0, 0);
        }

        private void HandleItemInserted(ItemTable item) => CreateItemUI(item);

        private void HandleItemRemoved(ItemTable item) => RemoveItemUI(item);

        private void HandleGridResized()
        {
            OverrideGridSize(Grid.Width, Grid.Height);
            EnsureGridDrawn();
        }

        private void EnsureGridDrawn()
        {
            if (_gridDrawn && _drawnGridSize == new Vector2Int(gridWidth, gridHeight))
                return;

            RedrawGrid();
        }

        private void RedrawGrid()
        {
            for (var index = transform.childCount - 1; index >= 0; index--)
            {
                var child = transform.GetChild(index);

                if (child.name != GridBackgroundName && child.name != GridLineName)
                    continue;

                child.SetParent(null, false);
                Destroy(child.gameObject);
            }

            _gridLines.Clear();
            _backgroundImage = null;
            _lastGridScale = -1f;

            DrawGrid();
        }

        private void CreateItemUI(ItemTable item)
        {
            var itemUI = InstantiateItemPrefab();
            itemUI.transform.SetParent(transform, false);

            var itemRect = itemUI.GetComponent<RectTransform>();
            itemRect.anchorMin = new Vector2(0.5f, 0.5f);
            itemRect.anchorMax = new Vector2(0.5f, 0.5f);
            itemRect.pivot = new Vector2(0.5f, 0.5f);

            itemUI.SetItem(item);
            _itemUIs.Add(itemUI);
            UpdateItemPosition(itemUI);
        }

        private void RemoveItemUI(ItemTable item)
        {
            var itemUI = _itemUIs.Find(ui => ui.Item == item);

            if (itemUI == null)
                return;

            _itemUIs.Remove(itemUI);
            Destroy(itemUI.gameObject);
        }

        private Vector2 GetWorldPosition(int gridX, int gridY) => new(gridX * tileSize, -(gridY * tileSize));

        private void InternalRefreshGridFromTable(GridTable newTable, bool fullRebuild)
        {
            if (newTable == null || _rectTransform == null)
                return;

            if (Grid != null && isActiveAndEnabled)
            {
                Grid.ItemInserted -= HandleItemInserted;
                Grid.ItemRemoved -= HandleItemRemoved;
                Grid.Resized -= HandleGridResized;
            }

            Grid = newTable;

            if (isActiveAndEnabled)
            {
                Grid.ItemInserted += HandleItemInserted;
                Grid.ItemRemoved += HandleItemRemoved;
                Grid.Resized += HandleGridResized;
            }

            OverrideGridSize(newTable.Width, newTable.Height);

            EnsureGridDrawn();

            if (fullRebuild)
            {
                RebuildGridUISmart();
            }
        }

        private void RebuildGridUISmart()
        {
            var currentItems = Grid.GetAllItems();
            var currentHash = GetItemsHash(currentItems);

            if (currentHash == _lastItemsHash && _itemUIs.Count == currentItems.Length && _itemUIs.Count > 0)
            {
                foreach (var ui in _itemUIs)
                {
                    if (ui != null && ui.Item != null)
                        UpdateItemPosition(ui);
                }

                _lastItemsHash = currentHash;
                return;
            }

            _lastItemsHash = currentHash;

            var currentItemsSet = new HashSet<ItemTable>(currentItems);
            var itemsToRemove = new HashSet<AbstractItem>();

            foreach (var ui in _itemUIs)
            {
                if (ui == null || ui.Item == null || !currentItemsSet.Contains(ui.Item))
                    itemsToRemove.Add(ui);
            }

            foreach (var ui in itemsToRemove)
            {
                if (ui != null)
                {
                    _itemUIs.Remove(ui);
                    Destroy(ui.gameObject);
                }
            }

            foreach (var item in currentItems)
            {
                var found = false;

                foreach (var ui in _itemUIs)
                {
                    if (ui == null || ui.Item != item)
                        continue;

                    UpdateItemPosition(ui);
                    found = true;
                    break;
                }

                if (!found)
                    CreateItemUI(item);
            }
        }

        private int GetItemsHash(ItemTable[] items)
        {
            if (items == null || items.Length == 0)
                return 0;

            var hash = 17;

            foreach (var item in items)
            {
                if (item != null && item.Position != null)
                {
                    hash = hash * 31 + item.GetHashCode();
                    hash = hash * 31 + item.Position.X;
                    hash = hash * 31 + item.Position.Y;
                }
            }

            return hash;
        }

        private sealed class GridLine
        {
            public RectTransform Rect { get; }
            public bool Vertical { get; }
            public float Position { get; }
            public bool AtEnd { get; }
            public bool IsBorder { get; }

            public GridLine(RectTransform rect, bool vertical, float position, bool atEnd, bool isBorder)
            {
                Rect = rect;
                Vertical = vertical;
                Position = position;
                AtEnd = atEnd;
                IsBorder = isBorder;
            }
        }
    }
}