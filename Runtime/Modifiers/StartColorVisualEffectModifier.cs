using UnityEngine;

namespace Snowraph.VisualEffects
{
    public class StartColorVisualEffectModifier : MonoBehaviour, IVisualEffectModifier
    {
        #region Private Fields

        [SerializeField] private ParticleSystem _particleSystem;

        #endregion

        #region Properties

        private ParticleSystem Particles
        {
            get
            {
                if (_particleSystem == null)
                {
                    _particleSystem = GetComponent<ParticleSystem>();
                }

                return _particleSystem;
            }
        }

        #endregion

        #region Public Methods

        public void SetColor(Color color)
        {
            ParticleSystem.MainModule main = Particles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color);
        }

        public void SetRandomColors(Color[] colors)
        {
            Gradient gradient = new Gradient();
            gradient.mode = GradientMode.Fixed;

            GradientColorKey[] colorKeys = new GradientColorKey[colors.Length];
            float separator = 1f / colors.Length;

            for (int i = 0; i < colors.Length; i++)
            {
                colorKeys[i] = new GradientColorKey(colors[i], separator * i + separator);
            }

            GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
            alphaKeys[0] = new GradientAlphaKey(1.0f, 0.0f);
            alphaKeys[1] = new GradientAlphaKey(1.0f, 1.0f);

            gradient.SetKeys(colorKeys, alphaKeys);

            ParticleSystem.MinMaxGradient minMaxGradient = new ParticleSystem.MinMaxGradient(gradient);
            minMaxGradient.mode = ParticleSystemGradientMode.RandomColor;

            ParticleSystem.MainModule main = Particles.main;
            main.startColor = minMaxGradient;
        }

        public void ResetModifier()
        {
            ParticleSystem.MainModule main = Particles.main;
            main.startColor = Color.white;
        }

        #endregion
    }
}
