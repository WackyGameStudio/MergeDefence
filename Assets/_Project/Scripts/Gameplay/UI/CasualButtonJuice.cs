using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace MergeDefence.Gameplay.UI
{
    public sealed class CasualButtonJuice : MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerEnterHandler,
        IPointerExitHandler,
        IDragHandler
    {
        private const float LongPressDuration = 0.38f;
        private const float DragCancelThresholdSq = 28f * 28f;

        private Vector3 _baseScale = Vector3.one;
        private Vector3 _targetScale = Vector3.one;
        private bool _isHovered;
        private bool _isPressed;
        private float _pressElapsed;
        private Vector2 _pressStartPos;
        private bool _longPressTriggered;
        private bool _suppressNextClick;
        private Action<bool> _onHoverChanged;
        private Action _onLongPress;

        private bool _hasHoldRepeat;
        private float _holdDuration;
        private float _repeatInterval;
        private Func<bool> _canHold;
        private Func<bool> _onRepeatTick;
        private Action<float, bool> _onHoldProgress;
        private bool _holdActive;
        private bool _holdRepeating;
        private float _holdElapsed;
        private float _repeatTimer;

        public void Configure(Action<bool> onHoverChanged = null, Action onLongPress = null)
        {
            _onHoverChanged = onHoverChanged;
            _onLongPress = onLongPress;
            _baseScale = transform.localScale;
            _targetScale = _baseScale;
        }

        public void ConfigureHoldRepeat(
            float holdDuration,
            float repeatInterval,
            Func<bool> canHold,
            Func<bool> onRepeatTick,
            Action<float, bool> onHoldProgress)
        {
            _hasHoldRepeat = true;
            _holdDuration = Mathf.Max(0.1f, holdDuration);
            _repeatInterval = Mathf.Max(0.02f, repeatInterval);
            _canHold = canHold;
            _onRepeatTick = onRepeatTick;
            _onHoldProgress = onHoldProgress;
        }

        public void ResetHoldState()
        {
            bool wasActive = _holdActive || _holdRepeating || _holdElapsed > 0f;
            _holdActive = false;
            _holdRepeating = false;
            _holdElapsed = 0f;
            _repeatTimer = 0f;
            if (wasActive || _hasHoldRepeat)
            {
                _onHoldProgress?.Invoke(0f, false);
            }
        }

        public bool ConsumeSuppressedClick()
        {
            if (!_suppressNextClick) return false;
            _suppressNextClick = false;
            return true;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            _pressElapsed = 0f;
            _pressStartPos = eventData.position;
            _longPressTriggered = false;
            _suppressNextClick = false;
            if (_hasHoldRepeat && (_canHold == null || _canHold()))
            {
                _holdActive = true;
                _holdRepeating = false;
                _holdElapsed = 0f;
                _repeatTimer = 0f;
                _onHoldProgress?.Invoke(0f, false);
            }
            UpdateTargetScale();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isPressed && (eventData.position - _pressStartPos).sqrMagnitude > DragCancelThresholdSq)
            {
                _isPressed = false;
                _pressElapsed = 0f;
                ResetHoldState();
                UpdateTargetScale();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            _pressElapsed = 0f;
            ResetHoldState();
            UpdateTargetScale();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (IsTouchPointer(eventData)) return;
            _isHovered = true;
            UpdateTargetScale();
            _onHoverChanged?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
            _pressElapsed = 0f;
            ResetHoldState();
            UpdateTargetScale();
            if (!IsTouchPointer(eventData))
            {
                _onHoverChanged?.Invoke(false);
            }
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isPressed = false;
            _pressElapsed = 0f;
            _longPressTriggered = false;
            _suppressNextClick = false;
            ResetHoldState();
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            if (_isPressed && !_longPressTriggered && _onLongPress != null)
            {
                _pressElapsed += Time.unscaledDeltaTime;
                if (_pressElapsed >= LongPressDuration)
                {
                    _longPressTriggered = true;
                    _suppressNextClick = true;
                    transform.localScale = _baseScale * 1.06f;
                    _onLongPress.Invoke();
                }
            }

            if (_isPressed && _holdActive && _hasHoldRepeat)
            {
                if (_canHold != null && !_canHold())
                {
                    ResetHoldState();
                }
                else if (!_holdRepeating)
                {
                    _holdElapsed += Time.unscaledDeltaTime;
                    float progress = Mathf.Clamp01(_holdElapsed / _holdDuration);
                    _onHoldProgress?.Invoke(progress, false);
                    if (_holdElapsed >= _holdDuration)
                    {
                        _holdRepeating = true;
                        _suppressNextClick = true;
                        _repeatTimer = 0f;
                        _onHoldProgress?.Invoke(1f, true);
                        bool cont = _onRepeatTick != null && _onRepeatTick();
                        if (!cont)
                        {
                            ResetHoldState();
                        }
                    }
                }
                else
                {
                    _repeatTimer += Time.unscaledDeltaTime;
                    int safety = 0;
                    while (_repeatTimer >= _repeatInterval && safety < 4)
                    {
                        _repeatTimer -= _repeatInterval;
                        safety++;
                        bool cont = _onRepeatTick != null && _onRepeatTick();
                        if (!cont)
                        {
                            ResetHoldState();
                            break;
                        }
                    }
                }
            }

            if ((transform.localScale - _targetScale).sqrMagnitude > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Mathf.Clamp01(Time.unscaledDeltaTime * 18f));
            }
        }

        private static bool IsTouchPointer(PointerEventData eventData)
        {
            return eventData is ExtendedPointerEventData ext && ext.pointerType == UIPointerType.Touch;
        }

        private void UpdateTargetScale()
        {
            float factor = _isPressed ? 0.93f : (_isHovered ? 1.045f : 1f);
            _targetScale = _baseScale * factor;
        }
    }
}
