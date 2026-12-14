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

        public void Configure(Action<bool> onHoverChanged = null, Action onLongPress = null)
        {
            _onHoverChanged = onHoverChanged;
            _onLongPress = onLongPress;
            _baseScale = transform.localScale;
            _targetScale = _baseScale;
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
            UpdateTargetScale();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isPressed && (eventData.position - _pressStartPos).sqrMagnitude > DragCancelThresholdSq)
            {
                _isPressed = false;
                _pressElapsed = 0f;
                UpdateTargetScale();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            _pressElapsed = 0f;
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
