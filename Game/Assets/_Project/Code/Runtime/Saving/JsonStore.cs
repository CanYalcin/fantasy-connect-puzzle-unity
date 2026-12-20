using System;
using UnityEngine;

namespace Game.Runtime.Saving
{
    /// <summary>Keeps one object in a local file.</summary>
    public abstract class JsonStore<T> where T : class
    {
        private readonly SaveFile m_File;

        protected JsonStore(string folder, string name) => m_File = new SaveFile(folder, name);

        /// <summary>The saved object, or a fresh one when there is none that can be used.</summary>
        public T Load()
        {
            string text = m_File.Load(json => Parse(json) != null);
            return text == null ? CreateFresh() : Parse(text);
        }

        public bool Save(T saved) => m_File.Save(JsonUtility.ToJson(saved));

        public void Delete() => m_File.Delete();

        protected abstract T CreateFresh();

        protected abstract bool IsUsable(T loaded);

        private T Parse(string json)
        {
            try
            {
                var loaded = JsonUtility.FromJson<T>(json);
                return loaded != null && IsUsable(loaded) ? loaded : null;
            }
            catch (ArgumentException)
            {
                return null; // not JSON
            }
        }
    }
}
