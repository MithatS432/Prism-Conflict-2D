using System;

namespace PrismConflict.Navigation
{
    /// <summary>
    /// Min priority queue of cell indices for A*. Duplicates are allowed; the pathfinder skips closed cells when it pops them.
    /// </summary>
    public sealed class BinaryHeap
    {
        private int[] _items;
        private float[] _priorities;

        public BinaryHeap(int capacity)
        {
            _items = new int[Math.Max(4, capacity)];
            _priorities = new float[_items.Length];
        }

        public int Count { get; private set; }

        public void Clear() => Count = 0;

        public void Push(int item, float priority)
        {
            if (Count == _items.Length)
            {
                Array.Resize(ref _items, Count * 2);
                Array.Resize(ref _priorities, Count * 2);
            }

            int index = Count++;

            while (index > 0)
            {
                int parent = (index - 1) >> 1;

                if (_priorities[parent] <= priority)
                    break;

                _items[index] = _items[parent];
                _priorities[index] = _priorities[parent];
                index = parent;
            }

            _items[index] = item;
            _priorities[index] = priority;
        }

        public int Pop()
        {
            int top = _items[0];
            int lastItem = _items[--Count];
            float lastPriority = _priorities[Count];
            int index = 0;

            while (true)
            {
                int child = index * 2 + 1;

                if (child >= Count)
                    break;

                if (child + 1 < Count && _priorities[child + 1] < _priorities[child])
                    child++;

                if (_priorities[child] >= lastPriority)
                    break;

                _items[index] = _items[child];
                _priorities[index] = _priorities[child];
                index = child;
            }

            if (Count > 0)
            {
                _items[index] = lastItem;
                _priorities[index] = lastPriority;
            }

            return top;
        }
    }
}
