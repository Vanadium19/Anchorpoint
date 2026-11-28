using UnityEngine;

namespace InventoryModule
{
    [CreateAssetMenu(fileName = "GridStyle", menuName = "Game/Configs/Inventory/GridStyle")]
    public sealed class GridStyleSo : ScriptableObject
    {
        [Header("Background")]
        [SerializeField] private Color backgroundColor = new(0.15f, 0.15f, 0.15f, 1f);
        [SerializeField, Range(0f, 1f)] private float backgroundOpacity = 1f;
        [SerializeField] private GridBackgroundPattern backgroundPattern = GridBackgroundPattern.Solid;
        [SerializeField] private Color patternColor = new(0.1f, 0.1f, 0.1f, 1f);
        [SerializeField, Min(1)] private int patternCellSize = 2;

        [Header("Lines")]
        [SerializeField] private Color lineColor = new(0.4f, 0.4f, 0.4f, 1f);
        [SerializeField, Min(1f)] private float lineThickness = 1f;

        [Header("Border")]
        [SerializeField] private Color borderColor = new(0.4f, 0.4f, 0.4f, 1f);
        [SerializeField, Min(1f)] private float borderThickness = 1f;

        [Header("Highlight")]
        [SerializeField] private Color highlightColor = new(0f, 1f, 0f, 0.3f);
        [SerializeField] private Color errorColor = new(1f, 0f, 0f, 0.3f);
        [SerializeField] private Color highlightBorderColor = new(0f, 1f, 0f, 0.8f);
        [SerializeField] private Color errorBorderColor = new(1f, 0f, 0f, 0.8f);

        public Color BackgroundColor => backgroundColor;
        public float BackgroundOpacity => backgroundOpacity;
        public GridBackgroundPattern BackgroundPattern => backgroundPattern;
        public Color PatternColor => patternColor;
        public int PatternCellSize => patternCellSize;
        public Color LineColor => lineColor;
        public float LineThickness => lineThickness;
        public Color BorderColor => borderColor;
        public float BorderThickness => borderThickness;
        public Color HighlightColor => highlightColor;
        public Color ErrorColor => errorColor;
        public Color HighlightBorderColor => highlightBorderColor;
        public Color ErrorBorderColor => errorBorderColor;
    }
}
