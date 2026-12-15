using UnityEngine;

/// <summary>
/// Tiny runtime PCM generators so juice still sings when clips are unset / LFS-missing.
/// Soft celestial tones — not a replacement for authored packs, just a safety net.
/// </summary>
public static class ProceduralJuiceAudio
{
    private static AudioClip _flick;
    private static AudioClip _snap;
    private static AudioClip _error;
    private static AudioClip _reveal;
    private static AudioClip _foundation;
    private static AudioClip _clear;
    private static AudioClip _star;
    private static AudioClip _win;
    private static AudioClip _lose;
    private static AudioClip _ui;
    private static AudioClip _hint;
    private static AudioClip _grit;
    private static AudioClip _thud;
    private static AudioClip _sight;
    private static AudioClip _pull;
    private static AudioClip _cascade;
    private static AudioClip _nebula;
    private static AudioClip _whooshBright;
    private static AudioClip _whooshDeep;

    public static AudioClip Flick => _flick ??= Chirp("proc_flick", 420f, 680f, 0.045f, 0.22f);
    public static AudioClip Snap => _snap ??= Chirp("proc_snap", 620f, 880f, 0.035f, 0.28f);
    public static AudioClip Error => _error ??= Chirp("proc_error", 180f, 110f, 0.12f, 0.18f, true);
    public static AudioClip Reveal => _reveal ??= Chord("proc_reveal", new[] { 523f, 659f, 784f }, 0.18f, 0.2f);
    public static AudioClip Foundation => _foundation ??= Chirp("proc_foundation", 740f, 990f, 0.06f, 0.25f);
    public static AudioClip Clear => _clear ??= Chord("proc_clear", new[] { 392f, 523f, 659f, 784f }, 0.35f, 0.22f);
    public static AudioClip Star => _star ??= Chirp("proc_star", 880f, 1320f, 0.08f, 0.3f);
    public static AudioClip Win => _win ??= Chord("proc_win", new[] { 523f, 659f, 784f, 1046f }, 0.55f, 0.28f);
    public static AudioClip Lose => _lose ??= Chord("proc_lose", new[] { 392f, 311f, 247f }, 0.45f, 0.2f);
    public static AudioClip UI => _ui ??= Chirp("proc_ui", 660f, 720f, 0.025f, 0.16f);
    public static AudioClip Hint => _hint ??= Chirp("proc_hint", 540f, 720f, 0.1f, 0.18f);
    public static AudioClip Grit => _grit ??= Chirp("proc_grit", 140f, 80f, 0.12f, 0.22f, true);
    public static AudioClip Thud => _thud ??= Chirp("proc_thud", 260f, 120f, 0.07f, 0.26f, true);
    public static AudioClip Sight => _sight ??= Chirp("proc_sight", 880f, 1400f, 0.09f, 0.2f);
    public static AudioClip Pull => _pull ??= Chirp("proc_pull", 200f, 320f, 0.11f, 0.22f, true);
    public static AudioClip Cascade => _cascade ??= Chirp("proc_cascade", 720f, 1020f, 0.04f, 0.2f);
    /// <summary>Cosmic airy chord for Nebula ticks / whoosh tails.</summary>
    public static AudioClip Nebula => _nebula ??= Chord("proc_nebula", new[] { 311f, 466f, 622f, 933f }, 0.22f, 0.18f);
    /// <summary>Bright air whoosh for Sight tails.</summary>
    public static AudioClip WhooshBright => _whooshBright ??= Chirp("proc_whoosh_bright", 520f, 980f, 0.08f, 0.16f);
    /// <summary>Deep air whoosh for Pull / cancel soft thuds.</summary>
    public static AudioClip WhooshDeep => _whooshDeep ??= Chirp("proc_whoosh_deep", 280f, 160f, 0.1f, 0.2f, true);

    private static AudioClip Chirp(string name, float startHz, float endHz, float seconds, float volume, bool saw = false)
    {
        int sampleRate = 22050;
        int samples = Mathf.Max(32, Mathf.CeilToInt(seconds * sampleRate));
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float n = i / (float)(samples - 1);
            float hz = Mathf.Lerp(startHz, endHz, n);
            float env = Mathf.Sin(n * Mathf.PI);
            float wave = saw
                ? (2f * ((t * hz) % 1f) - 1f)
                : Mathf.Sin(2f * Mathf.PI * hz * t);
            data[i] = wave * env * volume;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip Chord(string name, float[] hz, float seconds, float volume)
    {
        int sampleRate = 22050;
        int samples = Mathf.Max(32, Mathf.CeilToInt(seconds * sampleRate));
        float[] data = new float[samples];
        float inv = 1f / Mathf.Max(1, hz.Length);
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float n = i / (float)(samples - 1);
            float env = Mathf.Pow(1f - n, 0.45f) * Mathf.SmoothStep(0f, 1f, n * 8f);
            float sum = 0f;
            for (int h = 0; h < hz.Length; h++)
                sum += Mathf.Sin(2f * Mathf.PI * hz[h] * t);
            data[i] = sum * inv * env * volume;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
