using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// SİLAH DENEMESİ: silahlar ekranında alınmamış bir silah 30 saniye hedef mankenlerle
// denenir. Normal düşman ve olay çıkmaz, oyuncu hasar almaz, mankenler ölmez (canı
// bitince dolar). Hiçbir şey kayda geçmez: altın, skor, oyun sayısı, görev, devam kaydı yok.
// Süre bitince (ya da BİTİR ile) ana menüye ve silahlar ekranına dönülür.
public static class WeaponTrial
{
    public const float Seconds = 30f;
    public const int DummyCount = 3;

    public static bool Active { get; private set; }
    public static string WeaponId { get; private set; }

    // Ana menüye dönünce silahlar ekranı yeniden açılsın
    private static bool returnToWeapons;

    public static WeaponCatalog.Weapon Weapon => Active ? WeaponCatalog.Find(WeaponId) : null;

    public static bool CanTry(WeaponCatalog.Weapon weapon) => weapon != null && !WeaponCatalog.IsOwned(weapon);

    public static void Begin(WeaponCatalog.Weapon weapon)
    {
        if (!CanTry(weapon))
            return;

        DailyChallenge.End();
        GameModes.End();
        Active = true;
        WeaponId = weapon.id;
        returnToWeapons = true;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        TimeScaleController.ResetAll();
        SceneManager.LoadScene(GameKeys.FirstLevelScene);
    }

    public static void Finish()
    {
        TimeScaleController.ResetAll();
        SceneManager.LoadScene(GameKeys.MainMenuScene);
    }

    // Silahlar ekranı açılırken bir kez sorar
    public static bool ConsumeReturn()
    {
        bool value = returnToWeapons;
        returnToWeapons = false;
        return value;
    }

    // Ana menüye nasıl dönülürse dönülsün (BİTİR, duraklat menüsü) deneme kapanır
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != GameKeys.MainMenuScene)
            return;

        Stop();
    }

    public static void Stop()
    {
        if (Active)
            PlayerHealth.GodMode = false;

        Active = false;
        WeaponId = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Testler
    public static void ResetForTests()
    {
        Stop();
        returnToWeapons = false;
    }

    // GameManager.Start: deneme sahnesini kurar
    public static void Setup()
    {
        if (!Active)
            return;

        new GameObject("WeaponTrial").AddComponent<WeaponTrialController>();
    }

    // Saniyede hasar
    public static int DamagePerSecond(long totalDamage, float seconds) =>
        seconds <= 0.5f ? 0 : Mathf.RoundToInt(totalDamage / seconds);
}

public class WeaponTrialController : MonoBehaviour
{
    private UITheme theme;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI infoText;
    private float elapsed;
    private bool finished;

    void Start()
    {
        theme = UITheme.Load();
        PlayerHealth.GodMode = true;

        // Normal düşman çıkışı durur
        EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();

        if (spawner != null)
        {
            spawner.StopAllCoroutines();
            spawner.enabled = false;
            SpawnDummies(spawner);
        }

        BuildUI();
    }

    void OnDestroy()
    {
        PlayerHealth.GodMode = false;
    }

    void SpawnDummies(EnemySpawner spawner)
    {
        EnemySpawnData data = null;

        foreach (EnemySpawnData candidate in spawner.enemyPrefabs)
        {
            if (candidate == null || candidate.prefab == null)
                continue;

            EnemyType type = candidate.prefab.GetComponent<EnemyType>();

            if (type != null && type.IsBomber())
                continue;

            data = candidate;
            break;
        }

        if (data == null)
            return;

        Camera cam = Camera.main;
        float right = cam != null ? cam.transform.position.x + cam.orthographicSize * cam.aspect : spawner.transform.position.x;
        float y = spawner.transform.position.y;

        // Ekranın sağ yarısına yayılmış mankenler
        for (int i = 0; i < WeaponTrial.DummyCount; i++)
        {
            Vector3 position = new Vector3(right - 2f - i * 2.6f, y, 0f);
            GameObject dummy = Instantiate(data.prefab, position, Quaternion.identity);
            dummy.name = "TrialDummy_" + i;

            EnemyMovement movement = dummy.GetComponent<EnemyMovement>();
            if (movement != null)
                movement.enabled = false;

            Rigidbody2D body = dummy.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.bodyType = RigidbodyType2D.Kinematic;
            }

            EnemyHealth health = dummy.GetComponent<EnemyHealth>();
            if (health != null)
                health.trainingDummy = true;
        }
    }

    void BuildUI()
    {
        Transform canvas = UIBuilder.CreateCanvas(transform, "TrialCanvas", 470);
        RectTransform safeRoot = UIBuilder.CreateSafeRoot(canvas);

        WeaponCatalog.Weapon weapon = WeaponTrial.Weapon;

        titleText = UIBuilder.CreateText(theme, safeRoot, string.Empty, 40f, TextAlignmentOptions.Center, new Color(1f, 0.82f, 0.3f));
        titleText.raycastTarget = false;
        titleText.richText = true;
        UIBuilder.Place(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1100f, 56f));
        titleText.text = Loc.Pick("SİLAH DENEMESİ", "WEAPON TRIAL") + ":  " + (weapon != null ? Loc.T(weapon.title) : string.Empty);

        infoText = UIBuilder.CreateText(theme, safeRoot, string.Empty, 30f, TextAlignmentOptions.Center, theme.mainWhite);
        infoText.raycastTarget = false;
        infoText.richText = true;
        UIBuilder.Place(infoText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(1100f, 46f));

        Button finish = UIBuilder.CreateButton(theme, safeRoot, "TrialFinish", Loc.Pick("BİTİR", "FINISH"), true, out TextMeshProUGUI finishLabel);
        UIBuilder.Place((RectTransform)finish.transform, new Vector2(0.5f, 1f), new Vector2(0f, -275f), new Vector2(220f, 70f));
        finishLabel.fontSize = 30f;
        finish.onClick.AddListener(() =>
        {
            UIBuilder.PlayClick();
            End();
        });
    }

    void Update()
    {
        if (finished)
            return;

        elapsed += Time.deltaTime;
        float left = Mathf.Max(0f, WeaponTrial.Seconds - elapsed);
        int dps = WeaponTrial.DamagePerSecond(RunStats.TotalDamage, elapsed);

        infoText.text = Mathf.CeilToInt(left) + Loc.Pick(" sn", "s") + "   " +
                        UIBuilder.ColorTag(theme.greyLight, Loc.Pick("Saniyede hasar: ", "Damage per second: ")) + dps;

        if (left <= 0f)
            End();
    }

    void End()
    {
        if (finished)
            return;

        finished = true;
        WeaponTrial.Finish();
    }
}
