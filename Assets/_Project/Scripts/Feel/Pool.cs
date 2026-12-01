using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace SushiPanic.Feel
{
    /// <summary>
    /// Keeps released objects for reuse, so spawning during gameplay allocates nothing once the pool is warm.
    /// Prewarm it to the peak count at load time; if it runs dry it creates more, which allocates but never fails.
    /// </summary>
    public sealed class Pool<T> where T : class
    {
        private readonly Func<T> _create;
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;
        private readonly Stack<T> _inactive;

        private int _created;

        /// <param name="create">Makes a new object. Called by <see cref="Prewarm"/> and when the pool is empty.</param>
        /// <param name="onGet">Prepares an object as it leaves the pool, e.g. activates it. Optional.</param>
        /// <param name="onRelease">Puts an object to rest as it returns, e.g. deactivates it. Optional.</param>
        /// <param name="capacity">Expected peak count; sizes the internal stack so it never grows.</param>
        public Pool(Func<T> create, Action<T> onGet, Action<T> onRelease, int capacity)
        {
            _create = create ?? throw new ArgumentNullException(nameof(create));
            _onGet = onGet;
            _onRelease = onRelease;
            _inactive = new Stack<T>(Math.Max(0, capacity));
        }

        /// <summary>Creates objects until the pool holds at least <paramref name="count"/> in total.</summary>
        public void Prewarm(int count)
        {
            while (_created < count)
            {
                T item = CreateItem();
                _onRelease?.Invoke(item);
                _inactive.Push(item);
            }
        }

        public T Get()
        {
            T item = _inactive.Count > 0 ? _inactive.Pop() : CreateItem();
            _onGet?.Invoke(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            CheckNotReleasedTwice(item);
            _onRelease?.Invoke(item);
            _inactive.Push(item);
        }

        private T CreateItem()
        {
            T item = _create() ?? throw new InvalidOperationException("The pool's create function returned null.");
            _created++;
            return item;
        }

        // A double release would hand the same object to two owners later. The check is linear, so it only runs
        // where Unity assertions are on: the editor and development builds.
        [Conditional("UNITY_ASSERTIONS")]
        private void CheckNotReleasedTwice(T item)
        {
            if (_inactive.Contains(item))
            {
                throw new InvalidOperationException("This object is already back in the pool.");
            }
        }
    }
}
