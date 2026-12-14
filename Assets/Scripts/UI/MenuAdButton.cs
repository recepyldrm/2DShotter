using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ana menünün sağ sütununun en altındaki "ÜCRETSİZ ALTIN" butonu:
// reklam izleyen günde MenuAdReward.DailyLimit kez altın alır.
// Liderlik butonu görünürse onun altına kayar. MainMenuBootstrap ekler.
public class MenuAdButton : MonoBehaviour
{
    private UITheme theme;
    private Button button;
    private RectTransform buttonRect;
    private TextMeshProUGUI label;
    private RectTransform badge;
    private string lastReward;
    private float rewardShownUntil;
    private int currentSlot = -1;

    void Start()
    {
        theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "MenuAdCanvas", 141);
        // Kayarak giriş hedef konumu yakaladığı için yuva baştan doğru seçilir
        currentSlot = Slot;
        button = UIBuilder.CreateMenuButton(theme, canvas, "ÜCRETSİZ ALTIN", currentSlot, out badge);
        buttonRect = (RectTransform)button.transform;
        label = button.GetComponentInChildren<TextMeshProUGUI>();
        label.lineSpacing = -14f;
        button.onClick.AddListener(OnClicked);

        Refresh();
    }

    static int Slot => Leaderboards.IsAvailable ? UIBuilder.MenuSlotLeaderboard + 1 : UIBuilder.MenuSlotLeaderboard;

    void Update()
    {
        PlaceInColumn();

        if (lastReward != null && Time.unscaledTime >= rewardShownUntil)
        {
            lastReward = null;
            Refresh();
        }

        // Reklam hazır olunca (yükleme bitince) buton açılsın
        bool interactable = MenuAdReward.CanClaim && AdsManager.IsRewardedReady(AdPlacement.Gold);
        if (button.interactable != interactable)
            Refresh();
    }

    // Liderlik butonu görünürse altına geçer (boşluk kalmasın)
    void PlaceInColumn()
    {
        int slot = Slot;

        if (slot == currentSlot)
            return;

        currentSlot = slot;
        buttonRect.anchoredPosition = new Vector2(buttonRect.anchoredPosition.x, -UIBuilder.MenuButtonTop - slot * UIBuilder.MenuButtonSpacing);
    }

    void Refresh()
    {
        bool can = MenuAdReward.CanClaim;
        bool ready = AdsManager.IsRewardedReady(AdPlacement.Gold);

        button.interactable = can && ready;
        theme.ApplyButton(button, (Image)button.targetGraphic, true);
        badge.gameObject.SetActive(can && ready);

        string gold = ColorUtility.ToHtmlStringRGB(new Color(1f, 0.82f, 0.3f, 1f));
        string grey = ColorUtility.ToHtmlStringRGB(theme.greyLight);

        string sub;
        if (lastReward != null)
            sub = "<color=#" + gold + ">" + lastReward + "</color>";
        else if (!can)
            sub = "<color=#" + grey + ">" + Loc.Pick("yarın tekrar gel", "come back tomorrow") + "</color>";
        else
            sub = "<color=#" + grey + ">" + Loc.Pick("reklam izle", "watch ad") + " · " +
                  MenuAdReward.RemainingToday + "/" + MenuAdReward.DailyLimit + "</color>";

        label.text = "+" + MenuAdReward.Gold + " " + Loc.Pick("ALTIN", "GOLD") +
                     "\n<size=55%>" + sub + "</size>";
        label.color = button.interactable || lastReward != null ? theme.mainWhite : theme.greyLight;
    }

    void OnClicked()
    {
        if (!MenuAdReward.CanClaim || !AdsManager.IsRewardedReady(AdPlacement.Gold))
            return;

        UIBuilder.PlayClick();
        int amount = MenuAdReward.Gold;

        AdsManager.ShowRewarded(AdPlacement.Gold, "+" + amount + " " + Loc.Pick("ALTIN", "GOLD"), rewarded =>
        {
            GameAnalytics.AdWatched("main_menu_gold", rewarded);

            if (rewarded)
            {
                int gold = MenuAdReward.Claim();

                if (gold > 0)
                {
                    lastReward = "+" + gold + " " + Loc.Pick("ALTIN ALINDI!", "GOLD CLAIMED!");
                    rewardShownUntil = Time.unscaledTime + 2.5f;

                    if (AudioManager.Instance != null)
                        AudioManager.Instance.PlayReward();
                }
            }

            if (this != null)
                Refresh();
        });
    }
}
