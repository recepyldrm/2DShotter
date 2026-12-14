using UnityEngine;

// Destekçi paketi: tek seferlik gerçek para ürünü (Play Console'da
// "supporter_pack" kimliğiyle, tek seferlik / yönetilen ürün olarak açılır).
//  - Ödüllü reklam teklifleri (devam et, çift altın, ücretsiz altın...) reklam
//    izlemeden ödül verir; günlük sınırlar aynen geçerlidir.
//  - İlk satın almada BonusGold altın verilir. Satın alımlar her açılışta
//    mağazadan geri yüklenir; geri yüklemede altın tekrar verilmez.
public static class SupporterPack
{
    public const string ProductId = "supporter_pack";
    public const int BonusGold = 3000;

    public static bool Owned => PlayerPrefs.GetInt(GameKeys.SupporterPack, 0) == 1;

    // purchasedNow: mağazadan yeni gelen ödeme (geri yükleme değil)
    public static void Grant(bool purchasedNow)
    {
        PlayerPrefs.SetInt(GameKeys.SupporterPack, 1);

        if (purchasedNow && PlayerPrefs.GetInt(GameKeys.SupporterGoldGiven, 0) == 0)
        {
            PlayerPrefs.SetInt(GameKeys.SupporterGoldGiven, 1);
            PlayerProgress.AddGold(BonusGold);
        }

        PlayerPrefs.Save();
    }

    public static string Title => Loc.Pick("DESTEKÇİ PAKETİ", "SUPPORTER PACK");

    public static string Description => Loc.Pick(
        "+" + BonusGold + " altın · reklam izlemeden ödüller",
        "+" + BonusGold + " gold · rewards without ads");
}
