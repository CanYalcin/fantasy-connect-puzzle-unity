namespace Game.Runtime.UI
{
    public enum Language
    {
        English,
        Turkish
    }

    // Append only: the scene stores the numbers.
    public enum TextId
    {
        TapToStart,
        LevelNumber,
        TapToContinue,
        Settings,
        AllSolved,
        PlayAgain,
        Level,
        Time,
        Taps
    }

    /// <summary>Everything the game says, in both languages.</summary>
    public static class Texts
    {
        // In the order of TextId: English, Turkish
        private static readonly string[,] s_Texts =
        {
            { "TAP TO START", "BAŞLAMAK İÇİN DOKUN" },
            { "LEVEL {0}", "BÖLÜM {0}" },
            { "TAP TO CONTINUE", "DEVAM ETMEK İÇİN DOKUN" },
            { "SETTINGS", "AYARLAR" },
            { "ALL LEVELS SOLVED", "BÜTÜN BÖLÜMLER BİTTİ" },
            { "PLAY AGAIN", "YENİDEN OYNA" },
            { "Level", "Bölüm" },
            { "Time", "Süre" },
            { "Taps", "Hamle" }
        };

        public static Language Language { get; set; }

        public static string Get(TextId id) => s_Texts[(int)id, (int)Language];
    }
}
