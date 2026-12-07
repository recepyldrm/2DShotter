using UnityEditor;
using UnityEngine;

// Tools > Kart Denge Raporu: otomatik yetenek kartlarının hesaplanan DPS tablosunu
// Console'a yazar (bkz. CardBalance). Çok güçlü / zayıf kartı görmek için.
public static class CardBalanceReport
{
    [MenuItem("Tools/Kart Denge Raporu")]
    static void Print()
    {
        Debug.Log("KART DENGE RAPORU\n" + CardBalance.Report());
    }
}
