using System;
using System.Collections.Generic;
using System.Linq;

namespace SushiPanic.Domain.Services
{
    /// <summary>
    /// Registry of the game services and the only static entry point in runtime code.
    /// The bootstrap registers each service under its interface, then calls <see cref="InitializeAll"/>.
    /// </summary>
    /// <remarks>
    /// While a service initialises, it may only resolve the services it lists in <see cref="IService.Dependencies"/>.
    /// A forgotten entry therefore fails on the first run instead of becoming an ordering bug when the registration order changes.
    /// The registry is static, so the bootstrap clears it on load and on teardown; with domain reload off it would otherwise
    /// carry services from one play session into the next.
    /// </remarks>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, IService> Registered = new Dictionary<Type, IService>();
        private static readonly List<Type> RegistrationOrder = new List<Type>();
        private static readonly List<IService> InitializationOrder = new List<IService>();
        private static readonly HashSet<IService> Initialized = new HashSet<IService>();

        private static IService _initializing;

        /// <summary>Registers <paramref name="service"/> under the interface <typeparamref name="T"/>.</summary>
        public static void Register<T>(T service) where T : class, IService
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            Type key = typeof(T);
            if (!key.IsInterface)
            {
                throw new ArgumentException($"Register {service.GetType().Name} under its interface, not under {key.Name}.", nameof(service));
            }

            if (Registered.ContainsKey(key))
            {
                throw new InvalidOperationException($"{key.Name} is already registered.");
            }

            Registered.Add(key, service);
            RegistrationOrder.Add(key);
        }

        /// <summary>Returns the initialised service registered under <typeparamref name="T"/>.</summary>
        public static T GetService<T>() where T : class, IService
        {
            Type key = typeof(T);
            if (!Registered.TryGetValue(key, out IService service))
            {
                throw new InvalidOperationException($"{key.Name} is not registered. Register it in the bootstrap.");
            }

            if (_initializing != null && !_initializing.Dependencies.Contains(key))
            {
                throw new InvalidOperationException(
                    $"{_initializing.GetType().Name} resolved {key.Name} without listing it in its Dependencies.");
            }

            if (!Initialized.Contains(service))
            {
                throw new InvalidOperationException($"{key.Name} was requested before ServiceLocator.InitializeAll() ran.");
            }

            return (T)service;
        }

        /// <summary>
        /// Initialises every registered service that is not initialised yet, dependencies first.
        /// Throws if a dependency is not registered or if dependencies form a cycle.
        /// </summary>
        public static void InitializeAll()
        {
            var path = new List<Type>();
            foreach (Type key in RegistrationOrder)
            {
                InitializeWithDependencies(key, path);
            }
        }

        /// <summary>Disposes every initialised service, most recently initialised first, and empties the registry.</summary>
        public static void Clear()
        {
            List<Exception> failures = null;
            for (int i = InitializationOrder.Count - 1; i >= 0; i--)
            {
                try
                {
                    InitializationOrder[i].Dispose();
                }
                catch (Exception exception)
                {
                    (failures ??= new List<Exception>()).Add(exception);
                }
            }

            Registered.Clear();
            RegistrationOrder.Clear();
            InitializationOrder.Clear();
            Initialized.Clear();
            _initializing = null;

            if (failures != null)
            {
                throw new AggregateException("Some services failed to dispose.", failures);
            }
        }

        private static void InitializeWithDependencies(Type key, List<Type> path)
        {
            IService service = Registered[key];
            if (Initialized.Contains(service))
            {
                return;
            }

            if (path.Contains(key))
            {
                string cycle = string.Join(" -> ", path.Skip(path.IndexOf(key)).Append(key).Select(type => type.Name));
                throw new InvalidOperationException("Service dependencies form a cycle: " + cycle);
            }

            path.Add(key);
            foreach (Type dependency in service.Dependencies)
            {
                if (!Registered.ContainsKey(dependency))
                {
                    throw new InvalidOperationException(
                        $"{service.GetType().Name} depends on {dependency.Name}, which is not registered.");
                }

                InitializeWithDependencies(dependency, path);
            }

            path.RemoveAt(path.Count - 1);

            _initializing = service;
            try
            {
                service.Initialize();
            }
            finally
            {
                _initializing = null;
            }

            Initialized.Add(service);
            InitializationOrder.Add(service);
        }
    }
}
