using UnityEngine;

namespace MergeDefence.Gameplay
{
    public sealed class CameraShake2D : MonoBehaviour
    {
        private Vector3 _basePosition = new Vector3(0f, 0f, -10f);
        private float _intensity;
        private float _duration;
        private float _remaining;

        private void Awake()
        {
            _basePosition = transform.position;
        }

        public void Shake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f) return;
            if (intensity >= _intensity || _remaining <= 0f)
            {
                _intensity = intensity;
                _duration = duration;
                _remaining = duration;
            }
        }

        private void LateUpdate()
        {
            if (_remaining <= 0f)
            {
                if (transform.position != _basePosition)
                {
                    transform.position = _basePosition;
                }
                return;
            }

            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                transform.position = _basePosition;
                return;
            }

            float ratio = Mathf.Clamp01(_remaining / Mathf.Max(0.001f, _duration));
            float mag = _intensity * ratio;
            Vector2 offset = Random.insideUnitCircle * mag;
            transform.position = new Vector3(_basePosition.x + offset.x, _basePosition.y + offset.y, _basePosition.z);
        }
    }
}
