using UnityEngine;

namespace PixelAdventure2D.Core
{
    /// <summary>
    /// Bộ tổng hợp âm thanh 8-Bit tự sinh bằng sóng âm Toán học (Procedural Retro Synthesizer).
    /// Giúp game có đầy đủ tiếng Nhảy, Ăn trái cây, Đập vỡ thùng, Trúng bẫy, Boss đập đất và Chiến thắng
    /// mà không cần phụ thuộc vào file âm thanh .wav bên ngoài.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class RetroAudioManager : MonoBehaviour
    {
        public static RetroAudioManager Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioClip jumpClip;
        private AudioClip doubleJumpClip;
        private AudioClip dashClip;
        private AudioClip fruitClip;
        private AudioClip boxBreakClip;
        private AudioClip hitClip;
        private AudioClip checkpointClip;
        private AudioClip bossSlamClip;
        private AudioClip victoryClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            sfxSource = GetComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.volume = 0.45f;

            GenerateAllClips();
        }

        private void GenerateAllClips()
        {
            jumpClip = LoadOrSynthSweep("Jump", 280f, 580f, 0.13f, false);
            doubleJumpClip = LoadOrSynthSweep("DoubleJump", 420f, 860f, 0.14f, false);
            dashClip = LoadOrSynthSweep("Dash", 640f, 220f, 0.12f, true);
            fruitClip = LoadOrSynthArpeggio("Fruit", new float[] { 587f, 880f }, 0.12f);
            boxBreakClip = LoadOrSynthSweep("BoxBreak", 210f, 80f, 0.16f, true);
            hitClip = LoadOrSynthSweep("Hit", 240f, 70f, 0.25f, true);
            checkpointClip = LoadOrSynthArpeggio("Checkpoint", new float[] { 440f, 554f, 659f }, 0.24f);
            bossSlamClip = LoadOrSynthSweep("BossSlam", 140f, 45f, 0.32f, true);
            victoryClip = LoadOrSynthArpeggio("Victory", new float[] { 523f, 659f, 784f, 1046f }, 0.48f);
        }

        private static AudioClip LoadOrSynthSweep(string clipName, float startFreq, float endFreq, float duration, bool addNoise)
        {
            AudioClip loaded = Resources.Load<AudioClip>("PixelAdventure/Audio/" + clipName);
            return loaded != null ? loaded : CreateSweepClip(clipName, startFreq, endFreq, duration, addNoise);
        }

        private static AudioClip LoadOrSynthArpeggio(string clipName, float[] notes, float duration)
        {
            AudioClip loaded = Resources.Load<AudioClip>("PixelAdventure/Audio/" + clipName);
            return loaded != null ? loaded : CreateArpeggioClip(clipName, notes, duration);
        }

        public void PlayJump() => Play(jumpClip, 0.45f);
        public void PlayDoubleJump() => Play(doubleJumpClip, 0.5f);
        public void PlayDash() => Play(dashClip, 0.45f);
        public void PlayFruit() => Play(fruitClip, 0.5f);
        public void PlayBoxBreak() => Play(boxBreakClip, 0.55f);
        public void PlayHit() => Play(hitClip, 0.65f);
        public void PlayCheckpoint() => Play(checkpointClip, 0.55f);
        public void PlayBossSlam() => Play(bossSlamClip, 0.75f);
        public void PlayVictory() => Play(victoryClip, 0.65f);

        private void Play(AudioClip clip, float volumeScale)
        {
            if (sfxSource != null && clip != null)
                sfxSource.PlayOneShot(clip, volumeScale);
        }

        private static AudioClip CreateSweepClip(string name, float startFreq, float endFreq, float duration, bool addNoise)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;
            System.Random rng = new System.Random(1337);

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += freq / sampleRate;
                float square = Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 0.6f : -0.6f;
                if (addNoise)
                {
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.4f;
                    square = Mathf.Lerp(square, noise, 0.45f);
                }
                float env = 1f - t;
                data[i] = square * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string name, float[] notes, float duration)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                int noteIdx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t * notes.Length));
                float freq = notes[noteIdx];
                phase += freq / sampleRate;
                float wave = Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 0.5f : -0.5f;
                float env = 1f - (t * 0.5f);
                data[i] = wave * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
