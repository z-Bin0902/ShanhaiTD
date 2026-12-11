using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// Kingdom-Rush-style tactile press squash and underdamped spring release for uGUI buttons.
    /// Modifies only <c>localScale</c> (never <c>anchoredPosition</c> or raycast hit targets)
    /// and respects <see cref="ExperienceSettings.ReducedMotion"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiTactileSpring :
        MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerExitHandler
    {
        private const float PressScale = 0.92f;
        private const float ReleaseDuration = 0.22f;

        private Selectable _selectable;
        private bool _isPressed;
        private float _releaseElapsed = ReleaseDuration + 1f;
        private float _releaseStartScale = 1f;
        private float _currentScale = 1f;

        public bool IsAnimating => _isPressed || _releaseElapsed < ReleaseDuration;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        private void OnEnable()
        {
            _isPressed = false;
            _releaseElapsed = ReleaseDuration + 1f;
            _currentScale = 1f;
            transform.localScale = Vector3.one;
        }

        private void OnDisable()
        {
            _isPressed = false;
            _currentScale = 1f;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (ExperienceSettings.ReducedMotion)
            {
                return;
            }

            if (_selectable != null && !_selectable.IsInteractable())
            {
                return;
            }

            _isPressed = true;
            _currentScale = Mathf.Min(_currentScale, 0.965f);
            transform.localScale = new Vector3(_currentScale, _currentScale, 1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPressed)
            {
                return;
            }

            _isPressed = false;
            _releaseStartScale = _currentScale;
            _releaseElapsed = 0f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isPressed)
            {
                return;
            }

            _isPressed = false;
            _releaseStartScale = _currentScale;
            _releaseElapsed = 0f;
        }

        /// <summary>Triggers a celebratory spring pop programmatically (e.g. when a stat or button activates).</summary>
        public void TriggerBounce(float startScale = 1.14f)
        {
            if (ExperienceSettings.ReducedMotion)
            {
                transform.localScale = Vector3.one;
                return;
            }

            _isPressed = false;
            _currentScale = startScale;
            _releaseStartScale = startScale;
            _releaseElapsed = 0f;
            transform.localScale = new Vector3(startScale, startScale, 1f);
        }

        private void LateUpdate()
        {
            if (ExperienceSettings.ReducedMotion)
            {
                if (_currentScale != 1f)
                {
                    _currentScale = 1f;
                    transform.localScale = Vector3.one;
                }
                return;
            }

            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_isPressed)
            {
                _currentScale = Mathf.Lerp(_currentScale, PressScale, 1f - Mathf.Exp(-34f * dt));
                transform.localScale = new Vector3(_currentScale, _currentScale, 1f);
                return;
            }

            if (_releaseElapsed < ReleaseDuration)
            {
                _releaseElapsed += dt;
                if (_releaseElapsed >= ReleaseDuration)
                {
                    _currentScale = 1f;
                    transform.localScale = Vector3.one;
                    return;
                }

                var t = Mathf.Clamp01(_releaseElapsed / ReleaseDuration);
                // Underdamped spring curve: 0.92 -> 1.065 -> 0.985 -> 1.00
                var damper = Mathf.Exp(-6.2f * t);
                var wave = Mathf.Cos(t * Mathf.PI * 2.2f);
                var delta = _releaseStartScale - 1f;
                // Ensure an energetic overshoot bounce even from a brief single-frame tap
                if (Mathf.Abs(delta) < 0.03f)
                {
                    delta = -0.075f;
                }
                _currentScale = 1f + delta * damper * wave;
                transform.localScale = new Vector3(_currentScale, _currentScale, 1f);
            }
        }
    }

    /// <summary>
    /// Elastic pop-in entrance for modal scroll cards, bottom tower trays, and banners.
    /// Uses pure scale spring (zero alpha fade) so surface colors remain 100% opaque from frame 0.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiModalPopIn : MonoBehaviour
    {
        public float Duration = 0.20f;
        public float InitialScale = 0.86f;
        public bool HorizontalUnfurlOnly;

        private float _elapsed;

        private void OnEnable()
        {
            if (ExperienceSettings.ReducedMotion)
            {
                _elapsed = Duration + 1f;
                transform.localScale = Vector3.one;
                return;
            }

            _elapsed = 0f;
            ApplyScale(InitialScale);
        }

        private void OnDisable()
        {
            transform.localScale = Vector3.one;
        }

        public void Replay()
        {
            OnEnable();
        }

        private void LateUpdate()
        {
            if (_elapsed >= Duration)
            {
                return;
            }

            if (ExperienceSettings.ReducedMotion)
            {
                _elapsed = Duration;
                transform.localScale = Vector3.one;
                return;
            }

            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_elapsed >= Duration)
            {
                transform.localScale = Vector3.one;
                return;
            }

            var t = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, Duration));
            // Classic cartoon spring-out with gentle +3.5% overshoot
            var s = 1f - (1f - InitialScale) * Mathf.Exp(-6.5f * t) * Mathf.Cos(t * Mathf.PI * 1.65f);
            ApplyScale(s);
        }

        private void ApplyScale(float s)
        {
            transform.localScale = HorizontalUnfurlOnly
                ? new Vector3(s, Mathf.Lerp(0.94f, 1f, Mathf.Clamp01(s)), 1f)
                : new Vector3(s, s, 1f);
        }
    }

    /// <summary>
    /// Value-change feedback for HUD counters (gold bounce on bounty gain, life tremor on gate leak).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiStatFeedback : MonoBehaviour
    {
        private float _bounceAge = 10f;
        private float _shakeAge = 10f;
        private Vector2 _baseAnchoredPos;
        private bool _capturedBase;
        private RectTransform _rect;

        private void Awake()
        {
            _rect = transform as RectTransform;
        }

        public void TriggerGainBounce()
        {
            if (ExperienceSettings.ReducedMotion) return;
            _bounceAge = 0f;
        }

        public void TriggerLossShake()
        {
            if (ExperienceSettings.ReducedMotion) return;
            CaptureBaseIfNeeded();
            _shakeAge = 0f;
        }

        private void CaptureBaseIfNeeded()
        {
            if (!_capturedBase && _rect != null)
            {
                _baseAnchoredPos = _rect.anchoredPosition;
                _capturedBase = true;
            }
        }

        private void LateUpdate()
        {
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (_bounceAge < 0.24f)
            {
                _bounceAge += dt;
                if (_bounceAge >= 0.24f)
                {
                    transform.localScale = Vector3.one;
                }
                else
                {
                    var p = _bounceAge / 0.24f;
                    var s = 1f + 0.20f * Mathf.Sin(p * Mathf.PI) * (1f - p * 0.4f);
                    transform.localScale = new Vector3(s, s, 1f);
                }
            }

            if (_shakeAge < 0.30f && _rect != null)
            {
                CaptureBaseIfNeeded();
                _shakeAge += dt;
                if (_shakeAge >= 0.30f)
                {
                    _rect.anchoredPosition = _baseAnchoredPos;
                    transform.localScale = Vector3.one;
                }
                else
                {
                    var p = _shakeAge / 0.30f;
                    var damper = 1f - p;
                    var offsetX = Mathf.Sin(p * Mathf.PI * 7f) * 7.5f * damper;
                    _rect.anchoredPosition = _baseAnchoredPos + new Vector2(offsetX, 0f);
                    var s = 1f + 0.14f * damper;
                    transform.localScale = new Vector3(s, s, 1f);
                }
            }
        }
    }
}
