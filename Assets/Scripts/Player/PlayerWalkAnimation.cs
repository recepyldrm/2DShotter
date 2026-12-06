using System.Collections.Generic;
using UnityEngine;

// Oyuncu yerinden kıpırdamaz (dünya ona doğru akar) ama yürüyerek ateş ediyormuş
// gibi görünür. Belden aşağısı hep yürüme şeridinden gelir (bacaklar adım
// atar); belden yukarısı duruma göre değişir:
//   nişan + her atışta geri tepme (ateş şeridi),
//   el bombası atarken kolunu kaldırma (bomba şeridi),
//   vurulunca kolunu yüzüne kaldırma (hasar şeridi).
// Ölünce tüm vücut yere yığılır (oyun sonu ekranında zaman durduğu için
// gerçek zamanla oynar); canlanınca yürümeye döner.
// Kareler eski görselin boyuna, ayak hizasına ve gövde konumuna oturtulur;
// silah (ve namlu noktası) nişan karesindeki namlunun ucuna kaydırılır.
// PlayerHealth ekler.
public class PlayerWalkAnimation : MonoBehaviour
{
    public static PlayerWalkAnimation Current { get; private set; }

    private static Texture2D cachedSheet;
    private static PlayerLook cachedLook;

    private SpriteRenderer body;
    private PlayerHealth health;
    private WeaponController weapon;
    private PlayerLook look;

    // [satır][sütun]: satırlar sırayla ateş, bomba, hasar (yürüme sütunlarıyla), ölüm
    private Sprite[][] frames;
    private int shotStart, shotCount;
    private int grenadeStart, grenadeCount;
    private int hurtStart, hurtCount;
    private int deadStart, deadCount;

    private float fps;
    private float time;

    private float shotTimer = -1f;
    private float grenadeTimer = -1f;
    private float grenadeFrameTime = 0.08f;
    private float hurtTimer = -1f;
    private float lastHurt = -10f;
    private float deadTimer = -1f;

    private Vector2 grenadeHandLocal;

    // Bombanın elden çıktığı nokta (dünya)
    public Vector3 GrenadeHand => transform.TransformPoint(grenadeHandLocal);

    void Awake()
    {
        Current = this;
        Grenade.Windup += OnGrenadeWindup;
    }

    void Start()
    {
        body = GetComponent<SpriteRenderer>();
        health = GetComponent<PlayerHealth>();
        look = PlayerLook.I;

        if (body == null || body.sprite == null || look == null || look.walkSheet == null)
        {
            enabled = false;
            return;
        }

        int walkCount = Mathf.Max(1, look.frameCount);
        Texture2D sheet = BuildSheet(look, out shotCount, out grenadeCount, out hurtCount, out deadCount);
        int cell = look.walkSheet.height;
        Bounds old = body.sprite.bounds;

        float pixelsPerUnit = look.figureHeight / Mathf.Max(0.01f, old.size.y);

        // Ayaklar eski görselin tabanına, gövde eski gövdenin yerine
        float bodyX = old.min.x + 0.2f;
        Vector2 pivotPixels = new Vector2(look.bodyCenterX - bodyX * pixelsPerUnit, -old.min.y * pixelsPerUnit);
        Vector2 pivot = new Vector2(pivotPixels.x / cell, pivotPixels.y / cell);

        shotStart = 0;
        grenadeStart = shotStart + shotCount;
        hurtStart = grenadeStart + grenadeCount;
        deadStart = hurtStart + hurtCount;

        frames = new Sprite[deadStart + (deadCount > 0 ? 1 : 0)][];
        for (int row = 0; row < frames.Length; row++)
        {
            int columns = row == deadStart ? deadCount : walkCount;
            frames[row] = new Sprite[columns];

            for (int column = 0; column < columns; column++)
            {
                frames[row][column] = Sprite.Create(sheet, new Rect(column * cell, row * cell, cell, cell), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
                frames[row][column].name = "Player_" + row + "_" + column;
            }
        }

        MoveWeapon((look.muzzle - pivotPixels) / pixelsPerUnit);
        grenadeHandLocal = (look.grenadeHand - pivotPixels) / pixelsPerUnit;

        if (health != null)
            health.Damaged += OnDamaged;

        fps = look.framesPerSecond;
        body.sprite = frames[0][0];
    }

    void OnDestroy()
    {
        Grenade.Windup -= OnGrenadeWindup;

        if (weapon != null)
            weapon.Fired -= OnFired;

        if (health != null)
            health.Damaged -= OnDamaged;

        if (Current == this)
            Current = null;
    }

    // Atışta geri tepme kareleri baştan oynar (nişan karesinden sonrakiler)
    void OnFired()
    {
        if (shotCount > 1)
            shotTimer = 0f;
    }

    void OnGrenadeWindup(float duration)
    {
        if (grenadeCount <= 0)
            return;

        grenadeTimer = 0f;
        grenadeFrameTime = duration / grenadeCount;
    }

    void OnDamaged()
    {
        if (hurtCount <= 0 || Time.time - lastHurt < look.hurtCooldown)
            return;

        lastHurt = Time.time;
        hurtTimer = 0f;
    }

    void Update()
    {
        if (frames == null)
            return;

        if (health != null && health.IsDead)
        {
            UpdateDeath();
            return;
        }

        deadTimer = -1f;

        // Zaman durunca (duraklat, kart seçimi) adım ve kol hareketleri de durur
        float dt = Time.deltaTime;
        time += dt * fps;

        int row = shotStart;

        if (Step(ref hurtTimer, dt, look.hurtFrameTime, hurtCount, out int hurt))
        {
            row = hurtStart + hurt;
        }
        else if (Step(ref grenadeTimer, dt, grenadeFrameTime, grenadeCount, out int grenade))
        {
            row = grenadeStart + grenade;
        }
        else if (Step(ref shotTimer, dt, look.shotFrameTime, shotCount - 1, out int recoil))
        {
            row = shotStart + 1 + recoil;
        }

        Sprite[] frameRow = frames[row];
        body.sprite = frameRow[(int)time % frameRow.Length];
    }

    // Bir kez oynayan kol hareketi: sıradaki kare (bittiyse false)
    static bool Step(ref float timer, float dt, float frameTime, int count, out int index)
    {
        index = 0;

        if (timer < 0f || count <= 0)
            return false;

        timer += dt;
        index = (int)(timer / Mathf.Max(0.01f, frameTime));

        if (index < count)
            return true;

        timer = -1f;
        return false;
    }

    void UpdateDeath()
    {
        if (deadCount <= 0)
            return;

        if (deadTimer < 0f)
            deadTimer = 0f;

        deadTimer += Time.unscaledDeltaTime;
        int index = Mathf.Min(deadCount - 1, (int)(deadTimer / Mathf.Max(0.01f, look.deadFrameTime)));
        body.sprite = frames[deadStart][index];

        shotTimer = grenadeTimer = hurtTimer = -1f;
    }

    // Silahı, namlu noktası nişan karesindeki namlunun ucuna gelecek kadar kaydırır.
    void MoveWeapon(Vector2 muzzleLocal)
    {
        weapon = GetComponentInChildren<WeaponController>();

        if (weapon == null || weapon.firePoint == null || weapon.transform == transform)
            return;

        Vector2 current = transform.InverseTransformPoint(weapon.firePoint.position);
        weapon.transform.localPosition += (Vector3)(muzzleLocal - current);
        weapon.Fired += OnFired;
    }

    // ==================================
    // KARELERİ HAZIRLAMA
    // ==================================

    // Satırlar: ateş (ya da yalnız yürüme), bomba, hasar karelerinin gövdesi +
    // her sütunda yürüme karesinin bacakları; en üstte ölüm kareleri (tüm vücut).
    // Tek renge boyanır (saydamlık korunur), görselin kendi namlu alevi, dumanı
    // ve fişek dumanı (gövdeye bağlı olmayan parçalar) atılır.
    static Texture2D BuildSheet(PlayerLook look, out int shotRows, out int grenadeRows, out int hurtRows, out int deadFrames)
    {
        int cell = look.walkSheet.height;
        shotRows = Usable(look.shotSheet, cell) ? Mathf.Max(1, look.shotFrameCount) : 1;
        grenadeRows = Usable(look.grenadeSheet, cell) ? look.grenadeFrameCount : 0;
        hurtRows = Usable(look.hurtSheet, cell) ? look.hurtFrameCount : 0;
        deadFrames = Usable(look.deadSheet, cell) ? look.deadFrameCount : 0;

        if (cachedSheet != null && cachedLook == look)
            return cachedSheet;

        int walkCount = Mathf.Max(1, look.frameCount);
        Sheet walk = new Sheet(look.walkSheet);
        Sheet shot = Usable(look.shotSheet, cell) ? new Sheet(look.shotSheet) : null;

        List<(Sheet sheet, int frame)> uppers = new List<(Sheet, int)>();

        for (int i = 0; i < shotRows; i++)
            uppers.Add((shot, i));

        if (grenadeRows > 0)
        {
            Sheet grenade = new Sheet(look.grenadeSheet);
            for (int i = 0; i < grenadeRows; i++)
                uppers.Add((grenade, i));
        }

        if (hurtRows > 0)
        {
            Sheet hurt = new Sheet(look.hurtSheet);
            for (int i = 0; i < hurtRows; i++)
                uppers.Add((hurt, i));
        }

        int rows = uppers.Count + (deadFrames > 0 ? 1 : 0);
        int width = Mathf.Max(walkCount, deadFrames) * cell;
        int height = rows * cell;
        int waist = Mathf.Clamp(look.waistY, 0, cell - 1);

        bool[] mask = new bool[cell * cell];
        Color32[] result = new Color32[width * height];
        Color32 tint = look.silhouette;

        for (int row = 0; row < uppers.Count; row++)
        {
            Sheet upper = uppers[row].sheet;
            int frame = uppers[row].frame;

            for (int w = 0; w < walkCount; w++)
            {
                // Bacaklar gövdenin altına otursun: kalça hizası farkı kadar kaydır
                int shift = upper != null ? upper.HipCenter(frame, waist) - walk.HipCenter(w, waist) : 0;

                for (int y = 0; y < cell; y++)
                {
                    for (int x = 0; x < cell; x++)
                    {
                        mask[y * cell + x] = upper == null || y <= waist
                            ? walk.Opaque(w, x - shift, y)
                            : upper.Opaque(frame, x, y);
                    }
                }

                KeepLargestPart(mask, cell);
                Paint(result, width, w * cell, row * cell, mask, cell, tint);
            }
        }

        if (deadFrames > 0)
        {
            Sheet dead = new Sheet(look.deadSheet);

            for (int d = 0; d < deadFrames; d++)
            {
                for (int y = 0; y < cell; y++)
                    for (int x = 0; x < cell; x++)
                        mask[y * cell + x] = dead.Opaque(d, x, y);

                KeepLargestPart(mask, cell);
                Paint(result, width, d * cell, uppers.Count * cell, mask, cell, tint);
            }
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "PlayerFrames"
        };
        texture.SetPixels32(result);
        texture.Apply(false, true);

        cachedSheet = texture;
        cachedLook = look;
        return texture;
    }

    static bool Usable(Texture2D sheet, int cell) => sheet != null && sheet.height == cell;

    static void Paint(Color32[] result, int width, int left, int bottom, bool[] mask, int cell, Color32 tint)
    {
        for (int y = 0; y < cell; y++)
        {
            for (int x = 0; x < cell; x++)
            {
                if (mask[y * cell + x])
                    result[(bottom + y) * width + left + x] = tint;
            }
        }
    }

    // Bir şeridin pikselleri (kaynak okunabilir olmak zorunda değil: GPU'dan kopyalanır)
    private class Sheet
    {
        private readonly Color32[] pixels;
        private readonly int width;
        private readonly int cell;

        public Sheet(Texture2D texture)
        {
            width = texture.width;
            cell = texture.height;

            RenderTexture rt = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(texture, rt);
            RenderTexture.active = rt;

            Texture2D copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            pixels = copy.GetPixels32();
            Object.Destroy(copy);
        }

        public bool Opaque(int frame, int x, int y)
        {
            if (x < 0 || x >= cell || y < 0 || y >= cell)
                return false;

            int sx = frame * cell + x;
            return sx < width && pixels[y * width + sx].a >= 128;
        }

        // Belin hemen altındaki birkaç satırda gövdenin yatay ortası (silah
        // hariç: karenin ortasından sağa uzanan kısım sayılmaz)
        public int HipCenter(int frame, int waist)
        {
            long sum = 0;
            int count = 0;

            for (int y = Mathf.Max(0, waist - 4); y <= waist; y++)
            {
                for (int x = 0; x < 72; x++)
                {
                    if (Opaque(frame, x, y))
                    {
                        sum += x;
                        count++;
                    }
                }
            }

            return count > 0 ? Mathf.RoundToInt(sum / (float)count) : 0;
        }
    }

    // Sadece en büyük bitişik parçayı (karakteri) bırakır
    static void KeepLargestPart(bool[] mask, int size)
    {
        int[] label = new int[mask.Length];
        int bestLabel = 0;
        int bestSize = 0;
        int next = 0;
        Stack<int> stack = new Stack<int>();

        for (int start = 0; start < mask.Length; start++)
        {
            if (!mask[start] || label[start] != 0)
                continue;

            next++;
            int partSize = 0;
            label[start] = next;
            stack.Push(start);

            while (stack.Count > 0)
            {
                int index = stack.Pop();
                partSize++;
                int x = index % size;
                int y = index / size;

                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;

                        if (nx < 0 || ny < 0 || nx >= size || ny >= size)
                            continue;

                        int neighbour = ny * size + nx;
                        if (mask[neighbour] && label[neighbour] == 0)
                        {
                            label[neighbour] = next;
                            stack.Push(neighbour);
                        }
                    }
                }
            }

            if (partSize > bestSize)
            {
                bestSize = partSize;
                bestLabel = next;
            }
        }

        for (int i = 0; i < mask.Length; i++)
            mask[i] = mask[i] && label[i] == bestLabel;
    }
}
