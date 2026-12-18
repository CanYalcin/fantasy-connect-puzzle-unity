using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime.Saving
{
    /// <summary>Keeps the <see cref="Progress"/> in a local file.</summary>
    public sealed class ProgressStore
    {
        private readonly SaveFile m_File;

        public ProgressStore(string folder) => m_File = new SaveFile(folder, "progress.json");

        /// <summary>The saved progress, or a fresh one when there is none that can be used.</summary>
        public Progress Load()
        {
            string text = m_File.Load(json => Parse(json) != null);
            return text == null ? new Progress() : Parse(text);
        }

        public bool Save(Progress progress) => m_File.Save(JsonUtility.ToJson(progress));

        public void Delete() => m_File.Delete();

        private static Progress Parse(string json)
        {
            try
            {
                var progress = JsonUtility.FromJson<Progress>(json);
                bool isUsable = progress != null && progress.Version == Progress.CurrentVersion && progress.NextLevel >= 0 && progress.Results != null;
                return isUsable ? progress : null;
            }
            catch (ArgumentException)
            {
                return null; // not JSON
            }
        }
    }
}
