namespace SushiPanic.Domain.Services
{
    /// <summary>
    /// How views reach a service: resolved from <see cref="ServiceLocator"/> the first time <see cref="Value"/> is read,
    /// then cached. Scenes and pools create views, so they can't take constructor arguments; resolving on first use
    /// means a view created at any moment finds its services, and caching means no lookup per frame.
    /// </summary>
    public sealed class LazyService<T> where T : class, IService
    {
        private T _value;

        public T Value => _value ??= ServiceLocator.GetService<T>();

        /// <summary>
        /// True once <see cref="Value"/> has been read. Teardown code checks it before unsubscribing, because by then
        /// the registry may already be empty.
        /// </summary>
        public bool IsResolved => _value != null;
    }
}
