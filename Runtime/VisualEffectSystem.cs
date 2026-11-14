using System;
using System.Collections.Generic;
using Snowraph.GameSystem;
using Snowraph.Utilities;
using UnityEngine;

namespace Snowraph.VisualEffects
{
    public class VisualEffectSystem : MonoBehaviour, IGameSystem, IVisualEffectSystem
    {
        #region Private Fields

        private Dictionary<VisualEffectData, Pool<IVisualEffect>> _visualEffectPools;
        private Dictionary<IVisualEffect, Pool<IVisualEffect>> _visualEffectHandles;

        #endregion

        #region IGameSystem Methods

        public void Initialize()
        {
            _visualEffectPools = new Dictionary<VisualEffectData, Pool<IVisualEffect>>();
            _visualEffectHandles = new Dictionary<IVisualEffect, Pool<IVisualEffect>>();
        }

        #endregion

        #region IVisualEffectSystem Methods

        public void PlayVisualEffect(Vector3 position, VisualEffectData visualEffectData, Action<IVisualEffect> played = null)
        {
            if (visualEffectData == null)
            {
                Debug.LogError("Cannot play a null visual effect.");
                return;
            }

            if (!_visualEffectPools.TryGetValue(visualEffectData, out Pool<IVisualEffect> visualEffectPool))
            {
                visualEffectPool = CreateVisualEffectPool(visualEffectData);
            }

            IVisualEffect visualEffect = StartVisualEffect(position, visualEffectPool);
            played?.Invoke(visualEffect);
        }

        #endregion

        #region Private Methods

        private IVisualEffect StartVisualEffect(Vector3 position, Pool<IVisualEffect> visualEffectPool)
        {
            IVisualEffect visualEffect = visualEffectPool.GetElement();
            visualEffect.RootTransform.position = position;
            visualEffect.RootTransform.gameObject.SetActive(true);

            _visualEffectHandles[visualEffect] = visualEffectPool;
            visualEffect.Stopped -= OnVisualEffectStopped;
            visualEffect.Stopped += OnVisualEffectStopped;

            visualEffect.Play();
            return visualEffect;
        }

        private void OnVisualEffectStopped(IVisualEffect visualEffect)
        {
            visualEffect.Stopped -= OnVisualEffectStopped;

            if (!_visualEffectHandles.TryGetValue(visualEffect, out Pool<IVisualEffect> visualEffectPool))
            {
                return;
            }

            _visualEffectHandles.Remove(visualEffect);
            visualEffect.RootTransform.gameObject.SetActive(false);
            visualEffectPool.ReturnElement(visualEffect);
        }

        private Pool<IVisualEffect> CreateVisualEffectPool(VisualEffectData visualEffectData)
        {
            Pool<IVisualEffect> pool = new Pool<IVisualEffect>(visualEffectData.BasePoolCount, () => CreatePooledVisualEffect(visualEffectData));
            _visualEffectPools.Add(visualEffectData, pool);
            return pool;
        }

        // Parented under the system so pooled effects live in the bootstrap scene and survive gameplay scene unloads.
        private IVisualEffect CreatePooledVisualEffect(VisualEffectData visualEffectData)
        {
            IVisualEffect visualEffect = visualEffectData.CreateVisualEffect(transform);
            if (visualEffect != null)
            {
                visualEffect.RootTransform.gameObject.SetActive(false);
            }

            return visualEffect;
        }

        #endregion
    }
}
