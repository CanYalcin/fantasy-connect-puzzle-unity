using UnityEngine;

namespace Game.Runtime.Audio
{
    public enum Sound
    {
        Turn,
        Locked,
        Win,
        Click
    }

    /// <summary>Plays the effects, fades between pieces of music and vibrates, as far as the settings allow it.</summary>
    public sealed class GameAudio : MonoBehaviour
    {
        private const int k_Voices = 6; // more than sound at the same time after very quick taps
        private const float k_MusicVolume = 0.4f;
        private const float k_FadeTime = 2;

        [SerializeField] private AudioClip[] m_Turns;

        [Tooltip("In the order of Sound; the turns have their own list.")]
        [SerializeField] private AudioClip[] m_Clips;

        private readonly int[] m_Counts = new int[System.Enum.GetValues(typeof(Sound)).Length];
        private AudioSource[] m_Voices;
        private AudioSource m_Music;
        private AudioSource m_OldMusic;
        private float m_OldStart;
        private float m_Loudness;
        private float m_Fade = 1;
        private int m_NextVoice;

        public bool HasSound { get; set; } = true;
        public bool HasMusic { get; set; } = true;
        public bool HasVibration { get; set; } = true;

        public AudioClip Music => m_Music == null ? null : m_Music.clip;

        /// <summary>How often a sound was asked for, heard or not.</summary>
        public int CountOf(Sound sound) => m_Counts[(int)sound];

        public void Play(Sound sound)
        {
            AudioClip clip = sound == Sound.Turn ? m_Turns[m_Counts[0] % m_Turns.Length] : m_Clips[(int)sound];
            m_Counts[(int)sound]++;
            if (!HasSound)
                return;
            Prepare();
            AudioSource voice = m_Voices[m_NextVoice++ % k_Voices];
            voice.clip = clip;
            voice.Play();
        }

        /// <summary>Only for the end of a level, so that it means something.</summary>
        public void Vibrate()
        {
            if (HasVibration)
                TouchFeedback.Play();
        }

        /// <summary>Fades over to this piece. The one that is playing already goes on.</summary>
        public void PlayMusic(AudioClip clip, float loudness)
        {
            Prepare();
            if (m_Music.clip == clip)
                return;
            (m_Music, m_OldMusic) = (m_OldMusic, m_Music);
            m_OldStart = m_OldMusic.volume;
            m_Loudness = loudness;
            m_Fade = 0;
            m_Music.clip = clip;
            m_Music.volume = 0;
            m_Music.Play();
        }

        private void Update() => Tick(Time.unscaledDeltaTime);

        public void Tick(float deltaTime)
        {
            if (m_Music == null)
                return;
            m_Fade = Mathf.Min(1, m_Fade + deltaTime / k_FadeTime);
            m_Music.volume = HasMusic ? k_MusicVolume * m_Loudness * m_Fade : 0;
            m_OldMusic.volume = HasMusic ? m_OldStart * (1 - m_Fade) : 0;
            if (m_Fade >= 1 && m_OldMusic.clip != null)
            {
                m_OldMusic.Stop();
                m_OldMusic.clip = null;
            }
        }

        private void Prepare()
        {
            if (m_Voices != null)
                return;
            m_Voices = new AudioSource[k_Voices];
            for (int i = 0; i < k_Voices; i++)
                m_Voices[i] = AddSource();
            m_Music = AddSource();
            m_OldMusic = AddSource();
            m_Music.loop = m_OldMusic.loop = true;
        }

        private AudioSource AddSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }
    }
}
