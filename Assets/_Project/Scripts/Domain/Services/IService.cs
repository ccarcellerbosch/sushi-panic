using System;
using System.Collections.Generic;

namespace SushiPanic.Domain.Services
{
    /// <summary>
    /// A system the whole game shares, registered once in <see cref="ServiceLocator"/> under its interface.
    /// Plain values (settings, clock, random) arrive through the constructor; other services are resolved in <see cref="Initialize"/>.
    /// </summary>
    public interface IService : IDisposable
    {
        /// <summary>
        /// Interfaces of every service resolved in <see cref="Initialize"/>, including ones only handed to a controller.
        /// The locator initialises them first and rejects any other lookup while this service initialises.
        /// </summary>
        IReadOnlyList<Type> Dependencies { get; }

        /// <summary>Called once, after every dependency has been initialised.</summary>
        void Initialize();
    }
}
