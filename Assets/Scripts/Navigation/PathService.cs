using System;
using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Navigation
{
    /// <summary>
    /// Spreads path searches over frames. Each unit has at most one waiting request; asking again only updates its target.
    /// Searches run per frame are capped both by count and by expanded cells, so a hundred units asking at once, or a few
    /// searches toward unreachable goals, never cause a spike. Queueing and lookups are O(1).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-250)]
    public sealed class PathService : MonoBehaviour
    {
        [Header("Source")]
        [Tooltip("Grid the searches run on.")]
        [SerializeField] private NavigationGrid _grid;

        [Header("Budget")]
        [Tooltip("Searches run per frame. The rest wait in line.")]
        [SerializeField, Min(1)] private int _pathsPerFrame = 6;

        [Tooltip("Cells one search may expand before it settles for the closest cell found.")]
        [SerializeField, Min(100)] private int _nodeBudget = 8000;

        [Tooltip("Cells all searches together may expand in one frame. The first search of a frame always runs, so long searches spread over frames instead of stacking up.")]
        [SerializeField, Min(100)] private int _nodesPerFrame = 12000;

        private readonly Queue<object> _order = new Queue<object>();
        private readonly Dictionary<object, PathRequest> _pending = new Dictionary<object, PathRequest>();
        private readonly Stack<PathRequest> _spareRequests = new Stack<PathRequest>();
        private GridPathfinder _pathfinder;

        public static PathService Active { get; private set; }

        public int PendingCount => _pending.Count;

        private void Awake() => Active = this;

        private void OnDestroy()
        {
            if (Active == this)
                Active = null;
        }

        private void Update()
        {
            if (_grid == null || !_grid.IsBaked)
                return;

            if (_pathfinder == null)
                _pathfinder = new GridPathfinder(_grid);

            int expandedThisFrame = 0;

            for (int processed = 0; processed < _pathsPerFrame && expandedThisFrame < _nodesPerFrame && _order.Count > 0;)
            {
                object owner = _order.Dequeue();

                if (!_pending.TryGetValue(owner, out PathRequest request))
                    continue;

                _pending.Remove(owner);
                PathStatus status = _pathfinder.FindPath(request.Start, request.Goal, request.Clearance, _nodeBudget, request.Output);
                expandedThisFrame += _pathfinder.LastExpandedCount;
                Action<PathStatus> callback = request.Callback;
                request.Reset();
                _spareRequests.Push(request);
                callback?.Invoke(status);
                processed++;
            }
        }

        /// <summary>
        /// Asks for a path. The waypoints are written into the given list right before the callback runs.
        /// </summary>
        public void Request(object owner, Vector2 start, Vector2 goal, int clearance, List<Vector2> output, Action<PathStatus> callback)
        {
            if (!_pending.TryGetValue(owner, out PathRequest request))
            {
                request = _spareRequests.Count > 0 ? _spareRequests.Pop() : new PathRequest();
                _pending.Add(owner, request);
                _order.Enqueue(owner);
            }

            request.Start = start;
            request.Goal = goal;
            request.Clearance = clearance;
            request.Output = output;
            request.Callback = callback;
        }

        public bool IsPending(object owner) => _pending.ContainsKey(owner);

        public void Cancel(object owner)
        {
            if (!_pending.TryGetValue(owner, out PathRequest request))
                return;

            _pending.Remove(owner);
            request.Reset();
            _spareRequests.Push(request);
        }

        private sealed class PathRequest
        {
            public Vector2 Start;
            public Vector2 Goal;
            public int Clearance;
            public List<Vector2> Output;
            public Action<PathStatus> Callback;

            public void Reset()
            {
                Output = null;
                Callback = null;
            }
        }
    }
}
