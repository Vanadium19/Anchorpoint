using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Zenject;
using InventoryModule.ContextMenu;
using InventoryModule.ContextMenu.UI;

namespace InventoryModule
{
    public class InventoryItem : AbstractItem, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("References")]
        [SerializeField] private TextMeshProUGUI stackText;
        [SerializeField] private ContainerWindow containerWindowPrefab;
        [SerializeField] private ContextMenuPresenter contextMenuPrefab;

        [Header("Rarity")]
        [SerializeField] private Image rarityBackground;

        [Header("Border")]
        [SerializeField] private Image borderImage;
        [SerializeField] private Color borderColor = Color.white;
        [SerializeField, Min(1)] private int borderThickness = 2;

        [Header("Hover")]
        [SerializeField] private Color hoverBackgroundColor = new(1f, 0.92f, 0.75f, 1f);
        [SerializeField, Min(0f)] private float hoverFadeDuration = 0.1f;

        private Color _originalItemColor = Color.white;

        private IContextActionService _contextActionService;
        private IContainerWindowService _windowService;
        private IContextMenuStateService _menuStateService;
        private IQuickMoveService _quickMoveService;
        private DiContainer _diContainer;
        private DragPlacementController _placementController;
        private ContextMenuPresenter _contextMenu;

        private Vector2 _stackTextOriginalPos;
        private bool _stackTextPosInitialized;
        private readonly Vector3[] _stackTextCorners = new Vector3[4];
        private float _borderMultiplier = -1f;
        private RectTransform _slotDecorationRect;
        private bool _isHovered;
        private float _hoverProgress;

        [Inject]
        private void Construct(DragPlacementController placementController,
            IContextActionService contextActionService,
            IContainerWindowService windowService,
            IContextMenuStateService menuStateService,
            IQuickMoveService quickMoveService,
            DiContainer container)
        {
            _placementController = placementController;
            _contextActionService = contextActionService;
            _windowService = windowService;
            _menuStateService = menuStateService;
            _quickMoveService = quickMoveService;
            _diContainer = container;
        }

        protected override void Awake()
        {
            base.Awake();

            InitializeRarityBackground();
            InitializeBorder();

            if (stackText == null || _stackTextPosInitialized)
                return;

            _stackTextOriginalPos = stackText.rectTransform.anchoredPosition;
            _stackTextPosInitialized = true;
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            if (_slotDecorationRect != null)
                ApplySlotDecorations(_slotDecorationRect);
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            _isHovered = false;
            _hoverProgress = 0f;

            ApplyHoverColor();
        }

        private void OnDestroy()
        {
            UnsubscribeFromDurability();

            if (_contextMenu == null)
                return;

            Destroy(_contextMenu.gameObject);
            _contextMenu = null;
        }

        public override void SetItem(ItemTable item)
        {
            UnsubscribeFromDurability();
            base.SetItem(item);
            SubscribeToDurability();
        }

        private void SubscribeToDurability()
        {
            if (Item?.DurabilityMetadata != null)
                Item.DurabilityMetadata.DurabilityChanged += OnDurabilityChanged;
        }

        private void UnsubscribeFromDurability()
        {
            if (Item?.DurabilityMetadata != null)
                Item.DurabilityMetadata.DurabilityChanged -= OnDurabilityChanged;
        }

        private void OnDurabilityChanged(int current, int max)
        {
            UpdateStackAndDurabilityDisplay();
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            base.OnPointerClick(eventData);

            if (Item == null)
                return;

            if (eventData.button == PointerEventData.InputButton.Left
                && eventData.clickCount == 1
                && InputMap != null
                && InputMap.IsControlHeld)
            {
                _quickMoveService?.TryQuickAction(Item);
                return;
            }

            if (eventData.button == PointerEventData.InputButton.Right)
                ShowContextMenu(eventData.position);
            else if (eventData.clickCount == 2 && Item.IsContainer)
                OpenContainerWindow();
        }

        protected override void UpdateUI()
        {
            base.UpdateUI();

            UpdateRarityBackground();

            if (stackText == null || Item == null)
                return;

            UpdateStackAndDurabilityDisplay();
        }

        private void UpdateRarityBackground()
        {
            if (rarityBackground == null)
                return;

            if (IsDragging)
            {
                rarityBackground.gameObject.SetActive(false);
                return;
            }

            var rarity = Item?.ItemDataSo?.Rarity;

            if (rarity?.Gradient == null)
            {
                rarityBackground.gameObject.SetActive(false);
                return;
            }

            rarityBackground.gameObject.SetActive(true);

            if (_slotDecorationRect != null)
                StretchDecorationToSlot(rarityBackground.rectTransform, _slotDecorationRect.rect.size);
            else
                ApplyRarityPadding(rarity.Padding);

            rarityBackground.sprite = RarityGradientSprites.Get(rarity.Gradient);
            ApplyHoverColor();
        }

        private void InitializeRarityBackground()
        {
            if (rarityBackground == null || rarityBackground.gameObject == gameObject)
                return;

            rarityBackground.raycastTarget = false;
            rarityBackground.type = Image.Type.Simple;
            rarityBackground.preserveAspect = false;
            rarityBackground.transform.SetAsFirstSibling();
            rarityBackground.gameObject.SetActive(false);
        }

        private void InitializeBorder()
        {
            if (borderImage == null || borderImage.gameObject == gameObject)
                return;

            borderImage.raycastTarget = false;
            borderImage.type = Image.Type.Sliced;
            borderImage.preserveAspect = false;
            borderImage.sprite = ItemBorderSprites.Get();
            borderImage.color = borderColor;
            borderImage.gameObject.SetActive(true);
            borderImage.transform.SetAsLastSibling();
            StretchToParent(borderImage.rectTransform, Vector2.zero);
            _borderMultiplier = -1f;
            UpdateBorderScale();

            if (_slotDecorationRect != null)
                ApplySlotDecorations(_slotDecorationRect);
        }

        private void ApplyRarityPadding(Vector2 padding)
        {
            StretchToParent(rarityBackground.rectTransform, padding);
        }

        private static void StretchToParent(RectTransform rect, Vector2 padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = padding;
            rect.offsetMax = -padding;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        public void ApplySlotDecorations(RectTransform slotRect)
        {
            if (slotRect == null)
                return;

            _slotDecorationRect = slotRect;

            if (borderImage != null && borderImage.gameObject != gameObject)
            {
                StretchDecorationToSlot(borderImage.rectTransform, slotRect.rect.size);
                _borderMultiplier = -1f;
                UpdateBorderScale();
            }

            UpdateRarityBackground();
        }

        public void ClearSlotDecorations()
        {
            if (_slotDecorationRect == null)
                return;

            _slotDecorationRect = null;

            if (borderImage != null && borderImage.gameObject != gameObject)
            {
                StretchToParent(borderImage.rectTransform, Vector2.zero);
                _borderMultiplier = -1f;
                UpdateBorderScale();
            }

            UpdateRarityBackground();
        }

        private void StretchDecorationToSlot(RectTransform rect, Vector2 size)
        {
            var scale = rectTransform.localScale.x;

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.localRotation = Quaternion.Inverse(rectTransform.localRotation);
            rect.localScale = scale > 0f ? new Vector3(1f / scale, 1f / scale, 1f) : Vector3.one;
            rect.sizeDelta = size;
        }

        private void LateUpdate()
        {
            UpdateBorderScale();
            UpdateHover();
        }

        private void UpdateHover()
        {
            var target = _isHovered && !IsDragging ? 1f : 0f;

            if (Mathf.Approximately(_hoverProgress, target))
                return;

            if (hoverFadeDuration <= 0f)
                _hoverProgress = target;
            else
                _hoverProgress = Mathf.MoveTowards(_hoverProgress, target, Time.unscaledDeltaTime / hoverFadeDuration);

            ApplyHoverColor();
        }

        private void ApplyHoverColor()
        {
            if (rarityBackground == null || !rarityBackground.gameObject.activeSelf)
                return;

            rarityBackground.color = Color.Lerp(Color.white, hoverBackgroundColor, _hoverProgress);
        }

        private void UpdateBorderScale()
        {
            if (borderImage == null || !borderImage.isActiveAndEnabled)
                return;

            var canvas = borderImage.canvas;

            if (canvas == null || canvas.scaleFactor <= 0f)
                return;

            var sprite = borderImage.sprite;
            var spritePixelsPerUnit = sprite != null ? sprite.pixelsPerUnit : 100f;
            var borderPixels = sprite != null ? sprite.border.x : 1f;
            var thickness = Mathf.Max(1, borderThickness);
            var multiplier = borderPixels * canvas.referencePixelsPerUnit * canvas.scaleFactor /
                             (spritePixelsPerUnit * thickness);

            if (Mathf.Approximately(multiplier, _borderMultiplier))
                return;

            _borderMultiplier = multiplier;
            borderImage.pixelsPerUnitMultiplier = multiplier;
        }

        private void SetBorderVisible(bool visible)
        {
            if (borderImage == null || borderImage.gameObject == gameObject)
                return;

            borderImage.gameObject.SetActive(visible);

            if (!visible)
                return;

            _borderMultiplier = -1f;
            UpdateBorderScale();
        }

        protected override void UpdateGridHighlight()
        {
            if (_placementController != null)
                _placementController.UpdatePreview(this);
        }

        protected override void HideAllHighlights()
        {
            if (_placementController != null)
                _placementController.HideAllHighlights();
        }

        protected override void TryPlaceItem()
        {
            if (_placementController == null || Item == null)
                return;

            _placementController.ResolvePlacement(this);

            if (_placementController.ShouldDestroyView)
                Destroy(gameObject);
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            if (IsDragging)
                return;

            _isHovered = false;
            _hoverProgress = 0f;

            if (_contextMenu != null)
            {
                Destroy(_contextMenu.gameObject);
                _contextMenu = null;
            }

            base.OnBeginDrag(eventData);
            UpdateRarityBackground();
            SetBorderVisible(false);

            if (_placementController != null)
                _placementController.BeginDrag(this, base.OriginalParent);
        }

        public override void OnEndDrag(PointerEventData eventData)
        {
            base.OnEndDrag(eventData);
            UpdateRarityBackground();
            SetBorderVisible(true);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Item == null || IsDragging)
                return;

            _isHovered = true;

            if (hoverFadeDuration <= 0f)
            {
                _hoverProgress = 1f;
                ApplyHoverColor();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;

            if (hoverFadeDuration <= 0f)
            {
                _hoverProgress = 0f;
                ApplyHoverColor();
            }
        }

        public override void OnDrag(PointerEventData eventData)
        {
            if (!IsDragging)
                return;

            base.OnDrag(eventData);

            if (_placementController != null)
                _placementController.UpdatePreview(this);
        }

        public void SetContainerHighlight(bool highlighted)
        {
            if (iconImage == null)
                return;

            if (highlighted)
            {
                _originalItemColor = iconImage.color;
                var highlightColor = _originalItemColor;
                highlightColor.a = 0.7f;
                highlightColor.g = Mathf.Min(1f, highlightColor.g + 0.3f);
                iconImage.color = highlightColor;
            }
            else
            {
                iconImage.color = _originalItemColor;
            }
        }

        public void SetStackHighlight(bool highlighted)
        {
            if (iconImage == null)
                return;

            if (highlighted)
            {
                _originalItemColor = iconImage.color;
                iconImage.color = new Color(0.5f, 1f, 0.5f, 1f);
            }
            else
            {
                iconImage.color = _originalItemColor;
            }
        }

        public Transform DragParent => base.OriginalParent;

        public Vector2 DragOriginPosition => base.OriginalPosition;

        public bool IsLocalRotated => base.localIsRotated;

        public void RefreshAfterRestore()
        {
            base.localIsRotated = Item.IsRotated;
            UpdateUI();
        }

        public void ReparentTo(Transform parent)
        {
            if (parent == null)
                return;

            transform.SetParent(parent, false);

            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }

        public bool UpdatePositionInGrid()
        {
            var grid = base.OriginalParent?.GetComponent<AbstractGrid>();

            if (grid == null)
                return false;

            grid.UpdateItemPosition(this);
            return true;
        }

        public void SetAnchoredTo(Vector2 position)
        {
            rectTransform.anchoredPosition = position;
        }

        public void ReturnToSlot(EquipmentSlot slot)
        {
            if (slot == null)
                return;

            transform.SetParent(slot.transform, false);

            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;
        }

        private void UpdateStackAndDurabilityDisplay()
        {
            if (stackText == null)
                return;

            if (Item.HasDurability && Item.DurabilityMetadata != null)
            {
                var showDurability = Item.ItemDataSo?.ShowDurability ?? true;
                stackText.gameObject.SetActive(showDurability);

                if (showDurability)
                {
                    var metadata = Item.DurabilityMetadata;
                    stackText.text = $"{metadata.Current}/{metadata.Max}";
                }
            }
            else if (Item.IsStackable)
            {
                stackText.text = Item.StackCount.ToString();
                stackText.gameObject.SetActive(true);
            }
            else
            {
                stackText.gameObject.SetActive(false);
            }

            UpdateStackTextTransform();
        }

        private void ShowContextMenu(Vector2 screenPosition)
        {
            if (Item == null)
                return;

            if (contextMenuPrefab == null)
                return;

            var contextService = _contextActionService;

            if (contextService == null || !contextService.IsInitialized)
                return;

            if (_contextMenu == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();

                if (canvas == null)
                    return;

                _contextMenu = Instantiate(contextMenuPrefab, canvas.transform);
            }

            _contextMenu.Initialize(contextService, _menuStateService);
            _contextMenu.ShowForItem(Item, screenPosition);
        }

        private void OpenContainerWindow()
        {
            var metadata = Item.GetMetadata<ContainerMetadata>();

            if (metadata == null || containerWindowPrefab == null)
                return;

            if (_windowService.IsContainerOpen(Item))
                return;

            var canvas = GetComponentInParent<Canvas>();

            if (canvas == null)
                return;

            var window = _diContainer != null
                ? _diContainer.InstantiatePrefabForComponent<ContainerWindow>(containerWindowPrefab, canvas.transform)
                : Instantiate(containerWindowPrefab, canvas.transform);
            window.transform.SetAsLastSibling();
            window.Initialize(Item, metadata, containerWindowPrefab.GridPrefab, _windowService);
        }

        private void UpdateStackTextTransform()
        {
            if (stackText == null)
                return;

            var textRT = stackText.rectTransform;

            if (!base.localIsRotated)
            {
                textRT.localRotation = Quaternion.identity;
                textRT.anchoredPosition = _stackTextOriginalPos;
                return;
            }

            rectTransform.GetWorldCorners(_stackTextCorners);

            var maxX = float.MinValue;
            var minY = float.MaxValue;

            foreach (var corner in _stackTextCorners)
            {
                if (corner.x > maxX)
                    maxX = corner.x;

                if (corner.y < minY)
                    minY = corner.y;
            }

            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            var insetX = Mathf.Abs(_stackTextOriginalPos.x) * scale;
            var insetY = _stackTextOriginalPos.y * scale;
            var worldPosition = textRT.position;
            worldPosition.x = maxX - insetX;
            worldPosition.y = minY + insetY;

            textRT.position = worldPosition;
            textRT.rotation = Quaternion.identity;
        }
    }
}