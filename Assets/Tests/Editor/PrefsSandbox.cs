using System.Collections.Generic;
using UnityEngine;

// Testler gerçek PlayerPrefs'e yazar. Bu yardımcı, testin dokunacağı anahtarları
// başta yedekler ve sonda eski hâline getirir; böylece editördeki kayıtların bozulmaz.
public class PrefsSandbox
{
    private const string Missing = "\u0000__missing__";

    private struct Saved
    {
        public bool exists;
        public string text;
        public int number;
        public float real;
    }

    private readonly Dictionary<string, Saved> saved = new Dictionary<string, Saved>();

    public PrefsSandbox(IEnumerable<string> keys)
    {
        foreach (string key in keys)
        {
            saved[key] = new Saved
            {
                exists = PlayerPrefs.HasKey(key),
                text = PlayerPrefs.GetString(key, Missing),
                number = PlayerPrefs.GetInt(key, int.MinValue),
                real = PlayerPrefs.GetFloat(key, float.NaN)
            };

            PlayerPrefs.DeleteKey(key);
        }

        // Önbellekli sistemler temiz kayıttan okusun
        CareerStats.Reload();
        Codex.Reload();
    }

    public void Restore()
    {
        foreach (KeyValuePair<string, Saved> entry in saved)
        {
            Saved value = entry.Value;

            if (!value.exists)
            {
                PlayerPrefs.DeleteKey(entry.Key);
            }
            else if (value.text != Missing)
            {
                PlayerPrefs.SetString(entry.Key, value.text);
            }
            else if (value.number != int.MinValue)
            {
                PlayerPrefs.SetInt(entry.Key, value.number);
            }
            else
            {
                PlayerPrefs.SetFloat(entry.Key, value.real);
            }
        }

        PlayerPrefs.Save();

        CareerStats.Reload();
        Codex.Reload();
    }

    // İlerlemeye dokunan testlerin ortak anahtar listesi
    public static List<string> ProgressKeys()
    {
        List<string> keys = new List<string>
        {
            GameKeys.TotalGold,
            GameKeys.HighScore,
            GameKeys.SaveSignature,
            GameKeys.SaveTampered,
            GameKeys.SupporterPack,
            GameKeys.SupporterGoldGiven,
            GameKeys.ProgressModifiedAt,
            GameKeys.OwnedWeapons,
            GameKeys.SelectedWeapon,
            GameKeys.OwnedCompanionSkins,
            GameKeys.SelectedCompanionSkin,
            GameKeys.GrantedTransactions,
            GameKeys.StatBestLevel,
            GameKeys.StatTotalRuns,
            GameKeys.Difficulty,
            GameKeys.Ascension,
            GameKeys.AscensionUnlocked,
            GameKeys.QuestDate,
            GameKeys.QuestDate + "_List",
            GameKeys.WeeklyQuestWeek,
            GameKeys.WeeklyQuestWeek + "_List",
            GameKeys.WeeklyChestClaimed,
            GameKeys.SeasonIndex,
            GameKeys.SeasonPoints,
            GameKeys.SeasonPremium,
            GameKeys.SeasonFreeClaimed,
            GameKeys.SeasonPremiumClaimed,
            GameKeys.OwnedBulletSkins,
            GameKeys.SelectedBulletSkin,
            GameKeys.ChallengeDate,
            GameKeys.ChallengeBest,
            GameKeys.WeeklyTournamentWeek,
            GameKeys.WeeklyTournamentBest,
            GameKeys.AdaptiveDifficulty,
            GameKeys.PlayerSkillStart,
            GameKeys.CareerStats,
            GameKeys.CodexSeen,
            GameKeys.SelectedPilot,
            GameKeys.PilotsSeenLevel,
            GameKeys.HintsSeen,
            GameKeys.MenuAdDate,
            GameKeys.MenuAdCount,
            GameKeys.ReviewAsked,
            GameKeys.ReviewAskedRuns,
            GameKeys.BatterySaver,
            GameKeys.VibrationEnabled,
            GameKeys.VibrationStrength
        };

        foreach (GameModes.Mode mode in GameModes.Playable)
        {
            keys.Add(GameKeys.ModeBestPrefix + mode);
        }

        for (int i = 0; i < QuestBoard.QuestCount; i++)
        {
            keys.Add(GameKeys.QuestProgressPrefix + i);
            keys.Add(GameKeys.QuestClaimedPrefix + i);
            keys.Add(GameKeys.WeeklyQuestProgressPrefix + i);
            keys.Add(GameKeys.WeeklyQuestClaimedPrefix + i);
        }

        foreach (WeaponCatalog.Weapon weapon in WeaponCatalog.All)
        {
            keys.Add(GameKeys.WeaponLevelPrefix + weapon.id);
            keys.Add(WeaponMastery.Key(weapon));
        }

        for (int difficulty = 0; difficulty < 3; difficulty++)
            for (int ascension = 0; ascension <= AscensionLevels.Max; ascension++)
                keys.Add(GhostRecord.Key(difficulty, ascension));

        foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
        {
            keys.Add(GameKeys.PermanentUpgradePrefix + upgrade.id);

        keys.Add(GameKeys.PrestigeStars);
        keys.Add(GameKeys.SelectedTitle);
        }

        // Pilot uzmanlık ve yetenek seçimleri
        foreach (Pilots.Pilot pilot in Pilots.All)
        {
            keys.Add(GameKeys.PilotSpecPrefix + pilot.id);

            for (int i = 0; i < PilotTalents.BranchCount; i++)
                keys.Add(PilotTalents.Key(pilot, (PilotTalents.Branch)i));
        }

        return keys;
    }
}
