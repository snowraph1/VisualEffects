using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snowraph.VisualEffects
{
    public partial class LightPoolSystem
    {
        #region Private Fields

        private const float Sqrt2 = 1.41421356f;

        private readonly Dictionary<(Vector3Int, int), int> _cells = new Dictionary<(Vector3Int, int), int>();
        private readonly List<int> _sourceCluster = new List<int>();
        private readonly List<int> _order = new List<int>();
        private readonly Plane[] _planes = new Plane[6];
        private Cluster[] _clusters = new Cluster[64];
        private int _clusterCount;
        private int _level;
        private Comparison<int> _byScore;

        private struct Cluster
        {
            public Vector3 Weighted;
            public Color Color;
            public float Sum;
            public float Peak;
            public float Range;
            public float Cell;
            public float Score;
            public bool Chosen;
            public int Slot;
            public float StartFade;
        }

        #endregion

        #region Private Methods

        private void Refresh()
        {
            Camera viewer = _viewer != null ? _viewer : Camera.main;
            if (viewer == null)
            {
                for (int i = 0; i < _slots.Length; i++)
                {
                    _slots[i].Assigned = false;
                }

                return;
            }

            Vector3 eye = viewer.transform.position;
            GeometryUtility.CalculateFrustumPlanes(viewer, _planes);
            FitLevel(eye);
            ChooseClusters();
            CarryFades();
            KeepSlots();
            FillSlots();
            GatherMembers();
        }

        private void FitLevel(Vector3 eye)
        {
            BuildClusters(eye, _level);
            bool grew = false;
            while (_clusterCount > _slots.Length && _level < _maxLevel)
            {
                _level++;
                grew = true;
                BuildClusters(eye, _level);
            }

            if (grew || _level == 0)
            {
                return;
            }

            BuildClusters(eye, _level - 1);
            if (_clusterCount <= _slots.Length * _relaxShare)
            {
                _level--;
                return;
            }

            BuildClusters(eye, _level);
        }

        private void BuildClusters(Vector3 eye, int level)
        {
            _cells.Clear();
            _sourceCluster.Clear();
            _clusterCount = 0;
            float maxDistanceSqr = _maxDistance * _maxDistance;

            for (int i = 0; i < _sources.Count; i++)
            {
                _sourceCluster.Add(-1);
                ILightSource source = _sources[i];
                float intensity = source.LightIntensity;
                if (intensity <= 0f)
                {
                    continue;
                }

                Vector3 position = source.LightPosition;
                float range = source.LightRange;
                float distanceSqr = (position - eye).sqrMagnitude;
                if (distanceSqr > maxDistanceSqr || !Visible(position, range))
                {
                    continue;
                }

                int band = level + 2 * Mathf.FloorToInt(Mathf.Log(1f + Mathf.Sqrt(distanceSqr) / _detailDistance, 2f));
                float cell = _cellSize * Mathf.Pow(Sqrt2, band);
                Vector3Int coords = new Vector3Int(Mathf.FloorToInt(position.x / cell), Mathf.FloorToInt(position.y / cell), Mathf.FloorToInt(position.z / cell));
                if (!_cells.TryGetValue((coords, band), out int index))
                {
                    index = AddCluster(coords, band, cell);
                }

                _sourceCluster[i] = index;
                ref Cluster cluster = ref _clusters[index];
                cluster.Weighted += position * intensity;
                cluster.Color += source.LightColor * intensity;
                cluster.Sum += intensity;
                cluster.Peak = Mathf.Max(cluster.Peak, intensity);
                cluster.Range = Mathf.Max(cluster.Range, range);
            }

            for (int i = 0; i < _clusterCount; i++)
            {
                ref Cluster cluster = ref _clusters[i];
                cluster.Score = ClusterIntensity(cluster) / (1f + (Center(cluster) - eye).sqrMagnitude);
            }
        }

        private int AddCluster(Vector3Int coords, int band, float cell)
        {
            if (_clusterCount == _clusters.Length)
            {
                Array.Resize(ref _clusters, _clusters.Length * 2);
            }

            int index = _clusterCount++;
            _clusters[index] = new Cluster { Cell = cell, Slot = NoSlot };
            _cells[(coords, band)] = index;
            return index;
        }

        private bool Visible(Vector3 position, float range)
        {
            for (int i = 0; i < _planes.Length; i++)
            {
                if (_planes[i].GetDistanceToPoint(position) < -range)
                {
                    return false;
                }
            }

            return true;
        }

        private void ChooseClusters()
        {
            if (_byScore == null)
            {
                _byScore = CompareScores;
            }

            _order.Clear();
            for (int i = 0; i < _clusterCount; i++)
            {
                _order.Add(i);
            }

            _order.Sort(_byScore);
            int chosen = Mathf.Min(_slots.Length, _order.Count);
            for (int i = 0; i < chosen; i++)
            {
                _clusters[_order[i]].Chosen = true;
            }
        }

        private int CompareScores(int a, int b)
        {
            return _clusters[b].Score.CompareTo(_clusters[a].Score);
        }

        // New sources start lit, and one that had a light keeps its brightness when its cell splits.
        private void CarryFades()
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                int index = _sourceCluster[i];
                int slot = _sourceSlots[i];
                if (index < 0 || slot == NoSlot || slot >= _slots.Length)
                {
                    continue;
                }

                float fade = slot == NewSource ? 1f : _slots[slot].Fade;
                _clusters[index].StartFade = Mathf.Max(_clusters[index].StartFade, fade);
            }
        }

        private void KeepSlots()
        {
            int chosen = Mathf.Min(_slots.Length, _order.Count);
            for (int i = 0; i < _slots.Length; i++)
            {
                Slot slot = _slots[i];
                slot.Assigned = false;
                if (slot.Fade <= 0f)
                {
                    continue;
                }

                Vector3 position = slot.Light.transform.position;
                int best = -1;
                float bestDistance = float.MaxValue;
                for (int j = 0; j < chosen; j++)
                {
                    int index = _order[j];
                    if (_clusters[index].Slot >= 0)
                    {
                        continue;
                    }

                    float distance = (Center(_clusters[index]) - position).sqrMagnitude;
                    float reach = _clusters[index].Cell * _clusters[index].Cell;
                    if (distance <= reach && distance < bestDistance)
                    {
                        best = index;
                        bestDistance = distance;
                    }
                }

                if (best >= 0)
                {
                    _clusters[best].Slot = i;
                    slot.Assigned = true;
                }
            }
        }

        private void FillSlots()
        {
            for (int i = 0; i < _order.Count; i++)
            {
                ref Cluster cluster = ref _clusters[_order[i]];
                if (!cluster.Chosen)
                {
                    break;
                }

                Slot target;
                if (cluster.Slot < 0)
                {
                    int free = FindFreeSlot(cluster.StartFade > 0f);
                    if (free == NoSlot)
                    {
                        continue;
                    }

                    target = _slots[free];
                    target.Assigned = true;
                    target.Fade = 0f;
                    target.Offset = Vector3.zero;
                    target.Light.transform.position = Center(cluster);
                    cluster.Slot = free;
                }
                else
                {
                    target = _slots[cluster.Slot];
                    target.Offset = target.Light.transform.position - Center(cluster);
                }

                target.Members.Clear();
                target.Fade = Mathf.Max(target.Fade, cluster.StartFade);
                target.Intensity = ClusterIntensity(cluster);
                target.Light.color = cluster.Color / cluster.Sum;
                target.Light.range = cluster.Range + (cluster.Sum > cluster.Peak ? cluster.Cell * 0.5f : 0f);
            }
        }

        private int FindFreeSlot(bool takeFading)
        {
            int best = NoSlot;
            for (int i = 0; i < _slots.Length; i++)
            {
                Slot slot = _slots[i];
                if (slot.Assigned || (!takeFading && slot.Fade > 0f))
                {
                    continue;
                }

                if (best == NoSlot || slot.Fade < _slots[best].Fade)
                {
                    best = i;
                }
            }

            return best;
        }

        private void GatherMembers()
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                int index = _sourceCluster[i];
                int slot = index < 0 ? NoSlot : _clusters[index].Slot;
                _sourceSlots[i] = slot;
                if (slot != NoSlot)
                {
                    _slots[slot].Members.Add(_sources[i]);
                }
            }
        }

        private float ClusterIntensity(Cluster cluster)
        {
            return Mathf.Min(cluster.Sum, cluster.Peak * _clusterBoost);
        }

        private static Vector3 Center(Cluster cluster)
        {
            return cluster.Weighted / cluster.Sum;
        }

        #endregion
    }
}
