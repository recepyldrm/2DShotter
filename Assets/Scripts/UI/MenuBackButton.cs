using TMPro;
using UnityEngine;

// Ana menüde Android geri tuşu: açık pencere varsa onu kapatır; yoksa ilk
// basışta "çıkmak için tekrar bas" yazar, QuitWindow saniye içinde ikinci
// basışta oyundan çıkar. Reklam oynarken tuş yok sayılır. MainMenuBootstrap ekler.
public class MenuBackButton : MonoBehaviour
{
    public const float QuitWindow = 2f;

    private float quitArmedUntil = -1f;
    private GameObject hint;

    void Update()
    {
        if (hint != null && hint.activeSelf && Time.unscaledTime >= quitArmedUntil)
            hint.SetActive(false);

        if (PauseManager.BackPressed())
            OnBack(Time.unscaledTime);
    }

    // Döner: oyundan çıkılması gerekiyorsa true
    public bool OnBack(float now)
    {
        if (AdsManager.IsShowing)
            return false;

        if (ExclusiveWindow.CloseTop())
            return false;

        if (now < quitArmedUntil)
        {
            GameLog.Log("Geri tuşuyla oyundan çıkılıyor...");
            Application.Quit();
            return true;
        }

        quitArmedUntil = now + QuitWindow;
        ShowHint();
        return false;
    }

    void ShowHint()
    {
        if (hint == null)
        {
            UITheme theme = UITheme.Load();
            Transform canvas = UIBuilder.CreateCanvas(transform, "BackHintCanvas", 600);

            RectTransform box = UIBuilder.CreateRect("BackHint", canvas);
            UIBuilder.Place(box, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(720f, 90f));
            UnityEngine.UI.Image background = box.gameObject.AddComponent<UnityEngine.UI.Image>();
            background.color = new Color(0f, 0f, 0f, 0.8f);
            background.raycastTarget = false;

            TextMeshProUGUI text = UIBuilder.CreateText(theme, box, Loc.Pick("Çıkmak için tekrar bas", "Press again to quit"), 40f,
                TextAlignmentOptions.Center, theme.mainWhite);
            UIBuilder.Stretch(text.rectTransform);

            hint = canvas.gameObject;
        }

        hint.SetActive(true);
    }
}
