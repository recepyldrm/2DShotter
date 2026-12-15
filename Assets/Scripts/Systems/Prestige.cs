using UnityEngine;

// PRESTİJ (yeniden doğuş): bütün kalıcı geliştirmeleri en üst seviyeye getiren oyuncu
// onları sıfırlayıp kalıcı bir prestij yıldızı alır. Her yıldız oyun içi altına +%5 verir
// ve yıldızlar profilde, yapı kartında ve paylaşımda görünür. En fazla 10 yıldız.
// Silahlar, pilotlar, kademeler ve diğer ilerleme sıfırlanmaz.
public static class Prestige
{
    public const int MaxStars = 10;
    public const float GoldBonusPerStar = 0.05f;

    public static int Stars => Mathf.Clamp(PlayerPrefs.GetInt(GameKeys.PrestigeStars, 0), 0, MaxStars);

    public static float GoldMultiplier => 1f + GoldBonusPerStar * Stars;

    // Bütün kalıcı geliştirmeler en üst seviyede mi
    public static bool AllUpgradesMaxed
    {
        get
        {
            foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
            {
                if (!PermanentUpgrades.IsMaxed(upgrade))
                    return false;
            }

            return true;
        }
    }

    public static bool CanPrestige => Stars < MaxStars && AllUpgradesMaxed;

    // Kaç geliştirme en üst seviyede (ilerleme göstergesi için)
    public static int MaxedCount
    {
        get
        {
            int count = 0;

            foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
            {
                if (PermanentUpgrades.IsMaxed(upgrade))
                    count++;
            }

            return count;
        }
    }

    public static bool TryPrestige()
    {
        if (!CanPrestige)
            return false;

        SetStars(Stars + 1);

        foreach (PermanentUpgrades.Upgrade upgrade in PermanentUpgrades.All)
            PlayerProgress.SetPermanentUpgradeLevel(upgrade.id, 0);

        return true;
    }

    // Bulut kaydı: daha çok yıldızlı kayıt gelirse geliştirmeler o kayda göre baştan kurulur
    public static void SetStars(int stars)
    {
        PlayerPrefs.SetInt(GameKeys.PrestigeStars, Mathf.Clamp(stars, 0, MaxStars));
    }

    // "PRESTİJ 3" gibi kısa gösterim (yıldız yoksa boş; piksel fontta yıldız karakteri yok)
    public static string Badge(int stars) => stars > 0 ? "<color=#FFD24D>" + Loc.Pick("PRESTİJ ", "PRESTIGE ") + stars + "</color>" : string.Empty;

    public static string Badge() => Badge(Stars);
}
