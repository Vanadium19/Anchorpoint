using BaseModule;
using UnityEngine;

namespace LootContainerModule
{
    public sealed class LootContainerLidView : MonoBehaviour
    {
        private const float AngleEpsilon = 0.5f;

        [SerializeField] private Transform lid;
        [SerializeField] private float closedAngle;
        [SerializeField] private float openAngle = -90f;
        [SerializeField, Min(0f)] private float openDuration = 0.45f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;

        private float _currentAngle;
        private float _startAngle;
        private float _targetAngle;
        private float _deltaAngle;
        private float _elapsed;
        private float _duration;
        private bool _isAnimating;
        private bool _isPaused;

        private void Awake()
        {
            if (lid == null)
                lid = transform;

            _currentAngle = closedAngle;
            ApplyAngle();
        }

        private void OnEnable()
        {
            PauseState.PauseChanged += OnPauseChanged;
            _isPaused = PauseState.IsPaused;
        }

        private void OnDisable() => PauseState.PauseChanged -= OnPauseChanged;

        public void Open()
        {
            if (IsNear(openAngle))
                return;

            PlaySound(openClip);
            AnimateTo(openAngle);
        }

        public void Close()
        {
            if (IsNear(closedAngle))
                return;

            PlaySound(closeClip);
            AnimateTo(closedAngle);
        }

        private void Update()
        {
            if (_isPaused || !_isAnimating)
                return;

            _elapsed += Time.deltaTime;
            var progress = _duration <= 0f ? 1f : Mathf.Clamp01(_elapsed / _duration);
            var eased = Mathf.SmoothStep(0f, 1f, progress);
            _currentAngle = _startAngle + _deltaAngle * eased;
            ApplyAngle();

            if (progress < 1f)
                return;

            _currentAngle = _targetAngle;
            _isAnimating = false;
            ApplyAngle();
        }

        private void AnimateTo(float targetAngle)
        {
            var distance = Mathf.Abs(Mathf.DeltaAngle(_currentAngle, targetAngle));

            if (distance <= AngleEpsilon || openDuration <= 0f)
            {
                _currentAngle = targetAngle;
                _isAnimating = false;
                ApplyAngle();
                return;
            }

            _startAngle = _currentAngle;
            _targetAngle = targetAngle;
            _deltaAngle = Mathf.DeltaAngle(_startAngle, _targetAngle);
            _elapsed = 0f;
            _duration = openDuration;
            _isAnimating = true;
        }

        private void ApplyAngle()
        {
            var euler = lid.localEulerAngles;
            euler.y = _currentAngle;
            lid.localEulerAngles = euler;
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
        }

        private bool IsNear(float angle) => Mathf.Abs(Mathf.DeltaAngle(_currentAngle, angle)) <= AngleEpsilon;

        private void OnPauseChanged(bool isPaused) => _isPaused = isPaused;
    }
}

