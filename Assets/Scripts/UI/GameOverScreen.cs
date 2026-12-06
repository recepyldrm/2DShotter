using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Oyun sonu ekranının yerleşimi. Sahnedeki panelde yazılar dar kutularda ve
// dağınıktı, YENİDEN BAŞLA butonu çok küçüktü, ana menüye dönüş yoktu.
// GameManager.GameOver her açılışta çağırır; her şey sağdaki oyun özetinin
// solunda kalan alanın ortasında tek sütuna dizilir:
//   başlık, skor, en iyi, kazanılan altın, reklam butonları, YENİDEN BAŞLA, ANA MENÜ.
public static class GameOverScreen
{
    // Sağdaki oyun özeti paneli (450 genişlik + 25 kenar) kadar sola kayık sütun
    public const float ColumnX = -(450f + 25f) / 2f;

    const float AdButtonsY = -85f;

    public static Vector2 AdButtonsPosition => new Vector2(ColumnX, AdButtonsY);

    public static void Apply(GameObject panel, TextMeshProUGUI score, TextMeshProUGUI best, TextMeshProUGUI earnedGold, bool timeUp)
    {
        if (panel == null)
            return;

        UITheme theme = UITheme.Load();

        // Sahnedeki panel yarı saydam beyazdı (oyun soluk griye bürünüyordu) ve
        // yazılar siyahtı: duraklat menüsü gibi koyu perde, açık renkli yazılar
        Image background = panel.GetComponent<Image>();
        if (background != null)
        {
            background.sprite = null;
            background.color = new Color(0f, 0f, 0f, 0.72f);
        }

        // Başlık
        TextMeshProUGUI title = FindText(panel.transform, "GameOverText");
        if (title != null)
        {
            Place(title.rectTransform, 300f, new Vector2(900f, 140f));
            Style(title, 110f);
            title.color = theme.mainRedHover;

            if (timeUp)
                title.text = Loc.Pick("SÜRE DOLDU", "TIME'S UP");
        }

        // Skor, en iyi, altın
        if (score != null)
        {
            Place(score.rectTransform, 175f, new Vector2(800f, 90f));
            Style(score, 72f);
            score.color = theme.mainWhite;
        }

        if (best != null)
        {
            Place(best.rectTransform, 105f, new Vector2(800f, 55f));
            Style(best, 40f);
            best.color = theme.greyLight;
        }

        if (earnedGold != null)
        {
            Place(earnedGold.rectTransform, 55f, new Vector2(800f, 50f));
            Style(earnedGold, 36f);
            earnedGold.color = new Color(1f, 0.82f, 0.3f, 1f);
        }

        // YENİDEN BAŞLA: büyük, temaya uygun
        Transform restart = panel.transform.Find("RestartButton");
        if (restart != null)
        {
            RectTransform rect = (RectTransform)restart;
            Place(rect, -245f, new Vector2(460f, 105f));

            Button button = restart.GetComponent<Button>();
            Image image = restart.GetComponent<Image>();
            if (button != null && image != null)
                theme.ApplyButton(button, image, true);

            TextMeshProUGUI label = restart.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.alignment = TextAlignmentOptions.Center;
                label.margin = new Vector4(16f, 0f, 16f, 0f);
                label.fontSize = 44f;
                UIBuilder.Fit(label);
            }
        }

        // ANA MENÜ (bir kez oluşturulur)
        if (panel.transform.Find("MainMenuButton") == null)
        {
            Button menu = UIBuilder.CreateButton(theme, panel.transform, "MainMenuButton", Loc.Pick("ANA MENÜ", "MAIN MENU"), false, out _);
            Place((RectTransform)menu.transform, -365f, new Vector2(460f, 90f));
            menu.onClick.AddListener(() =>
            {
                UIBuilder.PlayClick();
                TimeScaleController.ResetAll();
                SceneManager.LoadScene(GameKeys.MainMenuScene);
            });
        }
    }

    static TextMeshProUGUI FindText(Transform root, string name)
    {
        Transform found = root.Find(name);
        return found != null ? found.GetComponent<TextMeshProUGUI>() : null;
    }

    // Sütunda, ekran ortasına göre y yüksekliğinde
    static void Place(RectTransform rect, float y, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(ColumnX, y);
        rect.sizeDelta = size;
    }

    static void Style(TextMeshProUGUI text, float size)
    {
        text.alignment = TextAlignmentOptions.Center;
        // Sahneden kalan iç boşluklar yazıyı küçültüp sola kaydırıyordu
        text.margin = Vector4.zero;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.fontSize = size;
        text.enableAutoSizing = false;
        UIBuilder.Fit(text, 0.45f);
    }
}
