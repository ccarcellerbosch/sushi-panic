using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Save
{
    /// <summary>Gathers the state of every service into one <see cref="SaveData"/>, and puts it back.</summary>
    public interface ISaveService : IService
    {
        SaveData Capture();

        /// <summary>
        /// Loads a save into freshly initialised services. Throws <see cref="SaveDataException"/> when the save can't
        /// be read; the services may then be half loaded, so the caller starts over with new ones.
        /// </summary>
        void Restore(SaveData save);
    }
}
