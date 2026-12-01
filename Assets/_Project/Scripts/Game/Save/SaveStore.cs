using System;
using System.IO;
using SushiPanic.Domain.Save;
using UnityEngine;

namespace SushiPanic.Game.Save
{
    /// <summary>
    /// Reads and writes the save file as JSON. Writes go to a temporary file first and then replace the save, so an
    /// app killed mid-write leaves the previous save intact rather than half a file.
    /// </summary>
    public sealed class SaveStore
    {
        private const string FileName = "save.json";
        private const string TemporarySuffix = ".tmp";
        private const string SetAsideSuffix = ".bad";

        private readonly string _path;
        private readonly string _temporaryPath;

        public SaveStore(string directory)
        {
            if (string.IsNullOrEmpty(directory))
            {
                throw new ArgumentException("The save needs a folder.", nameof(directory));
            }

            Directory.CreateDirectory(directory);
            _path = Path.Combine(directory, FileName);
            _temporaryPath = _path + TemporarySuffix;
        }

        /// <summary>
        /// False when there is no save yet. Throws <see cref="SaveDataException"/> when the file isn't a save: the
        /// caller sets it aside with <see cref="SetAside"/> and starts a new game.
        /// </summary>
        public bool TryLoad(out SaveData save)
        {
            save = null;

            // A kill between writing the new save and replacing the old one leaves only the temporary file.
            string path = File.Exists(_path) ? _path : File.Exists(_temporaryPath) ? _temporaryPath : null;
            if (path == null)
            {
                return false;
            }

            try
            {
                save = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (ArgumentException exception)
            {
                throw new SaveDataException($"The save file isn't valid JSON: {exception.Message}");
            }

            SaveDataException.Require(save != null, "The save file is empty.");
            return true;
        }

        public void Write(SaveData save)
        {
            File.WriteAllText(_temporaryPath, JsonUtility.ToJson(save));
            if (File.Exists(_path))
            {
                File.Replace(_temporaryPath, _path, destinationBackupFileName: null);
            }
            else
            {
                File.Move(_temporaryPath, _path);
            }
        }

        /// <summary>Moves an unreadable save out of the way, keeping it for a bug report instead of deleting it.</summary>
        public void SetAside()
        {
            string setAside = _path + SetAsideSuffix;
            if (File.Exists(setAside))
            {
                File.Delete(setAside);
            }

            if (File.Exists(_path))
            {
                File.Move(_path, setAside);
            }

            Delete(_temporaryPath);
        }

        public void Delete()
        {
            Delete(_path);
            Delete(_temporaryPath);
        }

        private static void Delete(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
