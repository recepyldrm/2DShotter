using UnityEngine;

// Kayıt koruması: altın, en yüksek skor, en iyi seviye ve açılmış kademe
// PlayerPrefs'te düz sayı olarak durur ve kolayca değiştirilebilir. Bu değerler
// her yazılışta bir imzayla birlikte saklanır; oyun açılırken imza tutmuyorsa
// kayıt "dışarıdan değiştirilmiş" diye işaretlenir.
//
// Ceza yok: hiçbir ilerleme silinmez (yanlış alarm oyuncuya zarar vermesin),
// yalnızca liderlik tablolarına skor gönderilmez. Editörde denetlenmez
// (testler ve hata ayıklama menüsü değerleri doğrudan yazar).
public static class SaveGuard
{
    // Basit gizli tuz: amaç, kayıt düzenleyicisiyle sayıyı değiştirmeyi
    // zahmetli kılmak (kararlı bir saldırgana karşı koruma değil).
    private const string Salt = "ps-7f3a-91c2-save";

    static readonly string[] Keys =
    {
        GameKeys.TotalGold,
        GameKeys.HighScore,
        GameKeys.StatBestLevel,
        GameKeys.AscensionUnlocked,
    };

    public static bool Tampered => PlayerPrefs.GetInt(GameKeys.SaveTampered, 0) == 1;

    public static string Compute()
    {
        System.Text.StringBuilder text = new System.Text.StringBuilder(Salt);

        foreach (string key in Keys)
            text.Append('|').Append(key).Append('=').Append(PlayerPrefs.GetInt(key, 0));

        return Hash(text.ToString());
    }

    // FNV-1a 64 bit
    public static string Hash(string text)
    {
        ulong hash = 14695981039346656037UL;

        foreach (char c in text)
        {
            hash ^= c;
            hash *= 1099511628211UL;
        }

        return hash.ToString("x16");
    }

    // Korunan değerlerden biri yazıldıktan sonra çağrılır.
    public static void Sign()
    {
        PlayerPrefs.SetString(GameKeys.SaveSignature, Compute());
    }

    // true = imza tutuyor (ya da ilk kez imzalandı)
    public static bool Verify()
    {
        string stored = PlayerPrefs.GetString(GameKeys.SaveSignature, string.Empty);

        // Eski sürümden gelen ya da sıfırlanan kayıt: imzasız, şimdi imzalanır
        if (string.IsNullOrEmpty(stored))
        {
            Sign();
            PlayerPrefs.Save();
            return true;
        }

        if (stored == Compute())
            return true;

        PlayerPrefs.SetInt(GameKeys.SaveTampered, 1);
        Sign();
        PlayerPrefs.Save();
        GameLog.Log("SaveGuard: kayıt dışarıdan değiştirilmiş, liderlik tablosu gönderimi kapandı.");
        return false;
    }

#if !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CheckOnStart() => Verify();
#endif
}
