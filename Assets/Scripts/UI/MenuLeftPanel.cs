using UnityEngine;
using UnityEngine.UI;

// Ana menünün sol altındaki üç butonu (PROFİL, OYUN MODLARI, GÜNLÜK MEYDAN OKUMA)
// tek bir grup gibi gösteren yarı saydam zemin ve üstünde ince kırmızı çizgi.
// Butonların canvas'larının (145-146) arkasında durur.
public class MenuLeftPanel : MonoBehaviour
{
    void Start()
    {
        UITheme theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "MenuLeftCanvas", 144);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        RectTransform panel = UIBuilder.CreateRect("LeftGroup", safeRoot);
        UIBuilder.Place(panel, new Vector2(0f, 0f), new Vector2(22f, 22f), new Vector2(476f, 351f));

        Image background = panel.gameObject.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.45f);
        background.raycastTarget = false;

        RectTransform accent = UIBuilder.CreateRect("Accent", panel);
        accent.anchorMin = new Vector2(0f, 1f);
        accent.anchorMax = new Vector2(1f, 1f);
        accent.pivot = new Vector2(0.5f, 1f);
        accent.offsetMin = new Vector2(0f, -4f);
        accent.offsetMax = Vector2.zero;

        Image line = accent.gameObject.AddComponent<Image>();
        line.color = theme.mainRed;
        line.raycastTarget = false;

        UIMotion.SlideIn(panel, new Vector2(-520f, 0f), 0f);
    }
}
