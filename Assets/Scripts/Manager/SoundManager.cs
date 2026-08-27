// ═══════════════════════════════════════════════════════════════
// SoundManager.cs  –  Hệ thống âm thanh tự tạo (procedural) + hỗ trợ
// file âm thanh thật khi có
// ═══════════════════════════════════════════════════════════════
// KHÔNG CẦN SETUP GÌ CẢ - tự động tạo khi cần dùng lần đầu, tự
// DontDestroyOnLoad, hoạt động bất kể bấm Play từ scene nào.
//
// DÙNG Ở BẤT KỲ ĐÂU:
//   SoundManager.Instance.PlayHarvest();
//   SoundManager.Instance.PlayError();
//
// NÂNG CẤP LÊN ÂM THANH THẬT (khi có file .wav/.mp3/.ogg):
//   1. Tạo folder Assets/Resources/SFX (nếu chưa có)
//   2. Copy file vào đó, đặt tên ĐÚNG theo bảng bên dưới:
//        harvest.wav, plant.wav, move.wav, error.wav, click.wav,
//        levelcomplete.wav, unlock.wav, timeup.wav, edgewrap.wav
//   3. Xong - code TỰ ĐỘNG ưu tiên dùng file thật thay vì tự tạo,
//      không cần sửa code gì cả.
//
// GỢI Ý NGUỒN ÂM THANH MIỄN PHÍ (CC0 - không cần ghi credit):
//   https://kenney.nl/assets?q=audio   (có sẵn pack "Farm Sounds", "UI Audio")
//   https://freesound.org             (kiểm tra license từng file)
// ═══════════════════════════════════════════════════════════════
using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    // ── Lazy singleton - tự tạo khi cần, không phụ thuộc scene nào ──
    private static SoundManager _instance;
    public static SoundManager Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("SoundManager");
                _instance = go.AddComponent<SoundManager>();
            }
            _instance.EnsureAudioSource();
            return _instance;
        }
    }

    [Range(0f, 1f)]
    [Tooltip("Âm lượng chung cho toàn bộ hiệu ứng âm thanh")]
    public float volume = 0.45f;

    private AudioSource _source;
    private readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();

    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        // Edit-mode smoke tests initialize the manager explicitly. Unity only
        // permits DontDestroyOnLoad while playing, so keep that persistence
        // behavior for the game without making editor verification throw.
        if (Application.isPlaying)
            DontDestroyOnLoad(gameObject);

        EnsureAudioSource();
    }

    // ─────────────────────────────────────────────────────────────
    #region Public API - gọi các hàm này từ nơi khác trong game

    /// <summary>Đổi âm lượng VÀ lưu lại luôn - dùng cho slider trong Pause menu.</summary>
    public void SetVolume(float v)
    {
        volume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat("CF_Volume", volume);
        PlayerPrefs.Save();
    }

    public void PlayHarvest() => Play("harvest", 440f, 0.08f);
    // FIX: thêm descend (330Hz -> ~198Hz) + kéo dài 0.10s -> 0.12s - tạo cảm
    // giác "đặt xuống đất" (cao độ hạ dần) thay vì tiếng "bíp" xác nhận
    // chung chung, đối lập với harvest (nhặt lên). Xem design/audio/sfx-spec.md.
    public void PlayPlant() => Play("plant", 330f, 0.12f, descend: true);
    public void PlayMove() => Play("move", 220f, 0.04f, volumeScale: 0.5f);
    public void PlayClick() => Play("click", 600f, 0.04f);
    public void PlayError() => Play("error", 150f, 0.22f, harsh: true);
    public void PlayTimeUp() => Play("timeup", 180f, 0.35f, harsh: true, descend: true);
    public void PlayLevelComplete() => Play("levelcomplete", 523f, 0.35f, chime: true);
    public void PlayUnlock() => Play("unlock", 660f, 0.18f, chime: true);
    /// <summary>Drone di chuyển vòng qua mép thế giới (wrap-around) - dùng
    /// THAY CHO tiếng move thường ở khung hình đó (không phát cả 2), cao độ
    /// tăng dần (220Hz -> ~264Hz) đối lập với plant (hạ dần) - "rời đi" thay
    /// vì "đặt xuống". Xem design/audio/sfx-spec.md mục edgewrap.</summary>
    public void PlayEdgeWrap() => Play("edgewrap", 220f, 0.10f, ascend: true, volumeScale: 0.5f);

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Core playback + generation

    private void Play(string key, float freq, float duration,
        bool harsh = false, bool chime = false, bool descend = false, bool ascend = false, float volumeScale = 1f)
    {
        EnsureAudioSource();
        var clip = GetClip(key, freq, duration, harsh, chime, descend, ascend);
        if (clip != null) _source.PlayOneShot(clip, volume * volumeScale);
    }

    private void EnsureAudioSource()
    {
        if (_source != null) return;

        // AddComponent does not consistently invoke Awake during editor-only
        // smoke tests. Lazy initialization keeps those tests and unusual scene
        // bootstrap orders safe without changing normal runtime behavior.
        volume = PlayerPrefs.GetFloat("CF_Volume", volume);
        _source = GetComponent<AudioSource>();
        if (_source == null) _source = gameObject.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.spatialBlend = 0f;
    }

    private AudioClip GetClip(string key, float freq, float duration, bool harsh, bool chime, bool descend, bool ascend = false)
    {
        if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

        // Ưu tiên file âm thanh THẬT trong Assets/Resources/SFX/{key}.*
        var real = Resources.Load<AudioClip>("SFX/" + key);
        AudioClip clip = real != null
            ? real
            : chime
                ? GenerateChime(freq, duration)
                : GenerateBeep(freq, duration, harsh, descend, ascend);

        _cache[key] = clip;
        return clip;
    }

    // Tiếng "bíp" đơn giản - sóng sine (êm) hoặc sóng vuông (gắt, dùng cho lỗi)
    // với envelope giảm dần tự nhiên, tránh nghe như tiếng còi báo động chói tai
    private static AudioClip GenerateBeep(float frequency, float duration, bool harsh, bool descend, bool ascend = false)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        var data = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float progress = (float)i / sampleCount;
            float t = (float)i / sampleRate;

            // descend: tần số giảm dần (VD: timeup, plant) - cảm giác "hụt
            // hẫng"/"đặt xuống". ascend: tần số tăng dần (VD: edgewrap) -
            // cảm giác "rời đi/phóng đi". Không dùng cùng lúc.
            float freqNow = descend ? frequency * (1f - progress * 0.4f)
                : ascend ? frequency * (1f + progress * 0.2f)
                : frequency;
            float envelope = 1f - progress;   // fade out tự nhiên về cuối

            float wave = harsh
                ? Mathf.Sign(Mathf.Sin(2 * Mathf.PI * freqNow * t))   // sóng vuông - "gắt" hơn
                : Mathf.Sin(2 * Mathf.PI * freqNow * t);              // sóng sine - êm hơn

            data[i] = wave * envelope * 0.28f;   // 0.28f: tránh vỡ tiếng/quá to
        }

        var clip = AudioClip.Create("Gen_" + frequency + "_" + harsh, sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Tiếng "chime" vui tai - 3 nốt hợp âm trưởng tăng dần, dùng cho
    // unlock/hoàn thành level (cảm giác tích cực, đáng để chờ đợi)
    private static AudioClip GenerateChime(float baseFreq, float duration)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        var data = new float[sampleCount];

        float[] notes = { baseFreq, baseFreq * 1.25f, baseFreq * 1.5f };  // hợp âm trưởng
        int samplesPerNote = sampleCount / notes.Length;

        for (int n = 0; n < notes.Length; n++)
        {
            for (int i = 0; i < samplesPerNote; i++)
            {
                int idx = n * samplesPerNote + i;
                if (idx >= sampleCount) break;

                float t = (float)i / sampleRate;
                float envelope = 1f - (float)i / samplesPerNote;
                data[idx] = Mathf.Sin(2 * Mathf.PI * notes[n] * t) * envelope * 0.28f;
            }
        }

        var clip = AudioClip.Create("Chime_" + baseFreq, sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    #endregion
}
