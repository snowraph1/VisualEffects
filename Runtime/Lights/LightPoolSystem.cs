using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snowraph.VisualEffects
{
    public partial class LightPoolSystem : MonoBehaviour, ILightPoolSystem
    {
        #region Private Fields

        [Tooltip("Camera the lights are kept near; falls back to Camera.main.")]
        [SerializeField] private Camera _viewer;
        [Min(0)]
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

        private const int NoSlot = -1;
        private const int NewSource = -2;

        private readonly List<ILightSource> _sources = new List<ILightSource>();
        private readonly List<int> _sourceSlots = new List<int>();
        private Slot[] _slots = Array.Empty<Slot>();
        private bool _initialized;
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
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i].Fade > 0f)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int MaxLights
        {
            get { return _maxLights; }
            set
            {
                _maxLights = Mathf.Max(0, value);
                if (_initialized)
                {
                    ResizeSlots();
                }
            }
        }

        #endregion

        #region MonoBehaviour Methods

        // After Update, so a source spawned this frame is lit in the frame it first shows.
        private void LateUpdate()
        {
            if (_slots.Length == 0)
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
            _initialized = true;
            ResizeSlots();
        }

        #endregion

        #region ILightPoolSystem Methods

        public void Register(ILightSource source)
        {
            if (source != null && !_sources.Contains(source))
            {
                _sources.Add(source);
                _sourceSlots.Add(NewSource);
                _nextRefresh = 0f;
            }
        }

        public void Unregister(ILightSource source)
        {
            int index = _sources.IndexOf(source);
            if (index < 0)
            {
                return;
            }

            _sources.RemoveAt(index);
            _sourceSlots.RemoveAt(index);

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

        private void ResizeSlots()
        {
            int before = _slots.Length;
            for (int i = _maxLights; i < before; i++)
            {
                Destroy(_slots[i].Light.gameObject);
            }

            Array.Resize(ref _slots, _maxLights);
            for (int i = before; i < _maxLights; i++)
            {
                _slots[i] = CreateSlot(i);
            }

            // Group afresh: with more lights, the coarse cells kept for a few would relax too cautiously to use them.
            _level = 0;
            _nextRefresh = 0f;
        }

        private Slot CreateSlot(int index)
        {
            GameObject go = new GameObject("PooledLight" + index);
            go.transform.SetParent(transform, false);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.renderMode = _renderMode;
            light.cullingMask = _cullingMask;
            light.intensity = 0f;
            light.enabled = false;
            return new Slot { Light = light };
        }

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
