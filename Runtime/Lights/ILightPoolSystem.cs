using Snowraph.GameSystem;
using UnityEngine;

namespace Snowraph.VisualEffects
{
    public interface ILightPoolSystem : IGameSystem
    {
        public int SourceCount { get; }
        public int ActiveLights { get; }

        public void Register(ILightSource source);
        public void Unregister(ILightSource source);
        public void SetViewer(Camera viewer);
    }
}
