using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ana menünün sol altındaki PROFİL butonu ve penceresi. Üç sekme:
// PROFİL (hesap seviyesi ve kariyer istatistikleri), PİLOTLAR (seçim),
// CODEX (karşılaşılan düşmanlar, bosslar ve silah evrimleri).
public class ProfileUI : MonoBehaviour
{
    private enum Tab
    {
        Profile,
        Pilots,
        Codex,
        Cards
    }

    private UITheme theme;
    private GameObject panel;
    private TextMeshProUGUI buttonText;
    private RectTransform badge;
    private Button profileTab;
    private Button pilotsTab;
    private Button codexTab;
    private Button cardsTab;
    private RectTransform content;
    private ScrollRect scroll;
    private Tab current = Tab.Profile;

    void Start()
    {
        theme = UITheme.Load();

        Transform canvas = UIBuilder.CreateCanvas(transform, "ProfileCanvas", 146);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        // Oyun modları butonunun üstünde
        Button open = UIBuilder.CreateButton(theme, safeRoot, "ProfileButton", string.Empty, false, out buttonText);
        UIBuilder.Place((RectTransform)open.transform, new Vector2(0f, 0f), new Vector2(40f, 260f), new Vector2(440f, 95f));
        UIMotion.SlideIn((RectTransform)open.transform, new Vector2(-520f, 0f), 0.05f);
        open.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            Show(Tab.Profile);
        });

        badge = UIBuilder.CreateBadge(theme, (RectTransform)open.transform);

        BuildPanel(canvas);
        RefreshButton();

        CareerStats.OnChanged += RefreshButton;
    }

    void OnDestroy()
    {
        CareerStats.OnChanged -= RefreshButton;
    }

    void RefreshButton()
    {
        if (buttonText != null)
        {
            buttonText.text = Loc.Pick("PROFİL", "PROFILE") + "  ·  " + Loc.Pick("SV. ", "LV. ") + AccountLevel.Current;
        }

        // Açılmış ama hiç seçilmemiş yeni pilot varsa rozet
        if (badge != null)
        {
            badge.gameObject.SetActive(HasUnseenPilot());
        }
    }

    static bool HasUnseenPilot()
    {
        int seenLevel = PlayerPrefs.GetInt(GameKeys.PilotsSeenLevel, 1);

        foreach (Pilots.Pilot pilot in Pilots.All)
        {
            if (Pilots.IsUnlocked(pilot) && pilot.unlockLevel > seenLevel)
                return true;
        }

        return false;
    }

    void Show(Tab tab)
    {
        panel.SetActive(true);
        SelectTab(tab);
    }

    void Close()
    {
        UIBuilder.PlayClick();
        panel.SetActive(false);
    }

    void SelectTab(Tab tab)
    {
        current = tab;

        theme.ApplyButton(profileTab, (Image)profileTab.targetGraphic, tab == Tab.Profile);
        theme.ApplyButton(pilotsTab, (Image)pilotsTab.targetGraphic, tab == Tab.Pilots);
        theme.ApplyButton(codexTab, (Image)codexTab.targetGraphic, tab == Tab.Codex);
        theme.ApplyButton(cardsTab, (Image)cardsTab.targetGraphic, tab == Tab.Cards);

        if (tab == Tab.Pilots)
        {
            PlayerPrefs.SetInt(GameKeys.PilotsSeenLevel, AccountLevel.Current);
            PlayerPrefs.Save();
            RefreshButton();
        }

        Rebuild();
    }

    // ==================================
    // İÇERİK
    // ==================================

    void Rebuild()
    {
        // Önce ayır: Destroy kare sonunda çalışır, eski satırlar yerleşimi bozmasın.
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Transform child = content.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }

        switch (current)
        {
            case Tab.Profile: BuildProfile(); break;
            case Tab.Pilots: BuildPilots(); break;
            case Tab.Cards: BuildCards(); break;
            default: BuildCodex(); break;
        }

        scroll.verticalNormalizedPosition = 1f;
    }

    string Accent(string text) => UIBuilder.ColorTag(theme.mainRedHover, text);

    string Dim(string text) => UIBuilder.ColorTag(theme.greyLight, text);

    static void Line(StringBuilder text, string label, string value)
    {
        text.Append(label).Append("<pos=62%>").Append(value).Append('\n');
    }

    static string Duration(int totalSeconds)
    {
        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;

        return hours > 0
            ? hours + Loc.Pick(" sa ", "h ") + minutes + Loc.Pick(" dk", "m")
            : minutes + ":" + seconds.ToString("00");
    }

    void BuildProfile()
    {
        // Hesap seviyesi kartı
        int level = AccountLevel.Current;
        AccountLevel.Progress(out int into, out int needed);

        // Kart yukarıdan aşağı bantlar: başlık + TP | çubuk | sonraki ödül | ipucu
        const float cardHeight = 256f;
        RectTransform card = CreateRow(cardHeight);

        TextMeshProUGUI header = CreateRowText(card,
            Loc.Pick("HESAP SEVİYESİ ", "ACCOUNT LEVEL ") + Accent(level.ToString()),
            40f, TextAlignmentOptions.MidlineLeft);
        SetTopBand(header.rectTransform, UITheme.NoticeInsetTop, 54f, 0.6f);

        TextMeshProUGUI xp = CreateRowText(card,
            Dim(needed > 0 ? into + " / " + needed + Loc.Pick(" TP", " XP") : Loc.Pick("En yüksek seviye!", "Max level!")),
            28f, TextAlignmentOptions.MidlineRight);
        SetTopBand(xp.rectTransform, UITheme.NoticeInsetTop, 54f, 0.4f, true);

        RectTransform bar = UIBuilder.CreateProgressBar(theme, card, out RectTransform fill);
        SetTopBand(bar, UITheme.NoticeInsetTop + 62f, 22f, 1f);
        fill.anchorMax = new Vector2(needed > 0 ? (float)into / needed : 1f, 1f);

        StringBuilder next = new StringBuilder();

        if (needed > 0)
        {
            next.Append(Loc.Pick("Sonraki seviye: ", "Next level: ")).Append(Accent("+" + AccountLevel.GoldRewardFor(level + 1) + " " + Loc.T("ALTIN")));
        }

        Pilots.Pilot nextPilot = Pilots.NextLocked;

        if (nextPilot != null)
        {
            next.Append("   ").Append(Dim(Loc.Pick("Sv. ", "Lv. ") + nextPilot.unlockLevel + ": ")).Append(nextPilot.Title);
        }

        TextMeshProUGUI footer = CreateRowText(card, next.ToString(), 28f, TextAlignmentOptions.MidlineLeft);
        SetTopBand(footer.rectTransform, UITheme.NoticeInsetTop + 94f, 42f, 1f);

        TextMeshProUGUI hint = CreateRowText(card,
            Dim(Loc.Pick("Her oyun hesap tecrübesi kazandırır: öldürme, seviye ve boss.", "Every run earns account XP: kills, levels and bosses.")),
            24f, TextAlignmentOptions.MidlineLeft);
        SetTopBand(hint.rectTransform, UITheme.NoticeInsetTop + 140f, cardHeight - UITheme.NoticeInsetTop - 140f - UITheme.NoticeInsetBottom, 1f);

        BuildTitleRows();

        // Kariyer istatistikleri
        StringBuilder stats = new StringBuilder();
        stats.Append(Accent(Loc.Pick("KARİYER", "CAREER"))).Append("\n\n");
        Line(stats, Loc.Pick("Oynanan oyun", "Runs played"), PlayerProgress.TotalRuns.ToString());
        Line(stats, Loc.Pick("Toplam süre", "Total play time"), Duration(CareerStats.Get(CareerStats.PlaySeconds)));
        Line(stats, Loc.Pick("En uzun oyun", "Longest run"), Duration(CareerStats.Get(CareerStats.LongestRunSeconds)));
        Line(stats, Loc.Pick("En iyi seviye", "Best level"), PlayerProgress.BestLevel.ToString());
        Line(stats, Loc.Pick("En iyi skor", "Best score"), PlayerProgress.BestScore.ToString());
        Line(stats, Loc.Pick("Öldürülen düşman", "Enemies killed"), PlayerProgress.TotalKills.ToString());
        Line(stats, Loc.Pick("Yenilen boss", "Bosses defeated"), PlayerProgress.TotalBossKills.ToString());
        Line(stats, Loc.Pick("Öldürülen elit", "Elites killed"), CareerStats.Get(CareerStats.ElitesKilled).ToString());
        Line(stats, Loc.Pick("Kazanılan altın", "Gold earned"), PlayerProgress.TotalGoldEarned.ToString());
        Line(stats, Loc.Pick("Açılan sandık", "Chests opened"), CareerStats.Get(CareerStats.ChestsOpened).ToString());
        Line(stats, Loc.Pick("Toplanan eşya", "Pickups collected"), CareerStats.Get(CareerStats.PickupsCollected).ToString());
        Line(stats, Loc.Pick("Silah evrimi", "Weapon evolutions"), CareerStats.Get(CareerStats.EvolutionsMade).ToString());
        Line(stats, Loc.Pick("En iyi kombo", "Best combo"), "x" + CareerStats.Get(CareerStats.BestCombo));

        // Oyuncu gücü ve buna göre düşmanlar
        if (PlayerPower.Active)
        {
            Line(stats, Loc.Pick("Saldırı gücü", "Offense power"), "x" + PlayerPower.Offense.ToString("0.00") +
                Dim(Loc.Pick("  düşman canı x", "  enemy health x") + PlayerPower.EnemyHealthMultiplier.ToString("0.00")));
            Line(stats, Loc.Pick("Savunma gücü", "Defense power"), "x" + PlayerPower.Defense.ToString("0.00") +
                Dim(Loc.Pick("  düşman hasarı x", "  enemy damage x") + PlayerPower.EnemyDamageMultiplier.ToString("0.00")));
            Line(stats, Loc.Pick("Düşman sıklığı", "Enemy spawn rate"), "x" + PlayerPower.SpawnRateMultiplier.ToString("0.00"));
        }
        Line(stats, Loc.Pick("Codex", "Codex"), Codex.DiscoveredCount + " / " + Codex.All.Count);

        string weaponId = CareerStats.TopWithPrefix(CareerStats.WeaponRunsPrefix, out int weaponRuns);
        WeaponCatalog.Weapon weapon = weaponId != null ? WeaponCatalog.Find(weaponId) : null;
        if (weapon != null)
            Line(stats, Loc.Pick("Favori silah", "Favourite weapon"), Loc.T(weapon.title) + Dim("  (" + weaponRuns + ")"));

        string pilotId = CareerStats.TopWithPrefix(CareerStats.PilotRunsPrefix, out int pilotRuns);
        Pilots.Pilot pilot = pilotId != null ? Pilots.Find(pilotId) : null;
        if (pilot != null)
            Line(stats, Loc.Pick("Favori pilot", "Favourite pilot"), pilot.Title + Dim("  (" + pilotRuns + ")"));

        AddTextRow(stats.ToString(), 32f);

        // Mod rekorları
        StringBuilder modes = new StringBuilder();
        modes.Append(Accent(Loc.Pick("OYUN MODLARI", "GAME MODES"))).Append("\n\n");

        foreach (GameModes.Mode mode in GameModes.Playable)
        {
            if (!GameModes.IsUnlocked(mode))
            {
                Line(modes, GameModes.Title(mode), Dim(Loc.Pick("Kilitli", "Locked")));
                continue;
            }

            string extra;

            switch (mode)
            {
                case GameModes.Mode.TimeAttack:
                    extra = Loc.Pick("sv. ", "lv. ") + CareerStats.Get(CareerStats.TimeAttackBestLevel);
                    break;
                case GameModes.Mode.Horde:
                    extra = Duration(CareerStats.Get(CareerStats.HordeBestSeconds));
                    break;
                case GameModes.Mode.BossRush:
                    extra = CareerStats.Get(CareerStats.BossRushBestBosses) + Loc.Pick(" boss", " bosses");
                    break;
                default:
                    extra = Loc.Pick("sv. ", "lv. ") + CareerStats.Get(CareerStats.HardcoreBestLevel);
                    break;
            }

            Line(modes, GameModes.Title(mode), GameModes.Best(mode) + Dim("  ·  " + extra));
        }

        AddTextRow(modes.ToString(), 32f);
    }

    void BuildPilots()
    {
        AddTextRow(Dim(Loc.Pick(
            "Pilotlar hesap seviyesiyle açılır. Bir pilotla oynadıkça ustalığı artar ve küçük bir hasar bonusu kazanır; ustalık " + Pilots.SpecMastery + "'de iki uzmanlıktan birini seçersin. Her " + PilotTalents.RunsPerPoint + " oyunda bir YETENEK PUANI kazanır, SALDIRI / SAVUNMA / DESTEK dallarına harcarsın. Seçimler bir sonraki oyunda geçerli olur (meydan okumalar hariç).",
            "Pilots unlock with account level. Playing a pilot raises its mastery for a small damage bonus; at mastery " + Pilots.SpecMastery + " you pick one of two specialties. Every " + PilotTalents.RunsPerPoint + " runs earns a TALENT POINT to spend on ATTACK / DEFENSE / SUPPORT. Choices apply from the next run (except challenges).")), 26f);

        Pilots.Pilot selected = Pilots.Selected;

        foreach (Pilots.Pilot pilot in Pilots.All)
        {
            bool unlocked = Pilots.IsUnlocked(pilot);
            bool isSelected = pilot == selected;

            RectTransform row = CreateRow(160f);

            TextMeshProUGUI text = CreateRowText(row,
                (isSelected ? Accent(pilot.Title) : pilot.Title) + "  <size=60%>" + MasteryLabel(pilot) + "</size>" +
                "\n<size=70%>" + Dim(pilot.Description) + "</size>",
                38f, TextAlignmentOptions.MidlineLeft);
            text.rectTransform.offsetMax = new Vector2(-(UITheme.NoticeInsetX + 280f + 30f), -UITheme.NoticeInsetTop);

            Button button = UIBuilder.CreateButton(theme, row, "SelectPilot", string.Empty, !isSelected && unlocked, out TextMeshProUGUI label);
            UIBuilder.Place((RectTransform)button.transform, new Vector2(1f, 0.5f), new Vector2(-UITheme.NoticeInsetX, (UITheme.NoticeInsetBottom - UITheme.NoticeInsetTop) / 2f), new Vector2(280f, 84f));

            if (!unlocked)
            {
                label.text = Loc.Pick("SV. ", "LV. ") + pilot.unlockLevel;
                button.interactable = false;
            }
            else if (isSelected)
            {
                label.text = Loc.Pick("SEÇİLİ", "SELECTED");
                button.interactable = false;
            }
            else
            {
                label.text = Loc.Pick("SEÇ", "SELECT");
                Pilots.Pilot target = pilot;
                button.onClick.AddListener(() =>
                {
                    UIBuilder.PlayClick();
                    Pilots.Select(target);
                    Rebuild();
                });
            }

            if (unlocked && pilot.specs.Length > 0)
                BuildSpecRow(pilot);

            if (unlocked)
                BuildTalentRows(pilot);
        }
    }

    // Yetenek ağacı: üç dal, her dokunuşta sıradaki düğüm açılır; puanlar sıfırlanabilir
    void BuildTalentRows(Pilots.Pilot pilot)
    {
        int points = PilotTalents.Points(pilot);
        int spent = PilotTalents.Spent(pilot);
        int available = PilotTalents.Available(pilot);

        if (points == 0 && spent == 0)
        {
            AddTextRow(Dim(Loc.Pick("   YETENEKLER: bu pilotla her " + PilotTalents.RunsPerPoint + " oyunda 1 yetenek puanı kazanırsın.",
                                    "   TALENTS: earn 1 talent point every " + PilotTalents.RunsPerPoint + " runs with this pilot.")), 24f, false);
            return;
        }

        RectTransform header = CreateRow(70f, false);
        TextMeshProUGUI info = CreateRowText(header,
            Loc.Pick("   YETENEK PUANI: ", "   TALENT POINTS: ") + (available > 0 ? Accent(available + Loc.Pick(" boş", " free")) : Dim("0" + Loc.Pick(" boş", " free"))) +
            Dim("  ·  " + spent + "/" + points + Loc.Pick(" kullanıldı", " used") +
                (points < PilotTalents.MaxPoints ? Loc.Pick("  (her " + PilotTalents.RunsPerPoint + " oyunda 1)", "  (1 per " + PilotTalents.RunsPerPoint + " runs)") : string.Empty)),
            26f, TextAlignmentOptions.MidlineLeft);
        info.rectTransform.offsetMax = new Vector2(-260f, 0f);

        if (spent > 0)
        {
            Button reset = UIBuilder.CreateButton(theme, header, "ResetTalents", Loc.Pick("SIFIRLA", "RESET"), false, out TextMeshProUGUI resetLabel);
            UIBuilder.Place((RectTransform)reset.transform, new Vector2(1f, 0.5f), new Vector2(-150f, 0f), new Vector2(220f, 58f));
            resetLabel.fontSizeMax = 24f;
            reset.onClick.AddListener(() =>
            {
                UIBuilder.PlayClick();
                PilotTalents.ResetAll(pilot);
                Rebuild();
            });
        }

        RectTransform row = CreateRow(130f, false);

        for (int i = 0; i < PilotTalents.BranchCount; i++)
        {
            PilotTalents.Branch branch = (PilotTalents.Branch)i;
            int rank = PilotTalents.Rank(pilot, branch);
            bool canLearn = PilotTalents.CanLearn(pilot, branch);

            Button button = UIBuilder.CreateButton(theme, row, "Talent" + i, string.Empty, canLearn, out TextMeshProUGUI label);
            RectTransform rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(i / 3f, 0f);
            rect.anchorMax = new Vector2((i + 1) / 3f, 1f);
            rect.offsetMin = new Vector2(i == 0 ? 40f : 8f, 8f);
            rect.offsetMax = new Vector2(i == 2 ? -40f : -8f, -8f);

            string next = rank < PilotTalents.Depth
                ? (canLearn ? Loc.Pick("AL: ", "LEARN: ") : Loc.Pick("Sıradaki: ", "Next: ")) + PilotTalents.NodeText(branch, rank)
                : Loc.Pick("TAMAMLANDI", "COMPLETE");

            label.text = (rank > 0 ? Accent(PilotTalents.BranchTitle(branch)) : PilotTalents.BranchTitle(branch)) +
                         "  " + rank + "/" + PilotTalents.Depth + "\n<size=62%>" + Dim(next) + "</size>";
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 28f;
            button.interactable = canLearn;

            button.onClick.AddListener(() =>
            {
                if (PilotTalents.Learn(pilot, branch))
                {
                    UIBuilder.PlayClick();
                    Haptics.Light();
                }

                Rebuild();
            });
        }
    }

    // Uzmanlık satırı: ustalık yetince iki seçenekten biri (istenince değiştirilir)
    void BuildSpecRow(Pilots.Pilot pilot)
    {
        if (!Pilots.SpecUnlocked(pilot))
        {
            AddTextRow(Dim(Loc.Pick("   UZMANLIK: ustalık " + Pilots.SpecMastery + "'de açılır (" + pilot.specs[0].Title + " / " + pilot.specs[1].Title + ")",
                                    "   SPECIALTY: unlocks at mastery " + Pilots.SpecMastery + " (" + pilot.specs[0].Title + " / " + pilot.specs[1].Title + ")")), 24f, false);
            return;
        }

        int current = Pilots.SpecIndex(pilot);
        RectTransform row = CreateRow(130f, false);

        for (int i = 0; i < pilot.specs.Length && i < 2; i++)
        {
            Pilots.Spec spec = pilot.specs[i];
            bool chosen = i == current;

            Button button = UIBuilder.CreateButton(theme, row, "Spec" + i, string.Empty, !chosen, out TextMeshProUGUI label);
            RectTransform rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(i * 0.5f, 0f);
            rect.anchorMax = new Vector2(i * 0.5f + 0.5f, 1f);
            rect.offsetMin = new Vector2(i == 0 ? 40f : 10f, 8f);
            rect.offsetMax = new Vector2(i == 0 ? -10f : -40f, -8f);

            label.text = (chosen ? Accent(spec.Title) + Loc.Pick("  (SEÇİLİ)", "  (ACTIVE)") : spec.Title) + "\n<size=65%>" + Dim(spec.Description) + "</size>";
            label.enableAutoSizing = true;
            label.fontSizeMin = 16f;
            label.fontSizeMax = 30f;
            button.interactable = !chosen;

            int index = i;
            button.onClick.AddListener(() =>
            {
                UIBuilder.PlayClick();
                Pilots.SelectSpec(pilot, index);
                Rebuild();
            });
        }
    }

    void BuildCodex()
    {
        AddTextRow(
            Loc.Pick("Keşfedilen: ", "Discovered: ") + Accent(Codex.DiscoveredCount + " / " + Codex.All.Count) + "\n<size=75%>" +
            Dim(Loc.Pick("Bir kayıt ilk öldürmede (evrimlerde ilk yapılışta, bölümlerde ilk ulaşınca) açılır.", "An entry unlocks on the first kill (evolutions: when first made, stages: when first reached).")) + "</size>",
            32f);

        Codex.Category? lastCategory = null;

        foreach (Codex.Entry entry in Codex.All)
        {
            if (lastCategory != entry.category)
            {
                lastCategory = entry.category;
                AddTextRow(Accent(CategoryName(entry.category)), 34f, false);
            }

            bool discovered = Codex.IsDiscovered(entry.id);
            StringBuilder text = new StringBuilder();

            if (discovered)
            {
                text.Append(entry.Title);

                if (entry.category != Codex.Category.Evolution && entry.category != Codex.Category.Stage)
                {
                    text.Append("<size=70%>").Append(Dim("   " + Loc.Pick("Öldürülen: ", "Killed: ") + Codex.Kills(entry.id))).Append("</size>");
                }

                text.Append("\n<size=70%>").Append(Dim(entry.Description)).Append("</size>");
            }
            else
            {
                text.Append(Dim("???")).Append("\n<size=70%>");

                // Evrim tarifleri gizli değil: oyuncu neyi hedefleyeceğini bilsin.
                WeaponEvolutions.Evolution evolution = FindEvolution(entry.id);
                text.Append(Dim(evolution != null
                    ? Loc.Pick("Tarif: ", "Recipe: ") + WeaponEvolutions.Recipe(evolution, WeaponEvolutions.PrimaryMaxLevel(evolution.primary))
                    : entry.category == Codex.Category.Stage
                        ? Loc.Pick("Henüz ulaşılmadı.", "Not reached yet.")
                        : Loc.Pick("Henüz karşılaşılmadı.", "Not encountered yet.")));
                text.Append("</size>");
            }

            AddTextRow(text.ToString(), 34f);
        }
    }

    // "USTALIK ★★☆☆  12/15" (yıldız yerine piksel fonta uygun dolu/boş kare)
    string MasteryLabel(Pilots.Pilot pilot)
    {
        int level = Pilots.MasteryLevel(pilot);
        int max = Pilots.MaxMastery;

        string pips = UIBuilder.ColorTag(theme.mainRedHover, new string('■', level)) +
                      UIBuilder.ColorTag(theme.greyLight, new string('□', Mathf.Max(0, max - level)));

        int next = Pilots.NextMasteryRuns(pilot);
        string progress = next > 0
            ? "  " + Pilots.RunsWith(pilot) + "/" + next
            : "  " + Loc.Pick("TAM", "MAX");

        string bonus = level > 0
            ? "  +" + Mathf.RoundToInt(Pilots.MasteryDamageBonus(pilot) * 100f) + Loc.Pick("% hasar", "% dmg")
            : string.Empty;

        return Dim(Loc.Pick("USTALIK ", "MASTERY ")) + pips + Dim(progress + bonus);
    }

    // Kart ustalığı etiketi: "USTALIK II (40/100)"
    string MasteryTag(UpgradeCardData.UpgradeType type)
    {
        if (!CardMastery.Applies(type))
            return string.Empty;

        int level = CardMastery.Level(type);
        int next = CardMastery.NextThreshold(type);
        string progress = next > 0 ? " (" + CardCatalog.Picked(type) + "/" + next + ")" : string.Empty;

        if (level <= 0)
            return Dim("  ·  " + Loc.Pick("ustalık", "mastery") + progress);

        return "  ·  " + UIBuilder.ColorTag(CardMastery.MasteryColor, CardMastery.LevelName(level)) + Dim(progress);
    }

    // Kart koleksiyonu: oyunda görülen ve seçilen kartlar
    void BuildCards()
    {
        IReadOnlyList<UpgradeCardData.UpgradeType> all = CardCatalog.Collectible;

        // En çok seçilen kart
        UpgradeCardData.UpgradeType favourite = all[0];
        int favouritePicks = 0;

        foreach (UpgradeCardData.UpgradeType type in all)
        {
            int picks = CardCatalog.Picked(type);
            if (picks > favouritePicks)
            {
                favourite = type;
                favouritePicks = picks;
            }
        }

        AddTextRow(
            Loc.Pick("Keşfedilen kartlar: ", "Cards discovered: ") + Accent(CardCatalog.DiscoveredCount + " / " + all.Count) +
            (favouritePicks > 0 ? "\n<size=75%>" + Dim(Loc.Pick("En çok seçilen: ", "Most picked: ")) + CardCatalog.Name(favourite) + Dim("  (" + favouritePicks + ")") + "</size>" : string.Empty) +
            "\n<size=70%>" + Dim(Loc.Pick("Kart, seviye atlarken ilk kez karşına çıkınca açılır. Silah evrimleri CODEX sekmesinde.",
                                          "A card unlocks the first time it is offered on level up. Weapon evolutions are in the CODEX tab.")) + "</size>",
            32f);

        foreach (UpgradeCardData.UpgradeType type in all)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder();

            if (CardCatalog.IsDiscovered(type))
            {
                text.Append(CardCatalog.Name(type))
                    .Append("<size=65%>")
                    .Append(Dim("   " + Loc.Pick("görüldü ", "seen ") + CardCatalog.Seen(type) +
                                "  ·  " + Loc.Pick("seçildi ", "picked ") + CardCatalog.Picked(type)))
                    .Append(MasteryTag(type))
                    .Append("</size>\n<size=70%>")
                    .Append(Dim(CardCatalog.Summary(type)))
                    .Append("</size>");
            }
            else
            {
                text.Append(Dim("???")).Append("\n<size=70%>")
                    .Append(Dim(Loc.Pick("Henüz karşılaşılmadı.", "Not encountered yet.")))
                    .Append("</size>");
            }

            AddTextRow(text.ToString(), 32f);
        }
    }

    static WeaponEvolutions.Evolution FindEvolution(string codexId)
    {
        foreach (WeaponEvolutions.Evolution evolution in WeaponEvolutions.All)
        {
            if (evolution.CodexId == codexId)
                return evolution;
        }

        foreach (WeaponEvolutions.Evolution fusion in WeaponEvolutions.Fusions)
        {
            if (fusion.CodexId == codexId)
                return fusion;
        }

        return null;
    }

    static string CategoryName(Codex.Category category)
    {
        switch (category)
        {
            case Codex.Category.Enemy: return Loc.Pick("DÜŞMANLAR", "ENEMIES");
            case Codex.Category.Special: return Loc.Pick("ÖZEL DÜŞMANLAR", "SPECIAL ENEMIES");
            case Codex.Category.Boss: return Loc.Pick("BOSSLAR", "BOSSES");
            case Codex.Category.Stage: return Loc.Pick("BÖLÜMLER", "STAGES");
            default: return Loc.Pick("SİLAH EVRİMLERİ", "WEAPON EVOLUTIONS");
        }
    }

    // ==================================
    // SATIR YARDIMCILARI
    // ==================================

    // Kartın üstünden fromTop kadar aşağıda, height yüksekliğinde bant.
    // widthPart: genişliğin ne kadarı (soldan; alignRight ise sağdan).
    static void SetTopBand(RectTransform rect, float fromTop, float height, float widthPart, bool alignRight = false)
    {
        float inset = UITheme.NoticeInsetX;

        rect.anchorMin = new Vector2(alignRight ? 1f - widthPart : 0f, 1f);
        rect.anchorMax = new Vector2(alignRight ? 1f : widthPart, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(alignRight ? 0f : inset, -fromTop - height);
        rect.offsetMax = new Vector2(alignRight || widthPart >= 1f ? -inset : 0f, -fromTop);
    }

    RectTransform CreateRow(float height, bool background = true)
    {
        RectTransform row = UIBuilder.CreateRect("Row", content);

        if (background)
        {
            theme.ApplyNotice(row.gameObject.AddComponent<Image>());
        }

        LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;
        return row;
    }

    TextMeshProUGUI CreateRowText(RectTransform row, string text, float size, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI tmp = UIBuilder.CreateText(theme, row, string.Empty, size, alignment, theme.mainWhite);
        UIBuilder.Stretch(tmp.rectTransform);
        // Satırın kırmızı iç çerçevesinin içinde
        tmp.rectTransform.offsetMin = new Vector2(UITheme.NoticeInsetX, UITheme.NoticeInsetBottom);
        tmp.rectTransform.offsetMax = new Vector2(-UITheme.NoticeInsetX, -UITheme.NoticeInsetTop);
        tmp.text = text;
        return tmp;
    }

    // Yüksekliği metne göre büyüyen tek metinli satır
    // UNVAN: seçili unvan + DEĞİŞTİR, altında bütün unvanlar ve nasıl açıldıkları
    void BuildTitleRows()
    {
        List<PlayerTitles.Title> unlocked = PlayerTitles.Unlocked();
        RectTransform row = CreateRow(150f);

        TextMeshProUGUI text = CreateRowText(row,
            Loc.Pick("UNVAN  ", "TITLE  ") + Accent(PlayerTitles.Selected.Name) +
            "\n<size=70%>" + Dim(Loc.Pick("Açılan: ", "Unlocked: ") + unlocked.Count + " / " + PlayerTitles.All.Length +
            Loc.Pick("   ·   yapı kartında ve paylaşımda görünür", "   ·   shown on build card and shares")) + "</size>",
            38f, TextAlignmentOptions.MidlineLeft);
        text.rectTransform.offsetMax = new Vector2(-(UITheme.NoticeInsetX + 280f + 30f), -UITheme.NoticeInsetTop);

        bool canChange = unlocked.Count > 1;
        Button button = UIBuilder.CreateButton(theme, row, "ChangeTitle", Loc.Pick("DEĞİŞTİR", "CHANGE"), canChange, out TextMeshProUGUI label);
        UIBuilder.Place((RectTransform)button.transform, new Vector2(1f, 0.5f), new Vector2(-UITheme.NoticeInsetX, (UITheme.NoticeInsetBottom - UITheme.NoticeInsetTop) / 2f), new Vector2(280f, 84f));
        button.interactable = canChange;
        button.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            PlayerTitles.SelectNext();
            Rebuild();
        });

        StringBuilder list = new StringBuilder();

        foreach (PlayerTitles.Title title in PlayerTitles.All)
        {
            if (title == PlayerTitles.Rookie)
                continue;

            list.Append(title.IsUnlocked ? Accent(title.Name) : Dim(title.Name))
                .Append("<pos=45%>").Append(Dim(title.Goal)).Append('\n');
        }

        AddTextRow("<size=80%>" + list.ToString().TrimEnd('\n') + "</size>", 30f);
    }

    void AddTextRow(string text, float size, bool background = true)
    {
        RectTransform row = UIBuilder.CreateRect("Row", content);

        if (background)
        {
            theme.ApplyNotice(row.gameObject.AddComponent<Image>());
        }

        VerticalLayoutGroup layout = row.gameObject.AddComponent<VerticalLayoutGroup>();
        // Arka planlı satırda yazı kırmızı iç çerçevenin içinde kalır
        int inset = (int)UITheme.NoticeInsetX;
        layout.padding = background
            ? new RectOffset(inset, inset, (int)UITheme.NoticeInsetTop + 6, (int)UITheme.NoticeInsetBottom + 6)
            : new RectOffset(inset, inset, 12, 4);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        TextMeshProUGUI tmp = UIBuilder.CreateText(theme, row, string.Empty, size, TextAlignmentOptions.TopLeft, theme.mainWhite);

        // Satır yüksekliği yazıya göre büyür; küçülmesine gerek yok.
        tmp.enableAutoSizing = false;
        tmp.fontSize = size;
        tmp.text = text;
    }

    // ==================================
    // PENCERE
    // ==================================

    void BuildPanel(Transform canvas)
    {
        RectTransform dim = UIBuilder.CreateDim(canvas, "ProfilePanel");
        panel = dim.gameObject;

        RectTransform window = UIBuilder.CreateWindow(
            theme,
            UIBuilder.CreateSafeRoot(dim),
            new Vector2(0.14f, 0.06f),
            new Vector2(0.86f, 0.94f)
        );

        UIBuilder.CreateWindowTitle(theme, window, Loc.Pick("PROFİL", "PROFILE"));
        UIBuilder.CreateWindowCloseButton(theme, window).onClick.AddListener(Close);

        profileTab = UIBuilder.CreateButton(theme, window, "ProfileTab", Loc.Pick("PROFİL", "PROFILE"), true, out _);
        UIBuilder.Place((RectTransform)profileTab.transform, new Vector2(0.5f, 1f), new Vector2(-405f, -195f), new Vector2(260f, 80f));
        profileTab.onClick.AddListener(() => { UIBuilder.PlayClick(); SelectTab(Tab.Profile); });

        pilotsTab = UIBuilder.CreateButton(theme, window, "PilotsTab", Loc.Pick("PİLOTLAR", "PILOTS"), false, out _);
        UIBuilder.Place((RectTransform)pilotsTab.transform, new Vector2(0.5f, 1f), new Vector2(-135f, -195f), new Vector2(260f, 80f));
        pilotsTab.onClick.AddListener(() => { UIBuilder.PlayClick(); SelectTab(Tab.Pilots); });

        codexTab = UIBuilder.CreateButton(theme, window, "CodexTab", "CODEX", false, out _);
        UIBuilder.Place((RectTransform)codexTab.transform, new Vector2(0.5f, 1f), new Vector2(135f, -195f), new Vector2(260f, 80f));
        codexTab.onClick.AddListener(() => { UIBuilder.PlayClick(); SelectTab(Tab.Codex); });

        cardsTab = UIBuilder.CreateButton(theme, window, "CardsTab", Loc.Pick("KARTLAR", "CARDS"), false, out _);
        UIBuilder.Place((RectTransform)cardsTab.transform, new Vector2(0.5f, 1f), new Vector2(405f, -195f), new Vector2(260f, 80f));
        cardsTab.onClick.AddListener(() => { UIBuilder.PlayClick(); SelectTab(Tab.Cards); });

        // Sekmelerin (195-275) altından başlar
        content = UIBuilder.CreateScrollList(window, new Vector2(60f, 40f), new Vector2(-60f, -290f));
        scroll = content.GetComponentInParent<ScrollRect>();

        panel.SetActive(false);
        ExclusiveWindow.Register(panel, Close);
    }
}
