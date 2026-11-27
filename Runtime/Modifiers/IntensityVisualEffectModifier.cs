using UnityEngine;

namespace Snowraph.VisualEffects
{
    public class IntensityVisualEffectModifier : MonoBehaviour, IVisualEffectModifier
    {
        #region Private Fields

        [Tooltip("Systems driven by the intensity. Empty = every ParticleSystem under this object.")]
        [SerializeField] private ParticleSystem[] _particleSystems;
        [Tooltip("Start size multiplier at zero intensity. Reaches 1 at full intensity.")]
        [Min(0f)]
        [SerializeField] private float _minSizeScale = 0.5f;
        [Tooltip("Start speed multiplier at zero intensity. Reaches 1 at full intensity.")]
        [Min(0f)]
        [SerializeField] private float _minSpeedScale = 0.5f;
        [Tooltip("Start colour alpha multiplier at zero intensity. Reaches 1 at full intensity.")]
        [Range(0f, 1f)]
        [SerializeField] private float _minAlphaScale = 0.3f;

        private float[] _baseRateOverTime;
        private float[] _baseRateOverDistance;
        private float[] _baseSize;
        private float[] _baseSpeed;
        private Color[] _baseColor;
        private float _intensity = 1f;

        #endregion

        #region Properties

        public float Intensity
        {
            get { return _intensity; }
        }

        #endregion

        #region Public Methods

        public void SetIntensity(float intensity)
        {
            CacheBaseValues();
            _intensity = Mathf.Clamp01(intensity);

            float sizeScale = Mathf.Lerp(_minSizeScale, 1f, _intensity);
            float speedScale = Mathf.Lerp(_minSpeedScale, 1f, _intensity);
            float alphaScale = Mathf.Lerp(_minAlphaScale, 1f, _intensity);

            for (int i = 0; i < _particleSystems.Length; i++)
            {
                ParticleSystem.EmissionModule emission = _particleSystems[i].emission;
                emission.rateOverTimeMultiplier = _baseRateOverTime[i] * _intensity;
                emission.rateOverDistanceMultiplier = _baseRateOverDistance[i] * _intensity;

                ParticleSystem.MainModule main = _particleSystems[i].main;
                main.startSizeMultiplier = _baseSize[i] * sizeScale;
                main.startSpeedMultiplier = _baseSpeed[i] * speedScale;

                Color color = _baseColor[i];
                color.a *= alphaScale;
                main.startColor = new ParticleSystem.MinMaxGradient(color);
            }
        }

        public void ResetModifier()
        {
            SetIntensity(1f);
        }

        #endregion

        #region Private Methods

        private void CacheBaseValues()
        {
            if (_baseRateOverTime != null)
            {
                return;
            }

            if (_particleSystems == null || _particleSystems.Length == 0)
            {
                _particleSystems = GetComponentsInChildren<ParticleSystem>(true);
            }

            int count = _particleSystems.Length;
            _baseRateOverTime = new float[count];
            _baseRateOverDistance = new float[count];
            _baseSize = new float[count];
            _baseSpeed = new float[count];
            _baseColor = new Color[count];

            for (int i = 0; i < count; i++)
            {
                ParticleSystem.EmissionModule emission = _particleSystems[i].emission;
                ParticleSystem.MainModule main = _particleSystems[i].main;
                _baseRateOverTime[i] = emission.rateOverTimeMultiplier;
                _baseRateOverDistance[i] = emission.rateOverDistanceMultiplier;
                _baseSize[i] = main.startSizeMultiplier;
                _baseSpeed[i] = main.startSpeedMultiplier;
                _baseColor[i] = main.startColor.color;
            }
        }

        #endregion
    }
}
