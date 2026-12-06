using System.Collections.Generic;
using UnityEngine;

// Oyuncu yerinden kıpırdamaz (dünya ona doğru akar) ama yürüyerek ateş ediyormuş
// gibi görünür: belden aşağısı yürüme şeridinden, yukarısı ateş şeridinden
// alınıp birleştirilir. Bacaklar sürekli adım atar; gövde nişan pozunda durur
// ve her atışta geri tepme kareleri oynar. Kareler eski görselin boyuna, ayak
// hizasına ve gövde konumuna oturtulur; silah (ve namlu noktası) nişan
// karesindeki namlunun ucuna kaydırılır ki mermiler namludan çıksın.
// PlayerHealth ekler.
public class PlayerWalkAnimation : MonoBehaviour
{
    private static Texture2D cachedSheet;
    private static PlayerLook cachedLook;

    private SpriteRenderer body;
    private PlayerHealth health;
    private WeaponController weapon;

    // [ateş karesi][yürüme karesi]
    private Sprite[][] frames;
    private float fps;
    private float time;

    private float shotFrameTime;
    private float shotTimer = -1f;

    void Start()
    {
        body = GetComponent<SpriteRenderer>();
        health = GetComponent<PlayerHealth>();
        PlayerLook look = PlayerLook.I;

        if (body == null || body.sprite == null || look == null || look.walkSheet == null)
        {
            enabled = false;
            return;
        }

        int walkCount = Mathf.Max(1, look.frameCount);
        int shotCount = look.shotSheet != null ? Mathf.Max(1, look.shotFrameCount) : 1;

        Texture2D sheet = BuildSheet(look);
        int cell = sheet.width / walkCount;
        Bounds old = body.sprite.bounds;

        float pixelsPerUnit = look.figureHeight / Mathf.Max(0.01f, old.size.y);

        // Ayaklar eski görselin tabanına, gövde eski gövdenin yerine
        float bodyX = old.min.x + 0.2f;
        Vector2 pivotPixels = new Vector2(look.bodyCenterX - bodyX * pixelsPerUnit, -old.min.y * pixelsPerUnit);
        Vector2 pivot = new Vector2(pivotPixels.x / cell, pivotPixels.y / cell);

        frames = new Sprite[shotCount][];
        for (int s = 0; s < shotCount; s++)
        {
            frames[s] = new Sprite[walkCount];
            for (int w = 0; w < walkCount; w++)
            {
                frames[s][w] = Sprite.Create(sheet, new Rect(w * cell, s * cell, cell, cell), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
                frames[s][w].name = "Player_" + s + "_" + w;
            }
        }

        MoveWeapon((look.muzzle - pivotPixels) / pixelsPerUnit);

        fps = look.framesPerSecond;
        shotFrameTime = Mathf.Max(0.01f, look.shotFrameTime);
        body.sprite = frames[0][0];
    }

    void OnDestroy()
    {
        if (weapon != null)
            weapon.Fired -= OnFired;
    }

    // Atışta geri tepme kareleri baştan oynar (nişan karesinden sonrakiler)
    void OnFired()
    {
        if (frames != null && frames.Length > 1)
            shotTimer = 0f;
    }

    void Update()
    {
        if (frames == null || (health != null && health.IsDead))
            return;

        // Zaman durunca (duraklat, kart seçimi) adım ve geri tepme de durur
        time += Time.deltaTime * fps;

        int shot = 0;
        if (shotTimer >= 0f)
        {
            shotTimer += Time.deltaTime;
            int step = 1 + (int)(shotTimer / shotFrameTime);

            if (step < frames.Length)
                shot = step;
            else
                shotTimer = -1f;
        }

        Sprite[] row = frames[shot];
        body.sprite = row[(int)time % row.Length];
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

    // Satır s, sütun w: ateş karesi s'nin gövdesi + yürüme karesi w'nin bacakları.
    // Tek renge boyanır (saydamlık korunur), görselin kendi namlu alevi ve dumanı
    // (gövdeye bağlı olmayan parçalar) atılır: oyunun kendi namlu ateşi var.
    static Texture2D BuildSheet(PlayerLook look)
    {
        if (cachedSheet != null && cachedLook == look)
            return cachedSheet;

        int walkCount = Mathf.Max(1, look.frameCount);
        int cell = look.walkSheet.height;
        Color32[] walk = ReadPixels(look.walkSheet);
        int walkWidth = look.walkSheet.width;

        bool hasShot = look.shotSheet != null && look.shotSheet.height == cell;
        int shotCount = hasShot ? Mathf.Max(1, look.shotFrameCount) : 1;
        Color32[] shot = hasShot ? ReadPixels(look.shotSheet) : null;
        int shotWidth = hasShot ? look.shotSheet.width : 0;

        int waist = Mathf.Clamp(look.waistY, 0, cell - 1);
        int width = walkCount * cell;
        int height = shotCount * cell;
        bool[] mask = new bool[cell * cell];
        Color32[] result = new Color32[width * height];
        Color32 tint = look.silhouette;
        Color32 clear = new Color32(0, 0, 0, 0);

        for (int s = 0; s < shotCount; s++)
        {
            for (int w = 0; w < walkCount; w++)
            {
                // Bacaklar gövdenin altına otursun: kalça hizası farkı kadar kaydır
                int shift = hasShot ? HipCenter(shot, shotWidth, s * cell, waist) - HipCenter(walk, walkWidth, w * cell, waist) : 0;

                for (int y = 0; y < cell; y++)
                {
                    for (int x = 0; x < cell; x++)
                    {
                        bool opaque;

                        if (!hasShot || y <= waist)
                        {
                            int sx = x - shift;
                            opaque = sx >= 0 && sx < cell && walk[y * walkWidth + w * cell + sx].a >= 128;
                        }
                        else
                        {
                            opaque = shot[y * shotWidth + s * cell + x].a >= 128;
                        }

                        mask[y * cell + x] = opaque;
                    }
                }

                KeepLargestPart(mask, cell);

                for (int y = 0; y < cell; y++)
                {
                    for (int x = 0; x < cell; x++)
                        result[(s * cell + y) * width + w * cell + x] = mask[y * cell + x] ? tint : clear;
                }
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

    // Kaynak okunabilir olmak zorunda değil: GPU'dan kopyalanır.
    static Color32[] ReadPixels(Texture2D sheet)
    {
        RenderTexture rt = RenderTexture.GetTemporary(sheet.width, sheet.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        RenderTexture previous = RenderTexture.active;
        Graphics.Blit(sheet, rt);
        RenderTexture.active = rt;

        Texture2D copy = new Texture2D(sheet.width, sheet.height, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(0, 0, sheet.width, sheet.height), 0, 0);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);

        Color32[] pixels = copy.GetPixels32();
        Destroy(copy);
        return pixels;
    }

    // Belin hemen altındaki birkaç satırda gövdenin yatay ortası (silah hariç:
    // karenin ortasından sağa uzanan kısım sayılmaz)
    static int HipCenter(Color32[] pixels, int sheetWidth, int cellX, int waist)
    {
        long sum = 0;
        int count = 0;

        for (int y = Mathf.Max(0, waist - 4); y <= waist; y++)
        {
            for (int x = 0; x < 72; x++)
            {
                if (pixels[y * sheetWidth + cellX + x].a >= 128)
                {
                    sum += x;
                    count++;
                }
            }
        }

        return count > 0 ? Mathf.RoundToInt(sum / (float)count) : 0;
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
