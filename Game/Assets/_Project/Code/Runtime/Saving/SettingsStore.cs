using System;
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime.Saving
{
    [Serializable]
    public sealed class Settings
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public bool HasSound = true;
        public bool HasMusic = true;
        public bool HasVibration = true;
        public Language Language;
    }

    /// <summary>Keeps the <see cref="Settings"/> in a local file. The first language is the one of the device.</summary>
    public sealed class SettingsStore : JsonStore<Settings>
    {
        private readonly SystemLanguage m_Device;

        public SettingsStore(string folder, SystemLanguage device) : base(folder, "settings.json") => m_Device = device;

        protected override Settings CreateFresh() =>
            new Settings { Language = m_Device == SystemLanguage.Turkish ? Language.Turkish : Language.English };

        protected override bool IsUsable(Settings loaded) =>
            loaded.Version == Settings.CurrentVersion && Enum.IsDefined(typeof(Language), loaded.Language);
    }
}
