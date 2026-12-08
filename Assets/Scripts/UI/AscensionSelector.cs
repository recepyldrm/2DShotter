using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ana menüde zorluk seçicinin altında zorluk kademesi seçici.
// Basınca KAPALI > 1 > 2 ... > açılmış en yüksek kademe arasında döner.
// Hiç kademe açılmadıysa kilitli görünür ve nasıl açılacağını yazar.
public class AscensionSelector : MonoBehaviour
{
    private static readonly Color AscensionColor = new Color(1f, 0.55f, 0.2f, 1f);

    private UITheme theme;
    private Button button;
    private TextMeshProUGUI buttonText;
    private TextMeshProUGUI descriptionText;

    void Start()
    {
        theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "AscensionCanvas", 140);
        RectTransform root = UIBuilder.CreateSafeRoot(canvas);

        button = UIBuilder.CreateButton(theme, root, "AscensionButton", string.Empty, false, out buttonText);
        UIBuilder.Center((RectTransform)button.transform, new Vector2(0f, -425f), new Vector2(420f, 70f));
        buttonText.fontSize = Mathf.Min(buttonText.fontSize, 34f);
        button.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            AscensionLevels.Selected = (AscensionLevels.Selected + 1) % (AscensionLevels.Unlocked + 1);
            Refresh();
        });

        descriptionText = UIBuilder.CreateText(theme, root, string.Empty, 24f, TextAlignmentOptions.Center, theme.greyLight);
        UIBuilder.Center(descriptionText.rectTransform, new Vector2(0f, -485f), new Vector2(760f, 40f));

        Refresh();
    }

    void Refresh()
    {
        int level = AscensionLevels.Selected;
        bool locked = AscensionLevels.Unlocked == 0;

        button.interactable = !locked;

        string value = locked
            ? Loc.Pick("KİLİTLİ", "LOCKED")
            : level == 0 ? Loc.Pick("KAPALI", "OFF") : level + "/" + AscensionLevels.Unlocked;

        buttonText.text = Loc.Pick("KADEME", "ASCENSION") + ": " +
                          UIBuilder.ColorTag(level > 0 ? AscensionColor : theme.mainWhite, value);
        descriptionText.text = AscensionLevels.Description(level);
    }
}
