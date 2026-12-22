using UnityEngine;

namespace Prototype3D
{
    /// <summary>
    /// 外部音声ファイルなしで動作する、トイ風シンセ効果音（SE）ジェネレーター＆プレイヤー。
    /// ブロック操作・ロボット移動・ギミック発動・クリアファンファーレをすべて軽量に再生する。
    /// </summary>
    public class PrototypeSoundFX : MonoBehaviour
    {
        public static PrototypeSoundFX Instance { get; private set; }

        [SerializeField] private float masterVolume = 0.45f;
        [SerializeField] private bool isMuted = false;

        private AudioSource audioSource;

        private AudioClip clipGrab;
        private AudioClip clipSnap;
        private AudioClip clipDelete;
        private AudioClip clipTick;
        private AudioClip clipStep;
        private AudioClip clipTurn;
        private AudioClip clipJump;
        private AudioClip clipBump;
        private AudioClip clipSwitch;
        private AudioClip clipPickup;
        private AudioClip clipWarp;
        private AudioClip clipClear;

        public bool IsMuted => isMuted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            GenerateAllClips();
        }

        public void ToggleMute()
        {
            isMuted = !isMuted;
        }

        public void PlayGrab() => Play(clipGrab, 0.7f);
        public void PlaySnap() => Play(clipSnap, 0.9f);
        public void PlayDelete() => Play(clipDelete, 0.75f);
        public void PlayCountTick() => Play(clipTick, 0.7f);
        public void PlayStep() => Play(clipStep, 0.55f);
        public void PlayTurn() => Play(clipTurn, 0.5f);
        public void PlayJump() => Play(clipJump, 0.85f);
        public void PlayBump() => Play(clipBump, 0.85f);
        public void PlaySwitch() => Play(clipSwitch, 0.85f);
        public void PlayPickup() => Play(clipPickup, 0.85f);
        public void PlayWarp() => Play(clipWarp, 0.85f);
        public void PlayClearFanfare() => Play(clipClear, 1.0f);

        private void Play(AudioClip clip, float scale)
        {
            if (isMuted || clip == null || audioSource == null) return;
            audioSource.PlayOneShot(clip, masterVolume * scale);
        }

        private void GenerateAllClips()
        {
            clipGrab = CreateSweep("SE_Grab", 0.08f, 380f, 640f, WaveType.Sine);
            clipSnap = CreateSnapClick("SE_Snap");
            clipDelete = CreateSweep("SE_Delete", 0.14f, 480f, 180f, WaveType.Triangle);
            clipTick = CreateSweep("SE_Tick", 0.06f, 740f, 920f, WaveType.Sine);
            clipStep = CreateSweep("SE_Step", 0.07f, 240f, 300f, WaveType.Triangle);
            clipTurn = CreateSweep("SE_Turn", 0.09f, 340f, 440f, WaveType.Sine);
            clipJump = CreateSweep("SE_Jump", 0.22f, 320f, 880f, WaveType.Sine);
            clipBump = CreateSweep("SE_Bump", 0.15f, 160f, 75f, WaveType.Square);
            clipSwitch = CreateNotes("SE_Switch", new[] { 523.25f, 783.99f }, 0.08f, WaveType.Triangle);
            clipPickup = CreateNotes("SE_Pickup", new[] { 659.25f, 880.00f, 1174.66f }, 0.065f, WaveType.Sine);
            clipWarp = CreateSweep("SE_Warp", 0.28f, 260f, 1180f, WaveType.Triangle);
            clipClear = CreateNotes("SE_Clear", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.11f, WaveType.Triangle);
        }

        private enum WaveType { Sine, Triangle, Square }

        private static AudioClip CreateSweep(string name, float duration, float startFreq, float endFreq, WaveType wave)
        {
            const int sampleRate = 44100;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * (1f - t);
                data[i] = SampleWave(phase, wave) * env * 0.65f;
            }

            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSnapClick(string name)
        {
            const int sampleRate = 44100;
            float duration = 0.11f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];
            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                p1 += 2f * Mathf.PI * 980f / sampleRate;
                p2 += 2f * Mathf.PI * 1470f / sampleRate;
                float click = t < 0.08f ? Mathf.Sin(t * 200f) * 0.5f : 0f;
                float env = Mathf.Exp(-t * 16f);
                data[i] = ((Mathf.Sin(p1) * 0.6f + Mathf.Sin(p2) * 0.4f) * env + click) * 0.6f;
            }

            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNotes(string name, float[] freqs, float noteDuration, WaveType wave)
        {
            const int sampleRate = 44100;
            int perNote = Mathf.RoundToInt(sampleRate * noteDuration);
            int tail = Mathf.RoundToInt(sampleRate * 0.14f);
            int total = perNote * freqs.Length + tail;
            float[] data = new float[total];

            for (int n = 0; n < freqs.Length; n++)
            {
                int start = n * perNote;
                int len = (n == freqs.Length - 1) ? perNote + tail : perNote;
                float phase = 0f;
                for (int i = 0; i < len && start + i < total; i++)
                {
                    float t = (float)i / len;
                    phase += 2f * Mathf.PI * freqs[n] / sampleRate;
                    float attack = Mathf.Min(1f, t * 14f);
                    float decay = 1f - t * 0.85f;
                    data[start + i] += SampleWave(phase, wave) * attack * decay * 0.55f;
                }
            }

            var clip = AudioClip.Create(name, total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float SampleWave(float phase, WaveType wave)
        {
            return wave switch
            {
                WaveType.Square => Mathf.Sign(Mathf.Sin(phase)) * 0.5f,
                WaveType.Triangle => Mathf.Asin(Mathf.Sin(phase)) * (2f / Mathf.PI),
                _ => Mathf.Sin(phase)
            };
        }
    }
}
