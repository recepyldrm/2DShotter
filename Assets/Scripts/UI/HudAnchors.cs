using UnityEngine;

// Sahnede elle yerleştirilmiş göstergeler (can çubuğu, seviye, öldürme / altın
// sayacı...) 1920x1080'e göre ortaya bağlı ya da ekrana esnetilmişti: başka
// ekran oranlarında kayıyor ya da uzuyorlardı. Oyun açılınca her biri,
// 1920x1080'deki yeri ve boyutu aynen kalacak şekilde en yakın köşeye / kenara
// bağlanır. Ekranın yarısından büyük paneller (duraklatma, oyun sonu) dokunulmaz.
public static class HudAnchors
{
    // "SafeArea" kapsayıcılarının içine iner, oradaki göstergeleri sabitler
    public static void PinChildren(RectTransform root, Vector2 reference)
    {
        foreach (Transform child in root)
        {
            if (!(child is RectTransform rect))
                continue;

            if (child.name == "SafeArea")
                PinChildren(rect, reference);
            else
                Pin(rect, reference);
        }
    }

    // Döner: sabitlendiyse true
    public static bool Pin(RectTransform rect, Vector2 reference)
    {
        // Referans boyuttaki dikdörtgeni (ebeveynin sol alt köşesine göre)
        Vector2 min = Vector2.Scale(rect.anchorMin, reference) + rect.offsetMin;
        Vector2 max = Vector2.Scale(rect.anchorMax, reference) + rect.offsetMax;
        Vector2 size = max - min;

        if (size.x <= 0f || size.y <= 0f || size.x > reference.x * 0.5f || size.y > reference.y * 0.5f)
            return false;

        Vector2 center = (min + max) * 0.5f;
        Vector2 anchor = new Vector2(Side(center.x, reference.x), Side(center.y, reference.y));

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = min + Vector2.Scale(rect.pivot, size) - Vector2.Scale(anchor, reference);
        return true;
    }

    static float Side(float position, float length) =>
        position < length / 3f ? 0f : position > length * 2f / 3f ? 1f : 0.5f;
}
