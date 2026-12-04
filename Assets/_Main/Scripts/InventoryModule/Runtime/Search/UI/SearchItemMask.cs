using UnityEngine;
using UnityEngine.EventSystems;

namespace InventoryModule
{
    public sealed class SearchItemMask : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private RectTransform _magnifier;

        private SearchMagnifierMotion _motion;
        private float _radius;
        private float _speed;
        private float _phase;
        private bool _isCurrent;

        public void Configure(
            RectTransform magnifier,
            SearchMagnifierMotion motion,
            float radius,
            float speed)
        {
            _magnifier = magnifier;
            _motion = motion;
            _radius = Mathf.Max(0f, radius);
            _speed = Mathf.Max(0f, speed);
            _phase = Random.value * Mathf.PI * 2f;
        }

        public void Apply(bool revealed, bool isCurrent)
        {
            if (revealed)
            {
                _isCurrent = false;

                if (gameObject.activeSelf)
                    gameObject.SetActive(false);

                return;
            }

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            _isCurrent = isCurrent;

            if (_magnifier == null)
                return;

            _magnifier.gameObject.SetActive(_isCurrent);

            if (_isCurrent)
                _magnifier.anchoredPosition = GetOffset(Time.unscaledTime);
        }

        public void OnBeginDrag(PointerEventData eventData) { }

        public void OnDrag(PointerEventData eventData) { }

        public void OnEndDrag(PointerEventData eventData) { }

        public void OnPointerClick(PointerEventData eventData) { }

        private void Update()
        {
            if (!_isCurrent || _magnifier == null)
                return;

            var time = Time.unscaledTime * _speed + _phase;
            _magnifier.anchoredPosition = GetOffset(time);
            _magnifier.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 0.7f) * 10f);
        }

        private Vector2 GetOffset(float time)
        {
            var radius = _radius;
            var offset = _motion switch
            {
                SearchMagnifierMotion.HorizontalSine => new Vector2(Mathf.Sin(time) * radius, Mathf.Sin(time * 2f) * radius * 0.35f),
                SearchMagnifierMotion.VerticalSine => new Vector2(Mathf.Sin(time * 2f) * radius * 0.35f, Mathf.Sin(time) * radius),
                SearchMagnifierMotion.FigureEight => new Vector2(Mathf.Cos(time) * radius, Mathf.Sin(time) * Mathf.Cos(time) * radius * 0.6f),
                SearchMagnifierMotion.RandomDrift => new Vector2(
                    (Mathf.PerlinNoise(time * 0.35f, 0.1f) - 0.5f) * 2f * radius,
                    (Mathf.PerlinNoise(0.1f, time * 0.35f) - 0.5f) * 2f * radius),
                _ => new Vector2(Mathf.Cos(time) * radius, Mathf.Sin(time) * radius)
            };

            return offset;
        }
    }
}


