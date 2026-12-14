using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MergeDefence.Gameplay.UI
{
    public sealed class CasualButtonJuice : MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _targetScale = Vector3.one;
        private bool _isHovered;
        private bool _isPressed;
        private Action<bool> _onHoverChanged;

        public void Configure(Action<bool> onHoverChanged = null)
        {
            _onHoverChanged = onHoverChanged;
            _baseScale = transform.localScale;
            _targetScale = _baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            UpdateTargetScale();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            UpdateTargetScale();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            UpdateTargetScale();
            _onHoverChanged?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
            UpdateTargetScale();
            _onHoverChanged?.Invoke(false);
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isPressed = false;
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            if ((transform.localScale - _targetScale).sqrMagnitude > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Mathf.Clamp01(Time.unscaledDeltaTime * 18f));
            }
        }

        private void UpdateTargetScale()
        {
            float factor = _isPressed ? 0.93f : (_isHovered ? 1.045f : 1f);
            _targetScale = _baseScale * factor;
        }
    }
}
