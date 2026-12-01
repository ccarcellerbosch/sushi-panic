using System;

namespace SushiPanic.Domain.Save
{
    /// <summary>A save that can't be loaded: from a newer build, damaged, or made for other rules.</summary>
    public sealed class SaveDataException : Exception
    {
        public SaveDataException(string message)
            : base(message)
        {
        }

        /// <summary>Throws when <paramref name="condition"/> is false, naming what is wrong with the save.</summary>
        public static void Require(bool condition, string problem)
        {
            if (!condition)
            {
                throw new SaveDataException(problem);
            }
        }
    }
}
