using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snowraph.VisualEffects
{
    public class ParticleVisualEffect : MonoBehaviour, IVisualEffect
    {
        #region Private Fields

        [SerializeField] private ParticleSystem _particleSystem;

        private List<IVisualEffectModifier> _visualEffectModifiers;
        private bool _playing;

        #endregion

        #region IVisualEffect Properties

        public event Action<IVisualEffect> Stopped;

        public Transform RootTransform
        {
            get { return transform; }
        }

        #endregion

        #region IVisualEffect Methods

        public void Play()
        {
            if (_particleSystem == null)
            {
                _particleSystem = GetComponentInChildren<ParticleSystem>(true);
            }

            // OnParticleSystemStopped only fires on the root system when its stop action is Callback.
            ParticleSystem.MainModule main = _particleSystem.main;
            main.stopAction = ParticleSystemStopAction.Callback;

            _playing = true;
            _particleSystem.Play(true);
        }

        public void Stop()
        {
            if (!_playing)
            {
                return;
            }

            _playing = false;
            _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Stopped?.Invoke(this);
        }

        public T GetModifiers<T>() where T : Component
        {
            if (_visualEffectModifiers == null)
            {
                _visualEffectModifiers = new List<IVisualEffectModifier>();
                GetComponentsInChildren(true, _visualEffectModifiers);
            }

            for (int i = 0; i < _visualEffectModifiers.Count; i++)
            {
                if (_visualEffectModifiers[i] is T modifier)
                {
                    return modifier;
                }
            }

            return null;
        }

        #endregion

        #region Particle Methods

        private void OnParticleSystemStopped()
        {
            Stop();
        }

        #endregion
    }
}
