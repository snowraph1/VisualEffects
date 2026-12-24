using Snowraph.GameSystem;
using UnityEngine;

namespace Snowraph.VisualEffects
{
    public interface ILightPoolSystem : IGameSystem
    {
        public int SourceCount { get; }
        public int ActiveLights { get; }

        // The most lights lit at once; 0 turns them all off.
        public int MaxLights { get; set; }

        public void Register(ILightSource source);
        public void Unregister(ILightSource source);
        public void SetViewer(Camera viewer);
    }
}
