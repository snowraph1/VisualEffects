using System.Collections.Generic;
using UnityEngine;

namespace Snowraph.VisualEffects
{
    public partial class LightPoolSystem : MonoBehaviour, ILightPoolSystem
    {
        #region Private Fields

        [Tooltip("Camera the lights are kept near; falls back to Camera.main.")]
        [SerializeField] private Camera _viewer;
        [Min(1)]
        [SerializeField] private int _maxLights = 16;
        [Tooltip("Sources in the same cell share one light. Cells are this size near the viewer and double each time the distance passes 1, 3, 7... times Detail Distance.")]
        [Min(0.05f)]
        [SerializeField] private float _cellSize = 0.75f;
        [Min(0.5f)]
        [SerializeField] private float _detailDistance = 8f;
        [Tooltip("With more cells than lights, every cell grows by √2, up to this many times, so all sources still get some light.")]
        [Range(0, 12)]
        [SerializeField] private int _maxLevel = 8;
        [Tooltip("Cells shrink back a step only once the finer cells would use at most this share of the lights.")]
        [Range(0.1f, 1f)]
        [SerializeField] private float _relaxShare = 0.6f;
        [Tooltip("How fast a light that moves to a nearby cell glides there (1/s).")]
        [Min(0.1f)]
        [SerializeField] private float _followSharpness = 8f;
        [Min(0.02f)]
        [SerializeField] private float _refreshInterval = 0.15f;
        [Min(0f)]
        [SerializeField] private float _maxDistance = 30f;
        [Min(0.01f)]
        [SerializeField] private float _fadeTime = 0.35f;
        [Tooltip("A cell's light is the sum of its sources, capped at this many times its brightest one.")]
        [Min(1f)]
        [SerializeField] private float _clusterBoost = 2f;
        [SerializeField] private LightRenderMode _renderMode = LightRenderMode.Auto;
        [SerializeField] private LayerMask _cullingMask = ~0;

        private readonly List<ILightSource> _sources = new List<ILightSource>();
        private Slot[] _slots;
        private float _nextRefresh;

        private class Slot
        {
            public Light Light;
            public Vector3 Offset;
            public bool Assigned;
            public float Fade;
            public float Intensity;
            public readonly List<ILightSource> Members = new List<ILightSource>();
        }

        #endregion

        #region ILightPoolSystem Properties

        public int SourceCount
        {
            get { return _sources.Count; }
        }

        public int ActiveLights
        {
            get
            {
                int count = 0;
                for (int i = 0; _slots != null && i < _slots.Length; i++)
                {
                    if (_slots[i].Fade > 0f)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        #endregion

        #region MonoBehaviour Methods

        private void Update()
        {
            if (_slots == null)
            {
                return;
            }

            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + _refreshInterval;
                Refresh();
            }

            float step = Time.deltaTime / _fadeTime;
            for (int i = 0; i < _slots.Length; i++)
            {
                TickSlot(_slots[i], step);
            }
        }

        #endregion

        #region IGameSystem Methods

        public void Initialize()
        {
            _slots = new Slot[_maxLights];
            for (int i = 0; i < _maxLights; i++)
            {
                GameObject go = new GameObject("PooledLight" + i);
                go.transform.SetParent(transform, false);
                Light light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.shadows = LightShadows.None;
                light.renderMode = _renderMode;
                light.cullingMask = _cullingMask;
                light.intensity = 0f;
                light.enabled = false;
                _slots[i] = new Slot { Light = light };
            }
        }

        #endregion

        #region ILightPoolSystem Methods

        public void Register(ILightSource source)
        {
            if (source != null && !_sources.Contains(source))
            {
                _sources.Add(source);
            }
        }

        public void Unregister(ILightSource source)
        {
            if (!_sources.Remove(source) || _slots == null)
            {
                return;
            }

            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].Members.Remove(source);
            }
        }

        public void SetViewer(Camera viewer)
        {
            _viewer = viewer;
        }

        #endregion

        #region Private Methods

        private void TickSlot(Slot slot, float step)
        {
            if (slot.Members.Count == 0)
            {
                slot.Assigned = false;
            }

            slot.Fade = Mathf.MoveTowards(slot.Fade, slot.Assigned ? 1f : 0f, step);
            if (slot.Fade <= 0f)
            {
                if (slot.Light.enabled)
                {
                    slot.Light.enabled = false;
                }

                if (!slot.Assigned)
                {
                    slot.Members.Clear();
                }

                return;
            }

            if (slot.Members.Count > 0)
            {
                slot.Offset *= Mathf.Exp(-_followSharpness * Time.deltaTime);
                slot.Light.transform.position = Centroid(slot.Members) + slot.Offset;
            }

            slot.Light.intensity = slot.Intensity * slot.Fade;
            if (!slot.Light.enabled)
            {
                slot.Light.enabled = true;
            }
        }

        private static Vector3 Centroid(List<ILightSource> members)
        {
            Vector3 sum = Vector3.zero;
            float weight = 0f;
            for (int i = 0; i < members.Count; i++)
            {
                float intensity = Mathf.Max(members[i].LightIntensity, 0.0001f);
                sum += members[i].LightPosition * intensity;
                weight += intensity;
            }

            return sum / weight;
        }

        #endregion
    }
}
