using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Game.Runtime.Saving
{
    /// <summary>
    /// One text file with a backup. A save is written to a temporary file first; then the old file becomes the
    /// backup and the new one takes its place. Whenever the game is killed, one whole file is left.
    /// </summary>
    internal sealed class SaveFile
    {
        private readonly string m_Main;
        private readonly string m_Backup;
        private readonly string m_Temporary;

        public SaveFile(string folder, string name)
        {
            m_Main = Path.Combine(folder, name);
            m_Backup = m_Main + ".bak";
            m_Temporary = m_Main + ".tmp";
        }

        /// <summary>The first usable text, newest first, or null.</summary>
        public string Load(Func<string, bool> isUsable)
        {
            FinishSave();
            string text = Read(m_Main);
            if (text != null && isUsable(text))
                return text;
            if (text != null)
                Delete(m_Main); // broken: the next save must not turn it into the backup
            text = Read(m_Backup);
            return text != null && isUsable(text) ? text : null;
        }

        /// <summary>False, with the old file still whole, when the text could not be written.</summary>
        public bool Save(string text)
        {
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                using (var stream = new FileStream(m_Temporary, FileMode.Create, FileAccess.Write))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true); // on the disk before it replaces anything
                }
                if (File.Exists(m_Main))
                {
                    File.Delete(m_Backup);
                    File.Move(m_Main, m_Backup);
                }
                File.Move(m_Temporary, m_Main);
                return true;
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                Debug.LogWarning($"{m_Main} could not be written: {exception.Message}");
                return false;
            }
        }

        public void Delete()
        {
            Delete(m_Temporary);
            Delete(m_Backup);
            Delete(m_Main);
        }

        /// <summary>After a kill between the two renames of a save, the temporary file is the newest whole one.</summary>
        private void FinishSave()
        {
            try
            {
                if (!File.Exists(m_Main) && File.Exists(m_Temporary))
                    File.Move(m_Temporary, m_Main);
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                Debug.LogWarning($"{m_Temporary} could not be moved: {exception.Message}");
            }
        }

        private static string Read(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                Debug.LogWarning($"{path} could not be read: {exception.Message}");
                return null;
            }
        }

        private static void Delete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                Debug.LogWarning($"{path} could not be deleted: {exception.Message}");
            }
        }

        private static bool IsFileError(Exception exception) => exception is IOException || exception is UnauthorizedAccessException;
    }
}
