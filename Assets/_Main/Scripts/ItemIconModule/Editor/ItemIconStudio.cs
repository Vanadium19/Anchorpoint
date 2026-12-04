using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InventoryModule;
using UnityEditor;
using UnityEngine;

namespace ItemIconModule
{
    public sealed class ItemIconStudio : EditorWindow
    {
        private const string DefaultOutputFolder = "Assets/_Main/Configs/Inventory/Items";

        private ItemIconSettings _settings;
        private ItemIconRenderer _renderer;
        private bool _rendererInitFailed;
        private string _rendererError = string.Empty;

        private GameObject _prefab;
        private ItemDataSo _itemData;
        private List<ItemDataSo> _matchingItems = new List<ItemDataSo>();
        private int _matchingIndex;

        private int _width = 1;
        private int _height = 1;

        private float _yaw;
        private float _pitch;
        private float _roll;

        private bool _isDragging;
        private Vector2 _lastMousePosition;

        private bool _showGridPreview = true;

        private GridStyleSo _gridStyle;
        private Texture2D _checkerTexture;
        private Texture2D _rarityTexture;
        private Gradient _rarityGradient;

        private string _outputFolder;
        private string _status = string.Empty;
        private MessageType _statusType = MessageType.None;
        private Vector2 _settingsScroll;
        private string _renderError;
        private bool _previewDirty = true;
        private int _renderedPreviewWidth;
        private int _renderedPreviewHeight;
        private bool _iconDirty = true;
        private int _renderedIconWidth;
        private int _renderedIconHeight;

        [MenuItem("Tools/Item Icon Studio")]
        private static void Open()
        {
            var window = GetWindow<ItemIconStudio>();
            window.titleContent = new GUIContent("Item Icon Studio");
            window.minSize = new Vector2(760f, 460f);
            window.Show();
        }

        private void OnEnable()
        {
            _settings = ItemIconSettings.Load();
            TryCreateRenderer();
            _outputFolder = string.IsNullOrEmpty(_settings.OutputFolder) ? DefaultOutputFolder : _settings.OutputFolder;
            _checkerTexture = CreateCheckerTexture();
            _gridStyle = FindGridStyle();

            if (!string.IsNullOrEmpty(_settings.LastPrefabPath))
            {
                var lastPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(_settings.LastPrefabPath);

                if (lastPrefab != null)
                    SetPrefab(lastPrefab);
            }
        }

        private void OnDisable()
        {
            if (_settings != null)
            {
                _settings.OutputFolder = _outputFolder;
                _settings.Save();
            }

            _renderer?.Dispose();
            _renderer = null;

            if (_checkerTexture != null)
                DestroyImmediate(_checkerTexture);

            if (_rarityTexture != null)
                DestroyImmediate(_rarityTexture);
        }

        private void TryCreateRenderer()
        {
            if (_renderer != null || _rendererInitFailed)
                return;

            try
            {
                _renderer = new ItemIconRenderer();
            }
            catch (Exception exception)
            {
                _rendererInitFailed = true;
                _rendererError = "Preview renderer failed: " + exception.Message;
                Debug.LogException(exception);
            }
        }

        private void MarkDirty()
        {
            _previewDirty = true;
            _iconDirty = true;
        }

        private void OnGUI()
        {
            TryCreateRenderer();

            if (_renderer == null)
            {
                EditorGUILayout.HelpBox(_rendererError, MessageType.Error);
                return;
            }

            if (_settings == null)
                _settings = ItemIconSettings.Load();

            EditorGUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));

            EditorGUILayout.BeginVertical(GUILayout.Width(360f), GUILayout.ExpandHeight(true));
            DrawPrefabField();

            _settingsScroll = EditorGUILayout.BeginScrollView(_settingsScroll, GUILayout.ExpandHeight(true));

            EditorGUI.BeginChangeCheck();
            DrawSettings();

            if (EditorGUI.EndChangeCheck())
            {
                MarkDirty();
                Repaint();
            }

            if (_showGridPreview)
                DrawInventoryPreview();

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            DrawPreviewPanel();
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();

            DrawFooter();
        }

        private void DrawPrefabField()
        {
            EditorGUILayout.LabelField("Prefab", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            var prefab = (GameObject)EditorGUILayout.ObjectField(_prefab, typeof(GameObject), false);

            if (EditorGUI.EndChangeCheck())
                SetPrefab(prefab);

            if (_matchingItems.Count > 1)
            {
                var names = _matchingItems.Select(item => item.name).ToArray();
                var index = EditorGUILayout.Popup(_matchingIndex, names);

                if (index != _matchingIndex)
                {
                    _matchingIndex = index;
                    SetItemData(_matchingItems[index]);
                }
            }
            else if (_itemData != null)
            {
                EditorGUILayout.LabelField("Item: " + _itemData.name, EditorStyles.miniLabel);
            }
            else if (_prefab != null)
            {
                EditorGUILayout.LabelField("No linked ItemData", EditorStyles.miniLabel);
            }

            EditorGUILayout.Space(4f);
        }

        private void DrawPreviewPanel()
        {
            var panelWidth = Mathf.Max(220f, position.width - 384f);
            var maxHeight = Mathf.Max(220f, position.height - 90f);
            var previewWidth = panelWidth;
            var previewHeight = previewWidth;

            if (previewHeight > maxHeight)
            {
                previewHeight = maxHeight;
                previewWidth = previewHeight;
            }

            var outerRect = GUILayoutUtility.GetRect(panelWidth, previewHeight, GUILayout.ExpandWidth(true));
            var previewRect = new Rect(outerRect.x, outerRect.y, previewWidth, previewHeight);

            DrawChecker(previewRect);
            HandlePreviewInput(previewRect);

            if (!_renderer.HasInstance)
            {
                var message = _prefab != null
                    ? "Prefab has no renderers to display."
                    : "Select a prefab asset to preview the item.";
                EditorGUI.HelpBox(previewRect, message, MessageType.Info);
                return;
            }

            if (Event.current.type != EventType.Repaint)
                return;

            try
            {
                const int maxPreviewPixels = 512;
                var pixelScale = Mathf.Min(1f, maxPreviewPixels / Mathf.Max(1f, Mathf.Max(previewRect.width, previewRect.height)));
                var pixelWidth = Mathf.Max(64, Mathf.RoundToInt(previewRect.width * pixelScale));
                var pixelHeight = Mathf.Max(64, Mathf.RoundToInt(previewRect.height * pixelScale));

                if (_previewDirty || pixelWidth != _renderedPreviewWidth || pixelHeight != _renderedPreviewHeight)
                {
                    _renderer.RenderPreview(pixelWidth, pixelHeight, _settings);
                    _renderedPreviewWidth = pixelWidth;
                    _renderedPreviewHeight = pixelHeight;
                    _previewDirty = false;
                }

                var texture = _renderer.CurrentPreview;

                if (texture != null)
                    GUI.DrawTexture(previewRect, texture, ScaleMode.StretchToFill, true);

                _renderError = null;
            }
            catch (Exception exception)
            {
                if (_renderError != exception.Message)
                {
                    _renderError = exception.Message;
                    Debug.LogException(exception);
                }

                EditorGUI.HelpBox(previewRect, "Preview render failed: " + _renderError, MessageType.Error);
            }
        }

        private void DrawSettings()
        {
            EditorGUILayout.LabelField("Item", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            var item = (ItemDataSo)EditorGUILayout.ObjectField("Item Data", _itemData, typeof(ItemDataSo), false);

            if (EditorGUI.EndChangeCheck())
                SetItemData(item);

            EditorGUI.BeginChangeCheck();
            _width = Mathf.Max(1, EditorGUILayout.DelayedIntField("Width", _width));
            _height = Mathf.Max(1, EditorGUILayout.DelayedIntField("Height", _height));

            if (EditorGUI.EndChangeCheck())
                ApplyDimensions();

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Render", EditorStyles.boldLabel);

            _settings.CellPixels = EditorGUILayout.IntSlider("Cell Pixels", _settings.CellPixels, 64, 512);

            var superSamplingOptions = new[] { 1, 2, 4 };
            var superSamplingLabels = new[] { "1x", "2x", "4x" };
            var superSamplingIndex = Mathf.Max(0, Array.IndexOf(superSamplingOptions, _settings.SuperSampling));
            superSamplingIndex = EditorGUILayout.Popup("Super Sampling", superSamplingIndex, superSamplingLabels);
            _settings.SuperSampling = superSamplingOptions[Mathf.Clamp(superSamplingIndex, 0, superSamplingOptions.Length - 1)];

            _settings.Orthographic = EditorGUILayout.Toggle("Orthographic", _settings.Orthographic);
            _settings.Stretch = EditorGUILayout.Toggle("Stretch To Slots", _settings.Stretch);
            _settings.Zoom = EditorGUILayout.Slider("Zoom", _settings.Zoom, 0.4f, 3f);
            _settings.LightPreset = (ItemIconLightPreset)EditorGUILayout.EnumPopup("Light Preset", _settings.LightPreset);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Rotation Presets", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Yaw {_yaw:0}  Pitch {_pitch:0}  Roll {_roll:0}", EditorStyles.miniLabel);
            DrawRotationPresets();

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);

            if (_itemData == null)
            {
                EditorGUILayout.BeginHorizontal();
                _outputFolder = EditorGUILayout.TextField("Folder", _outputFolder);

                if (GUILayout.Button("...", GUILayout.Width(28f)))
                {
                    var selected = EditorUtility.OpenFolderPanel("Icon Output Folder", Application.dataPath, string.Empty);

                    if (!string.IsNullOrEmpty(selected))
                    {
                        var relative = ItemIconRenderer.GetProjectRelativePath(selected);

                        if (relative != null)
                            _outputFolder = relative;
                        else
                            SetStatus("Folder must be inside Assets.", MessageType.Warning);
                    }
                }

                EditorGUILayout.EndHorizontal();
            }
            else
            {
                EditorGUILayout.LabelField("Path", GetOutputPath());
            }

            _settings.AutoAssignIcon = EditorGUILayout.Toggle("Auto Assign Icon", _settings.AutoAssignIcon);
            _settings.OverwriteExisting = EditorGUILayout.Toggle("Overwrite Existing", _settings.OverwriteExisting);

            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Render & Save", GUILayout.Height(28f)))
                RenderAndSave();

            if (GUILayout.Button("Reset Rotation", GUILayout.Height(28f)))
                ResetRotation();

            if (GUILayout.Button("Auto Frame", GUILayout.Height(28f)))
                ResetFraming();

            EditorGUILayout.EndHorizontal();
            _showGridPreview = EditorGUILayout.ToggleLeft("Show Inventory Preview", _showGridPreview);
        }

        private void DrawInventoryPreview()
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Inventory Preview", EditorStyles.boldLabel);

            var rect = GUILayoutUtility.GetRect(300f, 300f, GUILayout.ExpandWidth(false));

            if (Event.current.type != EventType.Repaint)
                return;

            if (_gridStyle == null)
                _gridStyle = FindGridStyle();

            if (_gridStyle == null)
            {
                EditorGUI.HelpBox(rect, "GridStyle asset not found.", MessageType.Warning);
                return;
            }

            const int cells = 6;
            var cell = Mathf.Max(8, Mathf.FloorToInt(Mathf.Min(rect.width, rect.height) / cells));
            var gridSize = cell * cells;
            var origin = new Vector2(
                rect.x + (rect.width - gridSize) * 0.5f,
                rect.y + (rect.height - gridSize) * 0.5f);
            var gridRect = new Rect(origin.x, origin.y, gridSize, gridSize);

            var background = _gridStyle.BackgroundColor;
            background.a *= _gridStyle.BackgroundOpacity;
            EditorGUI.DrawRect(gridRect, background);

            DrawPattern(gridRect, _gridStyle, cell);
            DrawGridLines(gridRect, _gridStyle, cell);

            var itemWidth = _width;
            var itemHeight = _height;
            var startX = Mathf.Max(0, (cells - itemWidth) / 2);
            var startY = Mathf.Max(0, (cells - itemHeight) / 2);
            var itemRect = new Rect(
                origin.x + startX * cell,
                origin.y + startY * cell,
                Mathf.Min(itemWidth, cells) * cell,
                Mathf.Min(itemHeight, cells) * cell);

            var rarity = _itemData?.Rarity;

            if (rarity?.Gradient != null)
            {
                var gradientTexture = GetRarityTexture(rarity.Gradient);
                var padding = Mathf.Clamp(Mathf.RoundToInt(rarity.Padding.x * cell / 64f), 0, cell / 2);
                var padded = new Rect(
                    itemRect.x + padding,
                    itemRect.y + padding,
                    Mathf.Max(1f, itemRect.width - padding * 2f),
                    Mathf.Max(1f, itemRect.height - padding * 2f));

                if (gradientTexture != null)
                    GUI.DrawTexture(padded, gradientTexture, ScaleMode.StretchToFill, true);
            }

            if (_renderer.HasInstance)
            {
                const int maxIconPixels = 512;
                var pixelScale = Mathf.Min(1f, maxIconPixels / Mathf.Max(1f, Mathf.Max(itemRect.width, itemRect.height)));
                var pixelWidth = Mathf.Max(32, Mathf.RoundToInt(itemRect.width * pixelScale));
                var pixelHeight = Mathf.Max(32, Mathf.RoundToInt(itemRect.height * pixelScale));

                if (_iconDirty || pixelWidth != _renderedIconWidth || pixelHeight != _renderedIconHeight)
                {
                    _renderer.RenderIconPreview(pixelWidth, pixelHeight, _settings);
                    _renderedIconWidth = pixelWidth;
                    _renderedIconHeight = pixelHeight;
                    _iconDirty = false;
                }

                var texture = _renderer.CurrentIcon;

                if (texture != null)
                    GUI.DrawTexture(itemRect, texture, ScaleMode.StretchToFill, true);
            }

            DrawBorder(itemRect, _gridStyle);
        }

        private void DrawFooter()
        {
            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, _statusType);
        }

        private void HandlePreviewInput(Rect rect)
        {
            var current = Event.current;

            switch (current.type)
            {
                case EventType.MouseDown:
                    if (current.button == 0 && rect.Contains(current.mousePosition))
                    {
                        _isDragging = true;
                        _lastMousePosition = current.mousePosition;
                        current.Use();
                    }
                    break;

                case EventType.MouseDrag:
                    if (_isDragging)
                    {
                        var delta = current.mousePosition - _lastMousePosition;
                        _lastMousePosition = current.mousePosition;
                        _yaw += delta.x * 0.5f;
                        _pitch -= delta.y * 0.5f;
                        _renderer.SetRotation(_yaw, _pitch, _roll);
                        MarkDirty();
                        Repaint();
                        current.Use();
                    }
                    break;

                case EventType.MouseUp:
                    if (_isDragging)
                    {
                        _isDragging = false;
                        MarkDirty();
                        Repaint();
                        current.Use();
                    }
                    break;

                case EventType.ScrollWheel:
                    if (rect.Contains(current.mousePosition))
                    {
                        _settings.Zoom = Mathf.Clamp(_settings.Zoom + current.delta.y * 0.03f, 0.4f, 3f);
                        MarkDirty();
                        Repaint();
                        current.Use();
                    }
                    break;
            }
        }

        private void RenderAndSave()
        {
            if (_prefab == null)
            {
                SetStatus("Select a prefab first.", MessageType.Warning);
                return;
            }

            if (!_renderer.HasInstance)
            {
                SetStatus("Selected prefab has no renderers.", MessageType.Warning);
                return;
            }

            ApplyDimensions();

            var cell = Mathf.Max(32, _settings.CellPixels);
            var width = Mathf.Max(1, _width) * cell;
            var height = Mathf.Max(1, _height) * cell;

            var largest = Mathf.Max(width, height);

            if (largest > 2048)
            {
                var scale = 2048f / largest;
                width = Mathf.Max(1, Mathf.RoundToInt(width * scale));
                height = Mathf.Max(1, Mathf.RoundToInt(height * scale));
            }

            var assetPath = GetOutputPath();

            if (string.IsNullOrEmpty(assetPath))
            {
                SetStatus("Invalid output path.", MessageType.Warning);
                return;
            }

            if (!_settings.OverwriteExisting && File.Exists(ToAbsolutePath(assetPath)))
            {
                SetStatus("Icon already exists: " + assetPath, MessageType.Warning);
                return;
            }

            var texture = _renderer.RenderFinal(width, height, _settings.Stretch, _settings);

            try
            {
                if (!ItemIconRenderer.WritePng(texture, assetPath, out var error))
                {
                    SetStatus(error, MessageType.Error);
                    return;
                }

                var sprite = ItemIconRenderer.LoadSprite(assetPath);

                if (_settings.AutoAssignIcon && _itemData != null && sprite != null)
                    ItemIconRenderer.AssignIcon(_itemData, sprite);

                SetStatus("Saved icon: " + assetPath, MessageType.Info);
                _settings.Save();
            }
            finally
            {
                if (texture != null)
                    DestroyImmediate(texture);
            }

            Repaint();
        }

        private void SetPrefab(GameObject prefab)
        {
            if (prefab != null)
            {
                var path = AssetDatabase.GetAssetPath(prefab);

                if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    SetStatus("Select a prefab asset.", MessageType.Warning);
                    prefab = null;
                }
            }

            _prefab = prefab;
            _matchingItems = prefab != null ? FindMatchingItems(prefab) : new List<ItemDataSo>();
            _matchingIndex = 0;
            _itemData = _matchingItems.Count > 0 ? _matchingItems[0] : null;
            _width = _itemData != null ? _itemData.Width : 1;
            _height = _itemData != null ? _itemData.Height : 1;
            _yaw = 0f;
            _pitch = 0f;
            _roll = 0f;
            _renderError = null;
            MarkDirty();
            _settings.Zoom = 1f;

            if (prefab != null)
            {
                _settings.LastPrefabPath = AssetDatabase.GetAssetPath(prefab);
                _settings.Save();
            }

            _renderer.SetPrefab(prefab);
            _renderer.ResetRotation();
            Repaint();
        }

        private void SetItemData(ItemDataSo item)
        {
            _itemData = item;

            if (item != null)
            {
                _width = item.Width;
                _height = item.Height;
            }

            MarkDirty();
            Repaint();
        }

        private void ApplyDimensions()
        {
            if (_itemData == null)
                return;

            if (_itemData.Width == _width && _itemData.Height == _height)
                return;

            Undo.RecordObject(_itemData, "Change Item Dimensions");

            var serialized = new SerializedObject(_itemData);
            var widthProperty = serialized.FindProperty("width");
            var heightProperty = serialized.FindProperty("height");

            if (widthProperty != null)
                widthProperty.intValue = _width;

            if (heightProperty != null)
                heightProperty.intValue = _height;

            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(_itemData);
            AssetDatabase.SaveAssets();
            MarkDirty();
        }

        private void DrawRotationPresets()
        {
            EditorGUILayout.BeginHorizontal();
            PresetButton("Front", 0f, 0f, 0f);
            PresetButton("Back", 180f, 0f, 0f);
            PresetButton("Left", 90f, 0f, 0f);
            PresetButton("Right", -90f, 0f, 0f);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            PresetButton("Top", 0f, -90f, 0f);
            PresetButton("Bottom", 0f, 90f, 0f);
            PresetButton("Iso 45", 45f, -20f, 0f);
            PresetButton("Iso 135", 135f, -20f, 0f);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            PresetButton("Iso 225", -135f, -20f, 0f);
            PresetButton("Iso 315", -45f, -20f, 0f);
            PresetButton("Roll 0", _yaw, _pitch, 0f);
            PresetButton("Roll 90", _yaw, _pitch, 90f);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            StepButton("Yaw -15", -15f, 0f);
            StepButton("Yaw +15", 15f, 0f);
            StepButton("Pitch -15", 0f, -15f);
            StepButton("Pitch +15", 0f, 15f);
            EditorGUILayout.EndHorizontal();
        }

        private void PresetButton(string label, float yaw, float pitch, float roll)
        {
            if (GUILayout.Button(label, GUILayout.Height(22f)))
                ApplyRotation(yaw, pitch, roll);
        }

        private void StepButton(string label, float yawDelta, float pitchDelta)
        {
            if (GUILayout.Button(label, GUILayout.Height(22f)))
                ApplyRotation(_yaw + yawDelta, _pitch + pitchDelta, _roll);
        }

        private void ApplyRotation(float yaw, float pitch, float roll)
        {
            _yaw = yaw;
            _pitch = pitch;
            _roll = roll;
            _renderer.SetRotation(_yaw, _pitch, _roll);
            MarkDirty();
            Repaint();
        }

        private void ResetRotation()
        {
            ApplyRotation(0f, 0f, 0f);
        }

        private void ResetFraming()
        {
            _settings.Zoom = 1f;
            _settings.Save();
            MarkDirty();
            Repaint();
        }

        private string GetOutputPath()
        {
            if (_itemData != null)
            {
                var itemPath = AssetDatabase.GetAssetPath(_itemData);

                if (!string.IsNullOrEmpty(itemPath))
                {
                    var directory = Path.GetDirectoryName(itemPath)?.Replace('\\', '/');

                    if (!string.IsNullOrEmpty(directory))
                        return directory + "/" + _itemData.name + "_Icon.png";
                }
            }

            if (string.IsNullOrEmpty(_outputFolder))
                return null;

            var baseName = _prefab != null ? _prefab.name : "NewItem";
            return _outputFolder.TrimEnd('/') + "/" + baseName + "_Icon.png";
        }

        private static string ToAbsolutePath(string assetPath)
        {
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;

            if (string.IsNullOrEmpty(projectRoot))
                return assetPath;

            return Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        }

        private static List<ItemDataSo> FindMatchingItems(GameObject prefab)
        {
            var result = new List<ItemDataSo>();
            var prefabPath = AssetDatabase.GetAssetPath(prefab);

            if (string.IsNullOrEmpty(prefabPath))
                return result;

            var guids = new HashSet<string>();

            foreach (var filter in new[] { "t:ItemDataSo", "t:WeaponItemSo" })
            {
                foreach (var guid in AssetDatabase.FindAssets(filter))
                    guids.Add(guid);
            }

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var item = AssetDatabase.LoadAssetAtPath<ItemDataSo>(path);

                if (item == null || item.WorldPrefab == null)
                    continue;

                if (AssetDatabase.GetAssetPath(item.WorldPrefab) == prefabPath)
                    result.Add(item);
            }

            result.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
            return result;
        }

        private static GridStyleSo FindGridStyle()
        {
            var guids = AssetDatabase.FindAssets("t:GridStyleSo");

            if (guids.Length == 0)
                return null;

            return AssetDatabase.LoadAssetAtPath<GridStyleSo>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private Texture2D GetRarityTexture(Gradient gradient)
        {
            if (gradient == null)
                return null;

            if (_rarityTexture != null && _rarityGradient == gradient)
                return _rarityTexture;

            if (_rarityTexture != null)
                DestroyImmediate(_rarityTexture);

            const int height = 64;
            _rarityTexture = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                name = "ItemIconRarity",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var colors = new Color[height];

            for (var i = 0; i < height; i++)
                colors[i] = gradient.Evaluate(i / (height - 1f));

            _rarityTexture.SetPixels(colors);
            _rarityTexture.Apply(false, true);
            _rarityGradient = gradient;
            return _rarityTexture;
        }

        private void DrawChecker(Rect rect)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            if (_checkerTexture == null)
                _checkerTexture = CreateCheckerTexture();

            var coordinates = new Rect(0f, 0f, rect.width / 16f, rect.height / 16f);
            GUI.DrawTextureWithTexCoords(rect, _checkerTexture, coordinates, true);
        }

        private static Texture2D CreateCheckerTexture()
        {
            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ItemIconChecker",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point,
            };

            var colors = new Color[size * size];

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var lightCell = ((x / 8) + (y / 8)) % 2 == 0;
                    colors[y * size + x] = lightCell
                        ? new Color(0.35f, 0.35f, 0.35f, 1f)
                        : new Color(0.25f, 0.25f, 0.25f, 1f);
                }
            }

            texture.SetPixels(colors);
            texture.Apply(false, true);
            return texture;
        }

        private static void DrawPattern(Rect rect, GridStyleSo grid, int cell)
        {
            switch (grid.BackgroundPattern)
            {
                case GridBackgroundPattern.Checker:
                    for (var y = 0; y < rect.height; y += cell)
                    {
                        for (var x = 0; x < rect.width; x += cell)
                        {
                            if ((((int)(x / cell) + (int)(y / cell)) & 1) == 0)
                                EditorGUI.DrawRect(new Rect(rect.x + x, rect.y + y, cell, cell), grid.PatternColor);
                        }
                    }
                    break;

                case GridBackgroundPattern.Dots:
                    var dot = Mathf.Max(2, cell / 6);

                    for (var y = 0; y < rect.height; y += cell)
                    {
                        for (var x = 0; x < rect.width; x += cell)
                        {
                            EditorGUI.DrawRect(
                                new Rect(rect.x + x + cell / 2 - dot / 2, rect.y + y + cell / 2 - dot / 2, dot, dot),
                                grid.PatternColor);
                        }
                    }
                    break;

                case GridBackgroundPattern.HorizontalStripes:
                case GridBackgroundPattern.DiagonalStripes:
                case GridBackgroundPattern.Crosshatch:
                case GridBackgroundPattern.Bayer:
                    for (var y = 0; y < rect.height; y += cell * 2)
                        EditorGUI.DrawRect(new Rect(rect.x, rect.y + y, rect.width, Mathf.Max(1, cell / 3)), grid.PatternColor);
                    break;
            }
        }

        private static void DrawGridLines(Rect rect, GridStyleSo grid, int cell)
        {
            var thickness = Mathf.Max(1f, grid.LineThickness);
            var count = Mathf.RoundToInt(rect.width / cell);

            for (var i = 0; i <= count; i++)
                EditorGUI.DrawRect(new Rect(rect.x + i * cell, rect.y, thickness, rect.height), grid.LineColor);

            count = Mathf.RoundToInt(rect.height / cell);

            for (var i = 0; i <= count; i++)
                EditorGUI.DrawRect(new Rect(rect.x, rect.y + i * cell, rect.width, thickness), grid.LineColor);
        }

        private static void DrawBorder(Rect rect, GridStyleSo grid)
        {
            var thickness = Mathf.Max(1f, grid.BorderThickness);
            var color = grid.BorderColor;

            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        private void SetStatus(string message, MessageType type)
        {
            _status = message;
            _statusType = type;
        }
    }
}
