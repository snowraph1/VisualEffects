using UnityEngine;

namespace Snowraph.VisualEffects
{
    public interface ILightSource
    {
        public Vector3 LightPosition { get; }
        public Color LightColor { get; }
        public float LightIntensity { get; }
        public float LightRange { get; }
    }
}
