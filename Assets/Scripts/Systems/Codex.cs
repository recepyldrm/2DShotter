using System.Collections.Generic;
using UnityEngine;

// Codex / ansiklopedi: karşılaşılan düşmanlar, özel türler, bosslar ve yapılan
// silah evrimleri ve bölümler. Bir kayıt ilk öldürmede (evrimde: ilk yapılışta,
// bölümde: ilk ulaşıldığında) açılır;
// açılmamışlar menüde "???" görünür. Öldürme sayıları oyun boyunca bellekte
// biriktirilir ve oyun sonunda CareerStats'e yazılır.
public static class Codex
{
    public enum Category
    {
        Enemy,
        Special,
        Boss,
        Evolution,
        Stage
    }

    public class Entry
    {
        public readonly string id;
        public readonly Category category;
        public readonly string titleTr, titleEn, descriptionTr, descriptionEn;

        public Entry(string id, Category category, string titleTr, string titleEn, string descriptionTr, string descriptionEn)
        {
            this.id = id;
            this.category = category;
            this.titleTr = titleTr;
            this.titleEn = titleEn;
            this.descriptionTr = descriptionTr;
            this.descriptionEn = descriptionEn;
        }

        public string Title => Loc.Pick(titleTr, titleEn);
        public string Description => Loc.Pick(descriptionTr, descriptionEn);
    }

    public const string EliteId = "elite";

    public static string EnemyId(EnemyType.Type type) => "enemy_" + type;

    private static List<Entry> all;

    public static IReadOnlyList<Entry> All
    {
        get
        {
            if (all == null)
                all = Build();

            return all;
        }
    }

    static List<Entry> Build()
    {
        List<Entry> list = new List<Entry>
        {
            new Entry(EnemyId(EnemyType.Type.Normal), Category.Enemy, "PİYADE", "GRUNT",
                "Sıradan ama kalabalık. Dalgaların bel kemiği.",
                "Ordinary but numerous. The backbone of every wave."),
            new Entry(EnemyId(EnemyType.Type.Runner), Category.Enemy, "KOŞUCU", "RUNNER",
                "Hızlı ve kırılgan. Sana ulaşmadan indir.",
                "Fast and fragile. Drop it before it reaches you."),
            new Entry(EnemyId(EnemyType.Type.Tank), Category.Enemy, "TANK", "TANK",
                "Yavaş ama çok dayanıklı. Delici mermiler işe yarar.",
                "Slow but very tough. Piercing bullets help."),
            new Entry(EnemyId(EnemyType.Type.Bomber), Category.Enemy, "BOMBACI", "BOMBER",
                "Ölünce patlar; yakınındaysan hasar alırsın.",
                "Explodes on death; you take damage if it is close."),
            new Entry(EnemyId(EnemyType.Type.FireResistant), Category.Enemy, "ALEV ZIRHLI", "FLAMEGUARD",
                "Yanmaya dayanıklı. Ona karşı başka bir silah kullan.",
                "Resists burning. Use something other than fire."),
            new Entry(EnemyId(EnemyType.Type.FreezeResistant), Category.Enemy, "BUZ ZIRHLI", "FROSTGUARD",
                "Yavaşlatmaya dayanıklı. Hızını kaybetmez.",
                "Resists slowing. It keeps its pace."),

            new Entry(EnemyVariant.IntroIds[0], Category.Special, "NİŞANCI", "GUNNER",
                "Belli bir mesafede durup uzaktan ateş eder. Öncelikli hedef.",
                "Stops at a distance and shoots. A priority target."),
            new Entry(EnemyVariant.IntroIds[1], Category.Special, "KALKANLI", "SHIELDED",
                "Önündeki kalkan hasarı emer. Yanma hasarı kalkanı deler.",
                "Its shield absorbs damage. Burn damage goes through."),
            new Entry(EnemyVariant.IntroIds[2], Category.Special, "BÖLÜNEN", "SPLITTER",
                "Ölünce iki küçük ve hızlı kopyaya ayrılır.",
                "Splits into two small, fast copies when it dies."),
            new Entry(EnemyVariant.IntroIds[3], Category.Special, "ŞİFACI", "HEALER",
                "Birkaç saniyede bir etrafındaki düşmanları iyileştirir. Öncelikli hedef.",
                "Heals nearby enemies every few seconds. A priority target."),
            new Entry(EnemyVariant.IntroIds[4], Category.Special, "ATILGAN", "DASHER",
                "Parlayıp hazırlandıktan sonra sana hızla atılır.",
                "Flashes, then dashes at you at high speed."),
            new Entry(EliteId, Category.Special, "ELİT", "ELITE",
                "Altın parıltılı, iri ve çok dayanıklı. Ölünce ödül sandığı bırakır.",
                "Golden, large and very tough. Drops a reward chest when it dies."),
        };

        for (int i = 0; i < BossWaveManager.IntroIds.Length; i++)
        {
            list.Add(new Entry(
                BossWaveManager.IntroIds[i],
                Category.Boss,
                BossWaveManager.ArchetypeTitles[i],
                LocEnglishOr(BossWaveManager.ArchetypeTitles[i]),
                BossWaveManager.ArchetypeIntros[i],
                LocEnglishOr(BossWaveManager.ArchetypeIntros[i])));
        }

        for (int i = 0; i < StageThemes.ThemeCount; i++)
        {
            string name = StageThemes.NameTurkish(i);
            string ruleTr = StageThemes.RuleTurkish(i);
            string ruleEn = StageThemes.RuleEnglish(i);

            list.Add(new Entry(
                StageThemes.CodexId(i),
                Category.Stage,
                name,
                LocEnglishOr(name),
                string.IsNullOrEmpty(ruleTr) ? "Başlangıç bölgesi; özel kural yok." : ruleTr,
                string.IsNullOrEmpty(ruleEn) ? "The starting zone; no special rule." : ruleEn));
        }

        foreach (WeaponEvolutions.Evolution evolution in AllEvolutionsAndFusions())
        {
            list.Add(new Entry(
                evolution.CodexId,
                Category.Evolution,
                evolution.titleTr,
                evolution.titleEn,
                evolution.descriptionTr,
                evolution.descriptionEn));
        }

        return list;
    }

    static System.Collections.Generic.IEnumerable<WeaponEvolutions.Evolution> AllEvolutionsAndFusions()
    {
        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
            yield return evolution;

        foreach (WeaponEvolutions.Evolution fusion in WeaponEvolutions.Fusions)
            yield return fusion;
    }

    static string LocEnglishOr(string turkish) =>
        LocEnglish.Table.TryGetValue(turkish, out string english) ? english : turkish;

    public static Entry Find(string id)
    {
        foreach (Entry entry in All)
        {
            if (entry.id == id)
                return entry;
        }

        return null;
    }

    // ==================================
    // KEŞİF
    // ==================================

    private static HashSet<string> seen;

    static HashSet<string> Seen
    {
        get
        {
            if (seen == null)
            {
                seen = new HashSet<string>();

                foreach (string id in PlayerPrefs.GetString(GameKeys.CodexSeen, string.Empty).Split(','))
                {
                    if (!string.IsNullOrEmpty(id))
                        seen.Add(id);
                }
            }

            return seen;
        }
    }

    public static bool IsDiscovered(string id) => Seen.Contains(id);

    public static int DiscoveredCount
    {
        get
        {
            int count = 0;

            foreach (Entry entry in All)
            {
                if (IsDiscovered(entry.id))
                    count++;
            }

            return count;
        }
    }

    // Yeni keşifse true.
    public static bool Discover(string id)
    {
        if (string.IsNullOrEmpty(id) || !Seen.Add(id))
            return false;

        PlayerPrefs.SetString(GameKeys.CodexSeen, string.Join(",", SeenList()));
        return true;
    }

    public static List<string> SeenList()
    {
        List<string> list = new List<string>(Seen);
        list.Sort(System.StringComparer.Ordinal);
        return list;
    }

    public static void ApplyFromCloud(List<string> ids)
    {
        seen = null;
        PlayerPrefs.SetString(GameKeys.CodexSeen, string.Join(",", ids ?? new List<string>()));
    }

    public static void Reload()
    {
        seen = null;
        pendingKills.Clear();
    }

    // ==================================
    // ÖLDÜRME SAYILARI
    // ==================================

    private static readonly Dictionary<string, int> pendingKills = new Dictionary<string, int>();

    public static int Kills(string id) => CareerStats.Get(CareerStats.KillsPrefix + id) + PendingKills(id);

    static int PendingKills(string id) => pendingKills.TryGetValue(id, out int count) ? count : 0;

    // EnemyHealth / BossWaveManager her öldürmede çağırır.
    public static void RecordKill(string id)
    {
        if (string.IsNullOrEmpty(id))
            return;

        Discover(id);
        pendingKills[id] = PendingKills(id) + 1;
    }

    // Oyun sonunda / uygulama arka plana alınınca: biriken sayıları kalıcı yap.
    public static void CommitKills()
    {
        if (pendingKills.Count == 0)
            return;

        foreach (KeyValuePair<string, int> entry in pendingKills)
        {
            CareerStats.Add(CareerStats.KillsPrefix + entry.Key, entry.Value);
        }

        pendingKills.Clear();
    }
}
