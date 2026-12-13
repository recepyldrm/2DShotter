using UnityEngine;

// Bölüm müziği: ana müziğin altında çalan, kodla üretilen 12 saniyelik döngü.
// Her bölümün kendi akoru ve dokusu var (ek ses dosyası gerekmez):
//   0 Çorak Topraklar: La minör, esen rüzgâr
//   1 Kızıl Çöl: Re frig, kum hışırtısı ve doğu ezgisi (çekilen tel)
//   2 Zehirli Bataklık: Mi minör, boğuk uğultu ve kabarcıklar
//   3 Fırtına Kıyısı: Do minör, yağmur ve gök gürültüsü
//   4 Buzul Sınır: Fa maj7, soğuk esinti ve buz çanları
//   5 Karanlık Bölge: La-Mi bemol (tritone) uğultu ve kalp atışı
//   6 Kül Vadisi: Si minör, ateş çıtırtısı
// Ana müziğin perdesi de bölüme göre hafifçe değişir. AudioManager çalar.
public static class StageMusic
{
    public const int SampleRate = 22050;
    public const float LoopSeconds = 12f;
    private const float CrossfadeSeconds = 0.6f;
    private const float Peak = 0.45f;

    private enum Layer { None, Pluck, Bubble, Thunder, Chime, Pulse, Crackle }

    private class Recipe
    {
        public float[] chord;
        public float padGain;
        public float noiseCutoff;   // tek kutuplu alçak geçiren (0-1, büyük = parlak)
        public float noiseGain;
        public float noisePeriod;   // gürültü dalgalanması (sn), 0 = sabit
        public Layer texture;
        public float pitch = 1f;    // ana müzik perdesi
    }

    private static readonly Recipe[] Recipes =
    {
        new Recipe { chord = new[] { 110f, 164.8f, 220f }, padGain = 0.05f, noiseCutoff = 0.02f, noiseGain = 1.2f, noisePeriod = 4f },
        new Recipe { chord = new[] { 73.4f, 110f, 146.8f }, padGain = 0.05f, noiseCutoff = 0.05f, noiseGain = 0.35f, noisePeriod = 3f, texture = Layer.Pluck, pitch = 1.02f },
        new Recipe { chord = new[] { 82.4f, 123.5f, 196f }, padGain = 0.05f, noiseCutoff = 0.01f, noiseGain = 0.9f, texture = Layer.Bubble, pitch = 0.97f },
        new Recipe { chord = new[] { 65.4f, 98f, 155.6f }, padGain = 0.055f, noiseCutoff = 0.25f, noiseGain = 0.3f, texture = Layer.Thunder, pitch = 0.96f },
        new Recipe { chord = new[] { 174.6f, 220f, 261.6f, 329.6f }, padGain = 0.03f, noiseCutoff = 0.03f, noiseGain = 0.45f, noisePeriod = 6f, texture = Layer.Chime, pitch = 0.98f },
        new Recipe { chord = new[] { 55f, 77.8f }, padGain = 0.07f, noiseCutoff = 0.008f, noiseGain = 0.7f, texture = Layer.Pulse, pitch = 0.94f },
        new Recipe { chord = new[] { 61.7f, 92.5f, 146.8f }, padGain = 0.06f, noiseCutoff = 0.015f, noiseGain = 0.7f, noisePeriod = 4f, texture = Layer.Crackle },
        // Yıkık Santral: alçak trafo uğultusu + cızırtı
        new Recipe { chord = new[] { 50f, 100f, 150f }, padGain = 0.06f, noiseCutoff = 0.12f, noiseGain = 0.25f, noisePeriod = 2f, texture = Layer.Crackle, pitch = 1.01f },
    };

    public static int Count => Recipes.Length;

    private static readonly AudioClip[] cache = new AudioClip[Recipes.Length];

    public static float MainPitch(int theme) =>
        theme >= 0 && theme < Recipes.Length ? Recipes[theme].pitch : 1f;

    public static AudioClip Get(int theme)
    {
        theme = Mathf.Clamp(theme, 0, Recipes.Length - 1);

        if (cache[theme] == null)
        {
            float[] data = Render(theme);
            AudioClip clip = AudioClip.Create("StageMusic_" + theme, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            cache[theme] = clip;
        }

        return cache[theme];
    }

    // Döngü verisi (testler de kullanır). Sonundaki fazlalık başına karıştırılır: dikişsiz döner.
    public static float[] Render(int theme)
    {
        Recipe recipe = Recipes[Mathf.Clamp(theme, 0, Recipes.Length - 1)];
        System.Random random = new System.Random(1000 + theme);

        int length = Mathf.RoundToInt(SampleRate * LoopSeconds);
        int fade = Mathf.RoundToInt(SampleRate * CrossfadeSeconds);
        float[] raw = new float[length + fade];

        const float TwoPi = Mathf.PI * 2f;
        float noise = 0f;

        for (int i = 0; i < raw.Length; i++)
        {
            float t = (float)i / SampleRate;

            // Yavaşça kabarıp sönen akor (iki hafif akort farklı ses: canlı, dalgalı)
            float swell = 0.65f + 0.35f * Mathf.Sin(TwoPi * t / 6f);
            float pad = 0f;

            foreach (float frequency in recipe.chord)
            {
                pad += Mathf.Sin(TwoPi * frequency * t) + 0.6f * Mathf.Sin(TwoPi * frequency * 1.003f * t);
            }

            float sample = pad * recipe.padGain * swell;

            // Doku: süzülmüş gürültü (rüzgâr, kum, yağmur...)
            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            noise += (white - noise) * recipe.noiseCutoff;
            float gust = recipe.noisePeriod > 0f ? 0.55f + 0.45f * Mathf.Sin(TwoPi * t / recipe.noisePeriod) : 1f;
            sample += noise * recipe.noiseGain * gust;

            raw[i] = sample;
        }

        AddTexture(raw, recipe.texture, random);

        // Dikişsiz döngü: döngü sonrası kısım başa karışır
        float[] data = new float[length];

        for (int i = 0; i < length; i++)
        {
            if (i < fade)
            {
                float blend = (float)i / fade;
                data[i] = raw[i] * blend + raw[length + i] * (1f - blend);
            }
            else
            {
                data[i] = raw[i];
            }
        }

        Normalize(data);
        return data;
    }

    // ==================================
    // OLAYLAR
    // ==================================

    static void AddTexture(float[] raw, Layer texture, System.Random random)
    {
        switch (texture)
        {
            case Layer.Pluck:
                // Doğu ezgisi: Re frig dizisinden rastgele (ama her seferinde aynı) notalar
                float[] phrygian = { 293.7f, 311.1f, 370f, 392f, 440f, 466.2f, 523.3f };
                for (float t = 0.5f; t < LoopSeconds; t += 0.75f)
                {
                    if (random.NextDouble() < 0.7)
                        AddTone(raw, t, phrygian[random.Next(phrygian.Length)], 1.2f, 4f, 0.09f, true);
                }
                break;

            case Layer.Chime:
                float[] chimes = { 1046.5f, 1318.5f, 1568f, 1760f, 2093f };
                for (float t = 0.3f; t < LoopSeconds; t += 1.5f)
                {
                    if (random.NextDouble() < 0.6)
                        AddTone(raw, t, chimes[random.Next(chimes.Length)], 2f, 2f, 0.05f, false);
                }
                break;

            case Layer.Bubble:
                for (float t = 0.2f; t < LoopSeconds; t += 0.4f)
                {
                    if (random.NextDouble() < 0.5)
                        AddBubble(raw, t + (float)random.NextDouble() * 0.2f, 0.06f);
                }
                break;

            case Layer.Thunder:
                AddRumble(raw, 3.5f, random, 0.9f);
                AddRumble(raw, 9.2f, random, 0.6f);
                break;

            case Layer.Pulse:
                for (float t = 0.4f; t < LoopSeconds; t += 1.6f)
                {
                    AddKick(raw, t, 0.35f);
                    AddKick(raw, t + 0.28f, 0.2f);
                }
                break;

            case Layer.Crackle:
                for (float t = 0f; t < LoopSeconds; t += 0.05f)
                {
                    if (random.NextDouble() < 0.15)
                        AddClick(raw, t + (float)random.NextDouble() * 0.05f, random, 0.12f + (float)random.NextDouble() * 0.15f);
                }
                break;
        }
    }

    // Çekilen tel ya da çan: hızlı başlayıp üstel sönen ton
    static void AddTone(float[] raw, float start, float frequency, float duration, float decay, float gain, bool harmonic)
    {
        int from = Mathf.RoundToInt(start * SampleRate);
        int count = Mathf.RoundToInt(duration * SampleRate);

        for (int i = 0; i < count && from + i < raw.Length; i++)
        {
            float t = (float)i / SampleRate;
            float envelope = Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * decay);
            float wave = Mathf.Sin(2f * Mathf.PI * frequency * t);

            if (harmonic)
                wave += 0.3f * Mathf.Sin(4f * Mathf.PI * frequency * t);

            raw[from + i] += wave * envelope * gain;
        }
    }

    // Bataklık kabarcığı: perdesi hızla yükselen kısa ses
    static void AddBubble(float[] raw, float start, float gain)
    {
        int from = Mathf.RoundToInt(start * SampleRate);
        int count = Mathf.RoundToInt(0.09f * SampleRate);
        float phase = 0f;

        for (int i = 0; i < count && from + i < raw.Length; i++)
        {
            float t = (float)i / SampleRate;
            float frequency = Mathf.Lerp(280f, 720f, t / 0.09f);
            phase += 2f * Mathf.PI * frequency / SampleRate;
            raw[from + i] += Mathf.Sin(phase) * Mathf.Exp(-t * 35f) * gain;
        }
    }

    // Gök gürültüsü: koyu, uzun sönen gürültü
    static void AddRumble(float[] raw, float start, System.Random random, float gain)
    {
        int from = Mathf.RoundToInt(start * SampleRate);
        int count = Mathf.RoundToInt(3f * SampleRate);
        float low = 0f;

        for (int i = 0; i < count && from + i < raw.Length; i++)
        {
            float t = (float)i / SampleRate;
            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            low += (white - low) * 0.006f;
            float envelope = Mathf.Min(1f, t * 8f) * Mathf.Exp(-t * 1.2f);
            raw[from + i] += low * envelope * gain * 6f;
        }
    }

    // Kalp atışı: perdesi düşen alçak darbe
    static void AddKick(float[] raw, float start, float gain)
    {
        int from = Mathf.RoundToInt(start * SampleRate);
        int count = Mathf.RoundToInt(0.35f * SampleRate);

        for (int i = 0; i < count && from + i < raw.Length; i++)
        {
            float t = (float)i / SampleRate;
            float frequency = Mathf.Lerp(80f, 38f, Mathf.Clamp01(t / 0.12f));
            raw[from + i] += Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * 11f) * gain;
        }
    }

    // Ateş çıtırtısı: birkaç milisaniyelik gürültü
    static void AddClick(float[] raw, float start, System.Random random, float gain)
    {
        int from = Mathf.RoundToInt(start * SampleRate);
        int count = Mathf.RoundToInt(0.004f * SampleRate);

        for (int i = 0; i < count && from + i < raw.Length; i++)
        {
            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            raw[from + i] += white * (1f - (float)i / count) * gain;
        }
    }

    static void Normalize(float[] data)
    {
        float peak = 0f;

        foreach (float sample in data)
            peak = Mathf.Max(peak, Mathf.Abs(sample));

        if (peak <= 0.0001f)
            return;

        float scale = Peak / peak;

        for (int i = 0; i < data.Length; i++)
            data[i] *= scale;
    }
}
