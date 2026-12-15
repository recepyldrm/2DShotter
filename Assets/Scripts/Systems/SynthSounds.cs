using System.Collections.Generic;
using UnityEngine;

// Kodla üretilen kısa ses efektleri (ek ses dosyası gerekmez).
// AudioManager'daki ilgili alana gerçek bir ses dosyası atanırsa o kullanılır.
public static class SynthSounds
{
    public enum Sound
    {
        Laser,
        Shotgun,
        Minigun,
        Sniper,
        Rocket,
        ShieldHit,
        ShieldBreak,
        RewardChime,
        QuestComplete,
        Evolution,   // silah evrimi: yükselen akor + parıltı
        ChestOpen,   // sandık: kilit tıkı + parlak çan
        Pickup,      // eşya: kısa yükselen "blip"
        EliteRoar,   // elit geldi: alçak, kirli uğultu

        // Yetenek kartları
        SkillLaser,  // lazer ışını: şarj + kalın vızıltı
        Vortex,      // girdap: alçalan, dönen uğultu
        Flame,       // alev: gürleyen gürültü
        RocketLaunch,// roket: fıs + ıslık
        Poison,      // zehir: köpüren fısıltı
        Boomerang,   // bumerang: dönen "vuuv"
        Plane,       // hava desteği: pervane motoru, yaklaşıp uzaklaşan
        BombWhistle, // düşen bomba: alçalan ıslık
        Curse,       // lanetli kart: uğursuz alçak akor

        // Silah sesleri (devam)
        Pistol,      // çift tabanca: kısa, keskin "pat"
        Plasma,      // plazma: dalgalı, tok "bvuum"
        Tesla,       // tesla: cızırtılı elektrik çatlaması
        Cryo,        // dondurucu: kristal "tın" + buzlu fısıltı
        Heat,        // kızışan: tok, cızırtılı ateş patlaması
        Vampire,     // vampir: boğuk vuruş + emme sesi
        Shard,       // parça: cam kırılması gibi keskin çatlama
        Gold,        // altın: kısa atış + para "çing"i
        BlackHole    // kara delik: alçalan derin uğultu ve titreşim
    }

    private const int SampleRate = 22050;

    private static readonly Dictionary<Sound, AudioClip> cache = new Dictionary<Sound, AudioClip>();

    // Gürültü her seferinde aynı olsun (sesler her açılışta birebir aynı duyulsun)
    private static System.Random noise;

    public static AudioClip Get(Sound sound)
    {
        if (cache.TryGetValue(sound, out AudioClip clip) && clip != null)
            return clip;

        noise = new System.Random(1234 + (int)sound);
        clip = Create(sound);
        cache[sound] = clip;
        return clip;
    }

    static AudioClip Create(Sound sound)
    {
        switch (sound)
        {
            case Sound.Laser: return Build("Laser", 0.14f, Laser);
            case Sound.Shotgun: return Build("Shotgun", 0.26f, Shotgun);
            case Sound.Minigun: return Build("Minigun", 0.06f, Minigun);
            case Sound.Sniper: return Build("Sniper", 0.32f, Sniper);
            case Sound.Rocket: return Build("Rocket", 0.34f, Rocket);
            case Sound.ShieldHit: return Build("ShieldHit", 0.16f, ShieldHit);
            case Sound.ShieldBreak: return Build("ShieldBreak", 0.4f, ShieldBreak);
            case Sound.RewardChime: return Build("RewardChime", 0.55f, RewardChime);
            case Sound.Evolution: return Build("Evolution", 1.1f, Evolution);
            case Sound.ChestOpen: return Build("ChestOpen", 0.6f, ChestOpen);
            case Sound.Pickup: return Build("Pickup", 0.16f, Pickup);
            case Sound.EliteRoar: return Build("EliteRoar", 0.7f, EliteRoar);
            case Sound.SkillLaser: return Build("SkillLaser", 0.45f, SkillLaser);
            case Sound.Vortex: return Build("Vortex", 1.2f, Vortex);
            case Sound.Flame: return Build("Flame", 1.2f, Flame);
            case Sound.RocketLaunch: return Build("RocketLaunch", 0.4f, Rocket);
            case Sound.Poison: return Build("Poison", 0.6f, Poison);
            case Sound.Boomerang: return Build("Boomerang", 0.5f, Boomerang);
            case Sound.Plane: return Build("Plane", 1.9f, Plane);
            case Sound.BombWhistle: return Build("BombWhistle", 0.45f, BombWhistle);
            case Sound.Curse: return Build("Curse", 1f, Curse);
            case Sound.Pistol: return Build("Pistol", 0.1f, Pistol);
            case Sound.Plasma: return Build("Plasma", 0.32f, Plasma);
            case Sound.Tesla: return Build("Tesla", 0.22f, Tesla);
            case Sound.Cryo: return Build("Cryo", 0.26f, Cryo);
            case Sound.Heat: return Build("Heat", 0.16f, Heat);
            case Sound.Vampire: return Build("Vampire", 0.24f, Vampire);
            case Sound.Shard: return Build("Shard", 0.18f, Shard);
            case Sound.Gold: return Build("Gold", 0.22f, Gold);
            case Sound.BlackHole: return Build("BlackHole", 0.45f, BlackHole);
            default: return Build("QuestComplete", 0.42f, QuestComplete);
        }
    }

    static AudioClip Build(string name, float seconds, System.Func<float, float, float> generator)
    {
        int length = Mathf.CeilToInt(seconds * SampleRate);
        float[] data = new float[length];

        for (int i = 0; i < length; i++)
        {
            float t = (float)i / SampleRate;
            data[i] = Mathf.Clamp(generator(t, t / seconds), -1f, 1f);
        }

        // Başta / sonda tık sesi olmasın
        int fade = Mathf.Min(64, length / 4);
        for (int i = 0; i < fade; i++)
        {
            float k = (float)i / fade;
            data[i] *= k;
            data[length - 1 - i] *= k;
        }

        AudioClip clip = AudioClip.Create("Synth_" + name, length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // ==================================
    // ÜRETİCİLER (t: saniye, p: 0-1 ilerleme)
    // ==================================

    static float Noise() => (float)(noise.NextDouble() * 2.0 - 1.0);

    static float Sine(float frequency, float t) => Mathf.Sin(2f * Mathf.PI * frequency * t);

    // Perdesi hızla düşen ince "zap"
    static float Laser(float t, float p)
    {
        float frequency = Mathf.Lerp(1900f, 380f, Mathf.Sqrt(p));
        float square = Mathf.Sign(Sine(frequency, t)) * 0.35f + Sine(frequency * 2f, t) * 0.25f;
        return square * Mathf.Exp(-p * 3.5f) * 0.6f;
    }

    // Tok patlama: gürültü + alçak darbe
    static float Shotgun(float t, float p)
    {
        float body = Noise() * Mathf.Exp(-p * 7f) * 0.7f;
        float thump = Sine(Mathf.Lerp(120f, 45f, p), t) * Mathf.Exp(-p * 5f) * 0.8f;
        return body + thump;
    }

    // Çok kısa, kuru "tık"
    static float Minigun(float t, float p)
    {
        return (Noise() * 0.6f + Sine(900f, t) * 0.3f) * Mathf.Exp(-p * 9f);
    }

    // Keskin çatlama + derin yankı
    static float Sniper(float t, float p)
    {
        float crack = Noise() * Mathf.Exp(-t * 60f) * 1.1f;
        float boom = Sine(Mathf.Lerp(90f, 40f, p), t) * Mathf.Exp(-p * 4f) * 0.75f;
        float tail = Noise() * 0.12f * Mathf.Exp(-p * 3f);
        return crack + boom + tail;
    }

    // Yükselen ıslık + gürültü (fırlatma)
    static float Rocket(float t, float p)
    {
        float whoosh = Noise() * 0.45f * Mathf.Sin(Mathf.PI * p);
        float whistle = Sine(Mathf.Lerp(300f, 700f, p), t) * 0.25f * (1f - p);
        float thump = Sine(70f, t) * Mathf.Exp(-t * 25f) * 0.7f;
        return whoosh + whistle + thump;
    }

    // Metalik tın (uyumsuz frekanslar)
    static float ShieldHit(float t, float p)
    {
        float ring = Sine(1250f, t) * 0.4f + Sine(1870f, t) * 0.3f + Sine(2640f, t) * 0.2f;
        return (ring + Noise() * 0.15f * Mathf.Exp(-t * 80f)) * Mathf.Exp(-p * 6f) * 0.7f;
    }

    // Cam kırılması: yüksek tınılar + gürültü
    static float ShieldBreak(float t, float p)
    {
        float shards = Sine(2200f + 300f * Mathf.Sin(t * 90f), t) * 0.3f + Sine(3300f, t) * 0.2f;
        float crash = Noise() * Mathf.Exp(-p * 5f) * 0.6f;
        return (shards * Mathf.Exp(-p * 4f)) + crash;
    }

    // Ödül: yükselen dört nota (Do-Mi-Sol-Do)
    static float RewardChime(float t, float p)
    {
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        float step = 0.11f;
        float value = 0f;

        for (int i = 0; i < notes.Length; i++)
        {
            float local = t - i * step;
            if (local < 0f) continue;

            float envelope = Mathf.Exp(-local * 7f);
            value += (Sine(notes[i], local) * 0.5f + Sine(notes[i] * 2f, local) * 0.15f) * envelope;
        }

        return value * 0.45f;
    }

    // Evrim: hızla yükselen arpej, sonunda tutulan parlak akor ve hafif parıltı gürültüsü
    static float Evolution(float t, float p)
    {
        float[] notes = { 392f, 523.25f, 659.25f, 783.99f, 1046.5f };
        float step = 0.07f;
        float value = 0f;

        for (int i = 0; i < notes.Length; i++)
        {
            float local = t - i * step;
            if (local < 0f) continue;

            // Son nota uzun tutulur
            float decay = i == notes.Length - 1 ? 2.2f : 9f;
            float envelope = Mathf.Exp(-local * decay);
            value += (Sine(notes[i], local) * 0.45f + Sine(notes[i] * 1.5f, local) * 0.15f) * envelope;
        }

        float shimmer = Noise() * 0.06f * Mathf.Sin(Mathf.PI * p) * Sine(9f, t);
        return (value + shimmer) * 0.5f;
    }

    // Sandık: kısa metalik kilit tıkı, ardından iki parlak çan
    static float ChestOpen(float t, float p)
    {
        float click = (Noise() * 0.5f + Sine(1800f, t) * 0.4f) * Mathf.Exp(-t * 90f);
        float local1 = t - 0.06f;
        float bell1 = local1 > 0f ? (Sine(1174.7f, local1) * 0.4f + Sine(2349.3f, local1) * 0.15f) * Mathf.Exp(-local1 * 6f) : 0f;
        float local2 = t - 0.16f;
        float bell2 = local2 > 0f ? (Sine(1568f, local2) * 0.4f + Sine(3136f, local2) * 0.12f) * Mathf.Exp(-local2 * 5f) : 0f;
        return (click + bell1 + bell2) * 0.6f;
    }

    // Eşya: perdesi hızla yükselen kısa kare dalga
    static float Pickup(float t, float p)
    {
        float frequency = Mathf.Lerp(600f, 1500f, p);
        return Mathf.Sign(Sine(frequency, t)) * 0.25f * (1f - p);
    }

    // Elit: alçak, titreşimli, gürültülü uğultu
    static float EliteRoar(float t, float p)
    {
        float wobble = 1f + 0.08f * Sine(11f, t);
        float body = Sine(70f * wobble, t) * 0.6f + Sine(105f * wobble, t) * 0.3f;
        float grit = Noise() * 0.25f;
        float envelope = Mathf.Sin(Mathf.PI * Mathf.Min(1f, p * 1.4f));
        return (body + grit) * envelope * 0.7f;
    }

    // Lazer: kısa yükselen şarj, ardından titreşimli kalın vızıltı
    static float SkillLaser(float t, float p)
    {
        float charge = t < 0.06f ? Sine(Mathf.Lerp(600f, 1800f, t / 0.06f), t) * 0.3f : 0f;
        float hum = Sine(220f + 30f * Sine(40f, t), t) * 0.35f + Mathf.Sign(Sine(440f, t)) * 0.12f + Sine(1320f, t) * 0.08f;
        float body = t >= 0.04f ? hum * Mathf.Exp(-(t - 0.04f) * 5f) : 0f;
        return (charge + body + Noise() * 0.05f * (1f - p)) * 0.8f;
    }

    // Girdap: alçalan ve dalgalanan uğultu, rüzgâr gürültüsü
    static float Vortex(float t, float p)
    {
        float swirl = 1f + 0.3f * Sine(6f + 4f * p, t);
        float tone = Sine(Mathf.Lerp(180f, 60f, p) * swirl, t) * 0.4f;
        float wind = Noise() * 0.25f * (0.5f + 0.5f * Sine(5f, t));
        return (tone + wind) * Mathf.Sin(Mathf.PI * p) * 0.75f;
    }

    // Alev: gürleyen alçak gürültü (filtreli görünüm için yavaş dalgalanma)
    private static float flameLow;
    static float Flame(float t, float p)
    {
        flameLow = Mathf.Lerp(flameLow, Noise(), 0.12f);
        float roar = flameLow * 1.6f + Noise() * 0.12f;
        float flutter = 0.75f + 0.25f * Sine(13f, t);
        float envelope = Mathf.Min(1f, p * 12f) * (1f - Mathf.Pow(p, 3f));
        return roar * flutter * envelope * 0.7f;
    }

    // Zehir: köpürme (rastgele kısa "blop"lar) + fısıltı
    static float Poison(float t, float p)
    {
        float bubbles = 0f;
        for (int i = 0; i < 5; i++)
        {
            float local = t - i * 0.09f - 0.02f * (i % 2);
            if (local < 0f) continue;
            bubbles += Sine(Mathf.Lerp(300f, 700f, Mathf.Min(1f, local * 18f)) + i * 60f, local) * Mathf.Exp(-local * 30f) * 0.4f;
        }

        float hiss = Noise() * 0.12f * Mathf.Sin(Mathf.PI * p);
        return (bubbles + hiss) * 0.8f;
    }

    // Bumerang: dönerken açılıp kapanan "vuv vuv" (genlik dalgalanan gürültü + ton)
    static float Boomerang(float t, float p)
    {
        float spin = 0.5f + 0.5f * Sine(14f, t);
        float tone = Sine(Mathf.Lerp(380f, 520f, p), t) * 0.2f;
        return (Noise() * 0.35f + tone) * spin * Mathf.Sin(Mathf.PI * p) * 0.8f;
    }

    // Uçak: pervane vınlaması; yaklaşırken yükselen, uzaklaşırken alçalan perde
    static float Plane(float t, float p)
    {
        float doppler = Mathf.Lerp(1.12f, 0.88f, p);
        float prop = 0.6f + 0.4f * Mathf.Sign(Sine(28f, t));
        float engine = (Sine(95f * doppler, t) * 0.5f + Sine(190f * doppler, t) * 0.25f + Noise() * 0.12f) * prop;
        return engine * Mathf.Sin(Mathf.PI * p) * 0.6f;
    }

    // Düşen bomba: alçalan ıslık
    static float BombWhistle(float t, float p)
    {
        return Sine(Mathf.Lerp(1500f, 500f, p), t) * 0.3f * Mathf.Min(1f, p * 6f) * (1f - p * 0.4f);
    }

    // Lanet: alçak, uyumsuz akor ve kirli titreme
    static float Curse(float t, float p)
    {
        float wobble = 1f + 0.02f * Sine(6f, t);
        float chord = Sine(110f * wobble, t) * 0.35f + Sine(155.6f * wobble, t) * 0.25f + Sine(233f, t) * 0.15f;
        return (chord + Noise() * 0.08f) * Mathf.Exp(-p * 2.5f) * Mathf.Min(1f, p * 20f) * 0.8f;
    }

    // Tabanca: keskin çatlama + kısa, tiz gövde
    static float Pistol(float t, float p)
    {
        float crack = Noise() * Mathf.Exp(-t * 110f) * 0.9f;
        float snap = Sine(Mathf.Lerp(1500f, 500f, Mathf.Sqrt(p)), t) * 0.3f * Mathf.Exp(-p * 9f);
        float body = Sine(Mathf.Lerp(220f, 140f, p), t) * 0.5f * Mathf.Exp(-p * 7f);
        return crack + snap + body;
    }

    // Plazma: alçalan, titreşen tok ton + kısa yükselen şarj
    static float Plasma(float t, float p)
    {
        float charge = t < 0.04f ? Sine(Mathf.Lerp(300f, 900f, t / 0.04f), t) * 0.25f : 0f;
        float wobble = 1f + 0.12f * Sine(28f, t);
        float tone = Sine(Mathf.Lerp(190f, 70f, p) * wobble, t) * 0.55f + Sine(Mathf.Lerp(380f, 140f, p) * wobble, t) * 0.2f;
        float fizz = Noise() * 0.08f * (1f - p);
        return (charge + (tone + fizz) * Mathf.Exp(-p * 3f) * Mathf.Min(1f, t * 60f)) * 0.75f;
    }

    // Tesla: elektrik vızıltısı (kesik kare dalga) + rastgele çatırtı + tiz zap
    static float Tesla(float t, float p)
    {
        float buzz = Mathf.Sign(Sine(110f, t)) * 0.18f * (0.5f + 0.5f * Mathf.Sign(Sine(37f, t)));
        float crackle = noise.NextDouble() < 0.08 ? Noise() * 0.9f : Noise() * 0.12f;
        float zap = Sine(Mathf.Lerp(2600f, 900f, p), t) * 0.22f * Mathf.Exp(-p * 6f);
        return (buzz + crackle + zap) * Mathf.Exp(-p * 3.5f) * 0.8f;
    }

    // Dondurucu: yüksek kristal tınılar + sönen buz fısıltısı
    static float Cryo(float t, float p)
    {
        float ring = (Sine(2350f, t) * 0.3f + Sine(3520f, t) * 0.18f + Sine(4710f, t) * 0.1f) * Mathf.Exp(-p * 7f);
        float hiss = Noise() * 0.22f * Mathf.Exp(-p * 4f) * (0.6f + 0.4f * Sine(60f, t));
        float click = Noise() * Mathf.Exp(-t * 140f) * 0.6f;
        return (ring + hiss + click) * 0.8f;
    }

    // Kızışan: kısa tok patlama + cızırtılı, alçalan sıcak ton
    static float Heat(float t, float p)
    {
        float crack = Noise() * Mathf.Exp(-t * 80f) * 0.7f;
        float tone = Mathf.Sign(Sine(Mathf.Lerp(420f, 180f, p), t)) * 0.2f + Sine(Mathf.Lerp(210f, 90f, p), t) * 0.45f;
        float sizzle = Noise() * 0.1f * (1f - p);
        return crack + (tone + sizzle) * Mathf.Exp(-p * 5f);
    }

    // Vampir: alçak, boğuk vuruş ve ardından yükselen kısa emme sesi
    static float Vampire(float t, float p)
    {
        float thump = Sine(Mathf.Lerp(110f, 55f, p), t) * 0.7f * Mathf.Exp(-p * 9f);
        float crack = Noise() * Mathf.Exp(-t * 90f) * 0.5f;
        float local = t - 0.06f;
        float slurp = local > 0f ? Sine(Mathf.Lerp(180f, 420f, local / 0.18f), local) * 0.22f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(local / 0.18f)) : 0f;
        return thump + crack + slurp;
    }

    // Parça: keskin çatlama ve dağılan cam tınıları
    static float Shard(float t, float p)
    {
        float crack = Noise() * Mathf.Exp(-t * 70f) * 0.9f;
        float glass = (Sine(2900f + 400f * Sine(70f, t), t) * 0.2f + Sine(4100f, t) * 0.12f) * Mathf.Exp(-p * 6f);
        float body = Sine(Mathf.Lerp(260f, 150f, p), t) * 0.35f * Mathf.Exp(-p * 8f);
        return crack + glass + body;
    }

    // Altın: kısa tabanca patlaması ve ardından parlak para tınısı
    static float Gold(float t, float p)
    {
        float crack = Noise() * Mathf.Exp(-t * 100f) * 0.7f;
        float body = Sine(Mathf.Lerp(240f, 150f, p), t) * 0.35f * Mathf.Exp(-p * 10f);
        float local = t - 0.035f;
        float ching = local > 0f ? (Sine(2637f, local) * 0.22f + Sine(3951f, local) * 0.12f) * Mathf.Exp(-local * 18f) : 0f;
        return crack + body + ching;
    }

    // Kara delik: hızla alçalan derin ton, dalgalanan uğultu ve emilen gürültü
    static float BlackHole(float t, float p)
    {
        float wobble = 1f + 0.15f * Sine(9f, t);
        float tone = Sine(Mathf.Lerp(160f, 38f, Mathf.Sqrt(p)) * wobble, t) * 0.6f;
        float sub = Sine(Mathf.Lerp(80f, 30f, p), t) * 0.3f;
        float suck = Noise() * 0.18f * p * (1f - p) * 4f;
        return (tone + sub + suck) * Mathf.Min(1f, t * 40f) * Mathf.Exp(-p * 2.2f) * 0.8f;
    }

    // Görev tamamlandı: iki notalı kısa "ding-dong"
    static float QuestComplete(float t, float p)
    {
        float first = t < 0.14f ? Sine(880f, t) * Mathf.Exp(-t * 12f) : 0f;
        float local = t - 0.12f;
        float second = local > 0f ? Sine(1318.5f, local) * Mathf.Exp(-local * 8f) : 0f;
        return (first + second) * 0.5f;
    }
}
