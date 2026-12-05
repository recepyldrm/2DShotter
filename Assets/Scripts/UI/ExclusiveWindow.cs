using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Ana menü pencereleri: biri açıkken kapatılmadan başka pencere açılamaz.
// Açık pencere, bütün menü butonlarının (katman 200 ve altı) üstüne taşınır;
// karartması arkadaki butonlara tıklamayı engeller. Eğitim (300), reklam ve
// ödül pencereleri gibi bilerek üstte açılanlar yine üstte kalır. Yeni bir menü
// butonu eklenirse canvas katmanı 250'nin altında olmalı.
// Duraklatma menüsü, düşman tanıtımı ve test menüsü bu gruba eklenmez.
public class ExclusiveWindow : MonoBehaviour
{
    // Menü butonlarının en üst katmanından (Günlük: 200) yüksek; reklam / ödül / ayarlardan düşük
    public const int OpenSortingOrder = 250;

    private static readonly List<ExclusiveWindow> windows = new List<ExclusiveWindow>();

    private Canvas canvas;
    private int sortingOrder = OpenSortingOrder;

    // Gruptan bir pencere açık mı? (Kendiliğinden açılan pencereler bunu bekler.)
    public static bool AnyOpen
    {
        get
        {
            foreach (ExclusiveWindow window in windows)
            {
                if (window != null && window.isActiveAndEnabled)
                    return true;
            }

            return false;
        }
    }

    // panel: pencerenin kök nesnesi (tam ekran karartma)
    public static void Register(GameObject panel)
    {
        if (panel == null || panel.GetComponent<ExclusiveWindow>() != null)
            return;

        ExclusiveWindow window = panel.AddComponent<ExclusiveWindow>();

        // Kendi canvas'ı zaten daha üstteyse (örn. Ayarlar 470) orada kalsın.
        Canvas parent = panel.GetComponentInParent<Canvas>(true);
        if (parent != null)
            window.sortingOrder = Mathf.Max(parent.sortingOrder, OpenSortingOrder);

        window.canvas = panel.AddComponent<Canvas>();
        panel.AddComponent<GraphicRaycaster>();

        windows.Add(window);
    }

    void OnDestroy()
    {
        windows.Remove(this);
    }

    void OnEnable()
    {
        // overrideSorting sadece nesne açıkken kalıcı olur; her açılışta ayarlanır.
        if (canvas != null)
        {
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
        }
    }
}
