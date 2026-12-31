using UnityEngine;

namespace SecondSky
{
    /// <summary>Gentle wind sway for foliage clusters and awnings.</summary>
    public sealed class Sway : MonoBehaviour
    {
        public float degrees = 3f;
        public float speed = 1.3f;
        private Quaternion _rest;
        private float _seed;

        private void Awake()
        {
            _rest = transform.localRotation;
            _seed = transform.position.x * 0.7f + transform.position.z * 1.3f;
        }

        private void Update()
        {
            float t = Time.time * speed + _seed;
            transform.localRotation = _rest * Quaternion.Euler(Mathf.Sin(t) * degrees, 0f, Mathf.Sin(t * 0.73f) * degrees * 0.6f);
        }
    }

    /// <summary>Low-frequency lantern flicker.</summary>
    public sealed class Flicker : MonoBehaviour
    {
        private Light _light;
        private float _base;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _base = _light.intensity;
            _seed = transform.position.x * 3.1f;
        }

        private void Update() =>
            _light.intensity = _base * (0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 2.2f, _seed));
    }

    /// <summary>Bobs and rolls a floating object such as the moored boat.</summary>
    public sealed class Bob : MonoBehaviour
    {
        public float height = 0.06f;
        public float roll = 2f;
        public float phase;
        private Vector3 _rest;
        private Quaternion _restRotation;

        private void Awake()
        {
            _rest = transform.localPosition;
            _restRotation = transform.localRotation;
        }

        private void Update()
        {
            float t = Time.time + phase;
            transform.localPosition = _rest + Vector3.up * Mathf.Sin(t * 1.1f) * height;
            // Pitch at a slower, offset rate so the hull rocks on two axes rather than swinging like a pendulum.
            transform.localRotation = _restRotation *
                Quaternion.Euler(Mathf.Sin(t * 0.53f + 0.7f) * roll * 0.45f, 0f, Mathf.Sin(t * 0.8f) * roll);
        }
    }

    /// <summary>Selects the scene's URP asset so each comparison scene renders with its own tier.</summary>
    public sealed class GraphicsTier : MonoBehaviour
    {
        public string tierName = "A";
        public UnityEngine.Rendering.RenderPipelineAsset pipeline;

        private void Awake()
        {
            if (pipeline != null) QualitySettings.renderPipeline = pipeline;
        }
    }
}
