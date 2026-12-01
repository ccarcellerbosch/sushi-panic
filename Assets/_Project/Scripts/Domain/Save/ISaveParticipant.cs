namespace SushiPanic.Domain.Save
{
    /// <summary>A service that keeps part of the game's state in a <see cref="SaveData"/>.</summary>
    public interface ISaveParticipant
    {
        void WriteTo(SaveData save);

        /// <summary>
        /// Replaces the service's state with the saved one. Throws <see cref="SaveDataException"/> when the save
        /// doesn't fit the rules, such as a board of another size or a level that doesn't exist.
        /// </summary>
        void ReadFrom(SaveData save);
    }
}
