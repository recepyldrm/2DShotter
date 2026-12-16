using System;
using UnityEngine;

// Oyun sonu PAYLAŞ: yapı kartının görüntüsü telefonun paylaşım menüsüyle gönderilir.
// Ek eklenti yok: Android 10+ görüntü galeriye (Pictures/POWER STATION) yazılır ve oradan
// paylaşılır (izin gerekmez); daha eski Android'de yalnızca metin paylaşılır.
public static class ShareService
{
    public const string GalleryFolder = "Pictures/POWER STATION";

    // En son paylaşım (testler ve editör için)
    public static string LastText { get; private set; }
    public static bool LastHadImage { get; private set; }

    public static string StoreLink => ReviewPrompt.WebUrl;

    // Paylaşım metni: skor, süre, silah ve mağaza bağlantısı
    public static string BuildText(int score, float seconds, int kills, int bosses, string weapon)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        string time = minutes + ":" + secs.ToString("00");

        string text = Loc.Pick(
            "POWER STATION'da " + time + " dayandım: " + score + " skor, " + kills + " öldürme, " + bosses + " boss! Silahım: " + weapon + ". Sen geçebilir misin?",
            "I survived " + time + " in POWER STATION: " + score + " score, " + kills + " kills, " + bosses + " bosses! Weapon: " + weapon + ". Can you beat it?");

        string title = PlayerTitles.Display;
        if (title.Length > 0)
            text = "[" + title + "] " + text;

        return text + "\n" + StoreLink;
    }

    // Görüntüyü galeriye yazar; başarılıysa içerik adresini döner (yalnızca Android 10+)
    public static string SaveToGallery(byte[] png, string fileName)
    {
        if (png == null || png.Length == 0)
            return null;

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if (SdkInt() < 29)
                return null;

            using (AndroidJavaObject activity = CurrentActivity())
            using (AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
            using (AndroidJavaClass media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            using (AndroidJavaObject collection = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
            using (AndroidJavaObject values = new AndroidJavaObject("android.content.ContentValues"))
            {
                values.Call("put", "_display_name", fileName);
                values.Call("put", "mime_type", "image/png");
                values.Call("put", "relative_path", GalleryFolder);

                AndroidJavaObject uri = resolver.Call<AndroidJavaObject>("insert", collection, values);

                if (uri == null)
                    return null;

                using (AndroidJavaObject stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                {
                    stream.Call("write", (sbyte[])(Array)png);
                    stream.Call("flush");
                    stream.Call("close");
                }

                string address = uri.Call<string>("toString");
                uri.Dispose();
                return address;
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Galeriye kaydedilemedi: " + exception.Message);
            return null;
        }
#else
        return null;
#endif
    }

    // Paylaşım menüsünü açar. png boşsa ya da galeriye yazılamazsa yalnızca metin gider.
    public static bool Share(byte[] png, string text)
    {
        LastText = text;
        LastHadImage = false;

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            string imageUri = SaveToGallery(png, "powerstation_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            LastHadImage = imageUri != null;

            using (AndroidJavaObject activity = CurrentActivity())
            using (AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
            {
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text);

                if (imageUri != null)
                {
                    using (AndroidJavaClass uriClass = new AndroidJavaClass("android.net.Uri"))
                    using (AndroidJavaObject uri = uriClass.CallStatic<AndroidJavaObject>("parse", imageUri))
                    {
                        intent.Call<AndroidJavaObject>("setType", "image/png");
                        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri);
                        intent.Call<AndroidJavaObject>("addFlags", 1); // FLAG_GRANT_READ_URI_PERMISSION
                    }
                }
                else
                {
                    intent.Call<AndroidJavaObject>("setType", "text/plain");
                }

                using (AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent"))
                using (AndroidJavaObject chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, Loc.Pick("Paylaş", "Share")))
                {
                    activity.Call("startActivity", chooser);
                }
            }

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Paylaşılamadı: " + exception.Message);
            return false;
        }
#else
        // Editörde: görüntü kayıt klasörüne yazılır, metin günlüğe
        if (png != null && png.Length > 0)
        {
            try
            {
                string folder = System.IO.Path.Combine(Application.persistentDataPath, "Screenshots");
                System.IO.Directory.CreateDirectory(folder);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, "share_last.png"), png);
                LastHadImage = true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Paylaşım görüntüsü yazılamadı: " + exception.Message);
            }
        }

        Debug.Log("PAYLAŞ: " + text);
        return true;
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static int SdkInt()
    {
        using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
            return version.GetStatic<int>("SDK_INT");
    }

    static AndroidJavaObject CurrentActivity()
    {
        using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            return player.GetStatic<AndroidJavaObject>("currentActivity");
    }
#endif
}
