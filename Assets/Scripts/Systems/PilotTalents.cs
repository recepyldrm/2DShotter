using UnityEngine;

// PİLOT YETENEK AĞACI: bir pilotla oynanan her RunsPerPoint oyunda 1 yetenek puanı.
// Üç dal (SALDIRI, SAVUNMA, DESTEK), her dalda sırayla açılan 3 düğüm. Puanlar pilota
// özeldir; sıfırlamak ücretsizdir. Günlük meydan okumada kapalıdır (herkes eşit).
// Ranklar PlayerPrefs'te pilot ve dal başına tutulur (bulut kaydına da girer).
public static class PilotTalents
{
    public enum Branch { Attack, Defense, Support }

    public const int BranchCount = 3;
    public const int Depth = 3;
    public const int RunsPerPoint = 5;
    public const int MaxPoints = BranchCount * Depth;

    // SALDIRI
    public const float AttackDamage = 0.04f;
    public const float AttackCrit = 0.05f;
    public const float AttackFireRate = 0.06f;

    // SAVUNMA
    public const int DefenseHealth = 15;
    public const float DefenseDamageTaken = 0.95f;
    public const float DefenseHealing = 1.15f;

    // DESTEK
    public const float SupportGold = 1.08f;
    public const float SupportXp = 1.08f;
    public const float SupportRepulse = 1f;

    // ==================================
    // PUANLAR VE RANKLAR
    // ==================================

    public static string Key(Pilots.Pilot pilot, Branch branch) =>
        GameKeys.PilotTalentPrefix + pilot.id + "_" + (int)branch;

    public static int Points(Pilots.Pilot pilot) =>
        pilot == null ? 0 : Mathf.Min(MaxPoints, Pilots.RunsWith(pilot) / RunsPerPoint);

    public static int Rank(Pilots.Pilot pilot, Branch branch) =>
        pilot == null ? 0 : Mathf.Clamp(PlayerPrefs.GetInt(Key(pilot, branch), 0), 0, Depth);

    public static int Spent(Pilots.Pilot pilot)
    {
        int spent = 0;

        for (int i = 0; i < BranchCount; i++)
            spent += Rank(pilot, (Branch)i);

        return spent;
    }

    // Puanlar sıfırlanmış bir kayıttan (ya da azalan oyun sayısından) fazla harcanmış olabilir
    public static int Available(Pilots.Pilot pilot) => Mathf.Max(0, Points(pilot) - Spent(pilot));

    public static bool CanLearn(Pilots.Pilot pilot, Branch branch) =>
        pilot != null && Available(pilot) > 0 && Rank(pilot, branch) < Depth;

    public static bool Learn(Pilots.Pilot pilot, Branch branch)
    {
        if (!CanLearn(pilot, branch))
            return false;

        PlayerPrefs.SetInt(Key(pilot, branch), Rank(pilot, branch) + 1);
        PlayerPrefs.Save();
        PlayerProgress.NotifySaveDataChanged();
        return true;
    }

    public static void ResetAll(Pilots.Pilot pilot)
    {
        if (pilot == null)
            return;

        for (int i = 0; i < BranchCount; i++)
            PlayerPrefs.DeleteKey(Key(pilot, (Branch)i));

        PlayerPrefs.Save();
        PlayerProgress.NotifySaveDataChanged();
    }

    // Puanı fazla harcanmışsa (bulut kaydından eski sayı gelirse) baştan sayılır
    static int EffectiveRank(Pilots.Pilot pilot, Branch branch)
    {
        int rank = Rank(pilot, branch);
        return Spent(pilot) <= Points(pilot) ? rank : 0;
    }

    // ==================================
    // METİNLER
    // ==================================

    public static string BranchTitle(Branch branch)
    {
        switch (branch)
        {
            case Branch.Attack: return Loc.Pick("SALDIRI", "ATTACK");
            case Branch.Defense: return Loc.Pick("SAVUNMA", "DEFENSE");
            default: return Loc.Pick("DESTEK", "SUPPORT");
        }
    }

    // Dalın 'index'. düğümü (0..Depth-1)
    public static string NodeText(Branch branch, int index)
    {
        switch (branch)
        {
            case Branch.Attack:
                return index == 0 ? Loc.Pick("+%" + Pct(AttackDamage) + " hasar", "+" + Pct(AttackDamage) + "% damage")
                     : index == 1 ? Loc.Pick("+%" + Pct(AttackCrit) + " kritik şansı", "+" + Pct(AttackCrit) + "% crit chance")
                     : Loc.Pick("+%" + Pct(AttackFireRate) + " ateş hızı", "+" + Pct(AttackFireRate) + "% fire rate");

            case Branch.Defense:
                return index == 0 ? Loc.Pick("+" + DefenseHealth + " can", "+" + DefenseHealth + " health")
                     : index == 1 ? Loc.Pick("-%" + Pct(1f - DefenseDamageTaken) + " alınan hasar", "-" + Pct(1f - DefenseDamageTaken) + "% damage taken")
                     : Loc.Pick("+%" + Pct(DefenseHealing - 1f) + " iyileşme", "+" + Pct(DefenseHealing - 1f) + "% healing");

            default:
                return index == 0 ? Loc.Pick("+%" + Pct(SupportGold - 1f) + " altın", "+" + Pct(SupportGold - 1f) + "% gold")
                     : index == 1 ? Loc.Pick("+%" + Pct(SupportXp - 1f) + " tecrübe", "+" + Pct(SupportXp - 1f) + "% XP")
                     : Loc.Pick("İtme dalgası -" + SupportRepulse + " sn", "Repulse -" + SupportRepulse + "s cooldown");
        }
    }

    static int Pct(float value) => Mathf.RoundToInt(value * 100f);

    // ==================================
    // OYUNDA GEÇERLİ DEĞERLER (seçili pilot; meydan okumada kapalı)
    // ==================================

    static int ActiveRank(Branch branch) =>
        DailyChallenge.IsActive ? 0 : EffectiveRank(Pilots.Selected, branch);

    static bool Has(Branch branch, int index) => ActiveRank(branch) > index;

    public static float ActiveDamage => Has(Branch.Attack, 0) ? AttackDamage : 0f;
    public static float ActiveCritChance => Has(Branch.Attack, 1) ? AttackCrit : 0f;
    public static float ActiveFireRate => Has(Branch.Attack, 2) ? AttackFireRate : 0f;

    public static int ActiveMaxHealth => Has(Branch.Defense, 0) ? DefenseHealth : 0;
    public static float ActiveDamageTaken => Has(Branch.Defense, 1) ? DefenseDamageTaken : 1f;
    public static float ActiveHealing => Has(Branch.Defense, 2) ? DefenseHealing : 1f;

    public static float ActiveGold => Has(Branch.Support, 0) ? SupportGold : 1f;
    public static float ActiveXp => Has(Branch.Support, 1) ? SupportXp : 1f;
    public static float ActiveRepulseReduction => Has(Branch.Support, 2) ? SupportRepulse : 0f;
}
