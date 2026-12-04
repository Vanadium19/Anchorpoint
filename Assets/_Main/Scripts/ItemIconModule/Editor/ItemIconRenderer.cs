using System;
using System.IO;
using InventoryModule;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ItemIconModule
{
    internal sealed class ItemIconRenderer : IDisposable
    {
        private const int PreviewMaxDimension = 512;

        private readonly Scene _scene;
        private readonly GameObject _environment;
        private readonly Camera _camera;
        private readonly Light _keyLight;
        private readonly Light _fillLight;
        private readonly Light _rimLight;
        private readonly Light _bottomLight;

        private GameObject _pivot;
        private GameObject _instance;
        private Material _compositeMaterial;
        private RenderTexture _previewTexture;
        private RenderTexture _previewBlack;
        private RenderTexture _previewWhite;
        private RenderTexture _previewBlackFinal;
        private RenderTexture _previewWhiteFinal;
        private RenderTexture _iconTexture;
        private bool _hasRenderers;
        private Vector3 _framingCenter;
        private float _framingRadius = 1f;

        public bool HasInstance => _instance != null && _hasRenderers;
        public GameObject Instance => _instance;
        public RenderTexture CurrentPreview => _previewTexture;
        public RenderTexture CurrentIcon => _iconTexture;

        public ItemIconRenderer()
        {
            _scene = EditorSceneManager.NewPreviewScene();

            _environment = new GameObject("ItemIconEnvironment");
            _camera = CreateCamera(_environment.transform);
            _keyLight = CreateLight("Key", _environment.transform, new Vector3(35f, -30f, 0f), new Color(1f, 0.97f, 0.92f), 1.15f);
            _fillLight = CreateLight("Fill", _environment.transform, new Vector3(20f, 150f, 0f), new Color(0.75f, 0.85f, 1f), 0.55f);
            _rimLight = CreateLight("Rim", _environment.transform, new Vector3(-25f, 210f, 0f), new Color(1f, 1f, 1f), 0.75f);
            _bottomLight = CreateLight("Bottom", _environment.transform, new Vector3(75f, 0f, 0f), new Color(0.9f, 0.9f, 0.9f), 0.2f);

            SceneManager.MoveGameObjectToScene(_environment, _scene);
            _camera.scene = _scene;

            _compositeMaterial = CreateCompositeMaterial();
        }

        public void SetPrefab(GameObject prefab)
        {
            ClearInstance();

            if (prefab == null)
                return;

            _instance = UnityEngine.Object.Instantiate(prefab);
            _instance.name = prefab.name + " (Icon Preview)";
            _instance.hideFlags = HideFlags.HideAndDontSave;
            SceneManager.MoveGameObjectToScene(_instance, _scene);

            _pivot = new GameObject("ItemIconPivot");
            _pivot.hideFlags = HideFlags.HideAndDontSave;
            SceneManager.MoveGameObjectToScene(_pivot, _scene);
            _instance.transform.SetParent(_pivot.transform, true);

            var bounds = CalculateBounds(_instance);

            if (bounds.size.sqrMagnitude > 0f)
                _instance.transform.position -= bounds.center;

            _hasRenderers = HasRenderers(_instance);
            _framingCenter = _pivot.transform.position;
            _framingRadius = Mathf.Max(bounds.extents.magnitude, 0.0001f);
        }

        public void SetRotation(float yaw, float pitch, float roll)
        {
            if (_pivot != null)
                _pivot.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        }

        public void ResetRotation()
        {
            if (_pivot != null)
                _pivot.transform.localRotation = Quaternion.identity;
        }

        public void ApplyLightPreset(ItemIconLightPreset preset)
        {
            switch (preset)
            {
                case ItemIconLightPreset.Soft:
                    _keyLight.intensity = 0.85f;
                    _fillLight.intensity = 0.8f;
                    _rimLight.intensity = 0.4f;
                    _bottomLight.intensity = 0.35f;
                    break;

                case ItemIconLightPreset.Flat:
                    _keyLight.intensity = 0.7f;
                    _fillLight.intensity = 1f;
                    _rimLight.intensity = 0.5f;
                    _bottomLight.intensity = 0.6f;
                    break;

                default:
                    _keyLight.intensity = 1.15f;
                    _fillLight.intensity = 0.55f;
                    _rimLight.intensity = 0.75f;
                    _bottomLight.intensity = 0.2f;
                    break;
            }
        }

        public RenderTexture RenderPreview(int width, int height, ItemIconSettings settings)
        {
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);
            ConstrainRenderSize(ref width, ref height, PreviewMaxDimension);

            var superSampling = Mathf.Clamp(settings.SuperSampling, 1, 4);
            var renderWidth = width * superSampling;
            var renderHeight = height * superSampling;
            ConstrainRenderSize(ref renderWidth, ref renderHeight, 2048);

            EnsureTexture(ref _previewBlack, renderWidth, renderHeight, 24);
            EnsureTexture(ref _previewWhite, renderWidth, renderHeight, 24);
            EnsureTexture(ref _previewBlackFinal, width, height, 0);
            EnsureTexture(ref _previewWhiteFinal, width, height, 0);
            EnsureTexture(ref _previewTexture, width, height, 0);

            var previousActive = RenderTexture.active;

            try
            {
                RenderColorInto(_previewBlack, renderWidth, renderHeight, settings, Color.black);
                RenderColorInto(_previewWhite, renderWidth, renderHeight, settings, Color.white);

                Graphics.Blit(_previewBlack, _previewBlackFinal);
                Graphics.Blit(_previewWhite, _previewWhiteFinal);
                Composite(_previewTexture, _previewBlackFinal, _previewWhiteFinal);
            }
            finally
            {
                RenderTexture.active = previousActive;
            }

            return _previewTexture;
        }

        public Texture2D RenderFinal(int width, int height, bool stretch, ItemIconSettings settings)
        {
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);

            var destination = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            destination.filterMode = FilterMode.Bilinear;

            var previousActive = RenderTexture.active;
            Texture2D texture = null;

            try
            {
                RenderIconInto(destination, width, height, stretch, settings);
                texture = ReadTexture(destination, width, height);
            }
            finally
            {
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(destination);
            }

            return texture;
        }

        public RenderTexture RenderIconPreview(int width, int height, ItemIconSettings settings)
        {
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);

            EnsureTexture(ref _iconTexture, width, height, 0);

            var previousActive = RenderTexture.active;

            try
            {
                RenderIconInto(_iconTexture, width, height, settings.Stretch, settings);
            }
            finally
            {
                RenderTexture.active = previousActive;
            }

            return _iconTexture;
        }

        private void RenderIconInto(RenderTexture destination, int width, int height, bool stretch, ItemIconSettings settings)
        {
            if (stretch)
            {
                var squareSize = Mathf.Max(width, height);
                var square = RenderTexture.GetTemporary(squareSize, squareSize, 0, RenderTextureFormat.ARGB32);
                square.filterMode = FilterMode.Bilinear;

                try
                {
                    RenderSquareComposite(square, squareSize, settings);
                    Graphics.Blit(square, destination);
                }
                finally
                {
                    RenderTexture.ReleaseTemporary(square);
                }

                return;
            }

            var superSampling = Mathf.Clamp(settings.SuperSampling, 1, 4);
            var renderWidth = width * superSampling;
            var renderHeight = height * superSampling;
            ConstrainRenderSize(ref renderWidth, ref renderHeight, 4096);

            var black = RenderTexture.GetTemporary(renderWidth, renderHeight, 24, RenderTextureFormat.ARGB32);
            var white = RenderTexture.GetTemporary(renderWidth, renderHeight, 24, RenderTextureFormat.ARGB32);
            var blackFinal = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var whiteFinal = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);

            black.filterMode = FilterMode.Bilinear;
            white.filterMode = FilterMode.Bilinear;
            blackFinal.filterMode = FilterMode.Bilinear;
            whiteFinal.filterMode = FilterMode.Bilinear;

            try
            {
                RenderColorInto(black, renderWidth, renderHeight, settings, Color.black);
                RenderColorInto(white, renderWidth, renderHeight, settings, Color.white);
                Graphics.Blit(black, blackFinal);
                Graphics.Blit(white, whiteFinal);
                Composite(destination, blackFinal, whiteFinal);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(black);
                RenderTexture.ReleaseTemporary(white);
                RenderTexture.ReleaseTemporary(blackFinal);
                RenderTexture.ReleaseTemporary(whiteFinal);
            }
        }

        private void RenderSquareComposite(RenderTexture destination, int size, ItemIconSettings settings)
        {
            var superSampling = Mathf.Clamp(settings.SuperSampling, 1, 4);
            var renderSize = size * superSampling;
            ConstrainRenderSize(ref renderSize, ref renderSize, 4096);

            var black = RenderTexture.GetTemporary(renderSize, renderSize, 24, RenderTextureFormat.ARGB32);
            var white = RenderTexture.GetTemporary(renderSize, renderSize, 24, RenderTextureFormat.ARGB32);
            var blackFinal = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            var whiteFinal = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);

            black.filterMode = FilterMode.Bilinear;
            white.filterMode = FilterMode.Bilinear;
            blackFinal.filterMode = FilterMode.Bilinear;
            whiteFinal.filterMode = FilterMode.Bilinear;

            try
            {
                RenderColorInto(black, renderSize, renderSize, settings, Color.black);
                RenderColorInto(white, renderSize, renderSize, settings, Color.white);
                Graphics.Blit(black, blackFinal);
                Graphics.Blit(white, whiteFinal);
                Composite(destination, blackFinal, whiteFinal);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(black);
                RenderTexture.ReleaseTemporary(white);
                RenderTexture.ReleaseTemporary(blackFinal);
                RenderTexture.ReleaseTemporary(whiteFinal);
            }
        }

        public void Dispose()
        {
            ClearInstance();
            ReleaseTexture(ref _previewTexture);
            ReleaseTexture(ref _previewBlack);
            ReleaseTexture(ref _previewWhite);
            ReleaseTexture(ref _previewBlackFinal);
            ReleaseTexture(ref _previewWhiteFinal);
            ReleaseTexture(ref _iconTexture);

            if (_compositeMaterial != null)
            {
                UnityEngine.Object.DestroyImmediate(_compositeMaterial);
                _compositeMaterial = null;
            }

            if (_scene.IsValid())
                EditorSceneManager.ClosePreviewScene(_scene);
        }

        private void Composite(RenderTexture destination, Texture black, Texture white)
        {
            _compositeMaterial.SetTexture("_WhiteTex", white);
            Graphics.Blit(black, destination, _compositeMaterial);
        }

        private void RenderColorInto(RenderTexture target, int width, int height, ItemIconSettings settings, Color background)
        {
            if (!HasInstance)
                return;

            ApplyLightPreset(settings.LightPreset);
            ConfigureCamera(width, height, settings);

            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = background;

            var previous = _camera.targetTexture;
            _camera.targetTexture = target;

            try
            {
                _camera.Render();
            }
            finally
            {
                _camera.targetTexture = previous;
            }
        }

        private void ConfigureCamera(int width, int height, ItemIconSettings settings)
        {
            var aspect = Mathf.Max(0.01f, width / (float)height);
            var radius = Mathf.Max(_framingRadius, 0.0001f);
            var center = _framingCenter;
            var distance = Mathf.Max(radius * 4f, 0.5f);

            _camera.orthographic = settings.Orthographic;
            _camera.aspect = aspect;
            _camera.transform.position = center + Vector3.back * distance;
            _camera.transform.LookAt(center, Vector3.up);

            var zoom = Mathf.Max(0.01f, settings.Zoom);

            var fitRadius = radius / Mathf.Min(1f, aspect);

            if (settings.Orthographic)
            {
                var size = fitRadius / zoom;
                _camera.orthographicSize = Mathf.Max(0.0001f, size);
                _camera.nearClipPlane = Mathf.Max(0.001f, distance - radius * 2f);
                _camera.farClipPlane = distance + radius * 4f;
            }
            else
            {
                _camera.fieldOfView = 35f;
                var halfFov = Mathf.Sin(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                var fitDistance = fitRadius / Mathf.Max(0.0001f, halfFov) / zoom;
                _camera.transform.position = center + Vector3.back * fitDistance;
                _camera.transform.LookAt(center, Vector3.up);
                _camera.nearClipPlane = Mathf.Max(0.001f, fitDistance - radius * 2f);
                _camera.farClipPlane = fitDistance + radius * 4f;
            }
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            var hasBounds = false;
            var bounds = new Bounds(root.transform.position, Vector3.zero);

            foreach (var renderer in renderers)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return bounds;
        }

        private static bool HasRenderers(GameObject root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                    return true;
            }

            return false;
        }

        private void ClearInstance()
        {
            if (_instance != null)
            {
                UnityEngine.Object.DestroyImmediate(_instance);
                _instance = null;
            }

            if (_pivot != null)
            {
                UnityEngine.Object.DestroyImmediate(_pivot);
                _pivot = null;
            }

            _hasRenderers = false;
        }

        private static void EnsureTexture(ref RenderTexture texture, int width, int height, int depth)
        {
            if (texture != null && texture.width == width && texture.height == height)
                return;

            ReleaseTexture(ref texture);

            texture = new RenderTexture(width, height, depth, RenderTextureFormat.ARGB32)
            {
                name = "ItemIconBuffer",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                antiAliasing = 1,
            };

            texture.Create();
        }

        private static void ReleaseTexture(ref RenderTexture texture)
        {
            if (texture == null)
                return;

            texture.Release();
            UnityEngine.Object.DestroyImmediate(texture);
            texture = null;
        }

        private static void ConstrainRenderSize(ref int width, ref int height, int maxDimension)
        {
            var largest = Mathf.Max(width, height);

            if (largest <= maxDimension)
                return;

            var scale = maxDimension / (float)largest;
            width = Mathf.Max(1, Mathf.RoundToInt(width * scale));
            height = Mathf.Max(1, Mathf.RoundToInt(height * scale));
        }

        private static Texture2D ReadTexture(RenderTexture source, int width, int height)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = source;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
            };

            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply(false, false);

            RenderTexture.active = previous;
            return texture;
        }

        private static Camera CreateCamera(Transform parent)
        {
            var gameObject = new GameObject("ItemIconCamera");
            gameObject.transform.SetParent(parent, false);

            var camera = gameObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.cameraType = CameraType.Preview;
            camera.cullingMask = ~0;
            camera.depth = -100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.orthographic = true;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 1000f;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.useOcclusionCulling = false;

            EnsureUniversalCameraData(camera);
            return camera;
        }

        private static Light CreateLight(string name, Transform parent, Vector3 euler, Color color, float intensity)
        {
            var gameObject = new GameObject("ItemIconLight_" + name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localRotation = Quaternion.Euler(euler);

            var light = gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        private static void EnsureUniversalCameraData(Camera camera)
        {
            var type = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");

            if (type == null)
                return;

            var data = camera.GetComponent(type);

            if (data == null)
                data = camera.gameObject.AddComponent(type);

            if (data == null)
                return;

            SetPropertyIfPresent(data, "renderPostProcessing", false);
            SetPropertyIfPresent(data, "antialiasing", 0);
            SetPropertyIfPresent(data, "renderShadows", false);
        }

        private static void SetPropertyIfPresent(object target, string propertyName, object value)
        {
            var property = target.GetType().GetProperty(propertyName);

            if (property == null || !property.CanWrite)
                return;

            var converted = property.PropertyType.IsEnum
                ? Enum.ToObject(property.PropertyType, value)
                : value;

            property.SetValue(target, converted);
        }

        private static Material CreateCompositeMaterial()
        {
            var shader = Shader.Find("Hidden/ItemIcon/AlphaComposite");

            if (shader == null)
                shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Main/Scripts/ItemIconModule/Editor/Shaders/ItemIconAlphaComposite.shader");

            if (shader == null)
                throw new InvalidOperationException("Item icon composite shader not found.");

            return new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        public static string GetProjectRelativePath(string absolutePath)
        {
            var dataPath = Application.dataPath.Replace('\\', '/');
            absolutePath = absolutePath.Replace('\\', '/');

            if (!absolutePath.StartsWith(dataPath, StringComparison.OrdinalIgnoreCase))
                return null;

            return "Assets" + absolutePath.Substring(dataPath.Length);
        }

        public static bool WritePng(Texture2D texture, string assetPath, out string error)
        {
            error = null;

            if (texture == null)
            {
                error = "No texture to save.";
                return false;
            }

            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;

            if (string.IsNullOrEmpty(projectRoot))
            {
                error = "Unable to resolve project root.";
                return false;
            }

            var fullPath = Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
            var directory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllBytes(fullPath, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is not TextureImporter importer)
            {
                error = "Failed to get TextureImporter.";
                return false;
            }

            var maxSize = Mathf.NextPowerOfTwo(Mathf.Max(texture.width, texture.height));
            maxSize = Mathf.Clamp(maxSize, 32, 2048);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 100f;
            importer.maxTextureSize = maxSize;
            importer.SaveAndReimport();

            return true;
        }

        public static Sprite LoadSprite(string assetPath) => AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

        public static void AssignIcon(ItemDataSo itemData, Sprite sprite)
        {
            if (itemData == null)
                return;

            Undo.RecordObject(itemData, "Assign Item Icon");

            var serialized = new SerializedObject(itemData);
            var property = serialized.FindProperty("icon");

            if (property != null)
            {
                property.objectReferenceValue = sprite;
                serialized.ApplyModifiedProperties();
            }

            EditorUtility.SetDirty(itemData);
            AssetDatabase.SaveAssets();
        }
    }
}
