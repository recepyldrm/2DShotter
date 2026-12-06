using UnityEngine;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;

    [Header("Main Menu Canvas Group")]
    public CanvasGroup mainMenuCanvasGroup;

    [Header("Sliders")]
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Karanlık Efekt")]
    [Range(0f, 1f)]
    public float darkAmount = 0.5f;

    void Start()
    {
        // Settings başlangıçta kapalı
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        // Main Menu açık
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        // Main Menu normal görünüm
        if (mainMenuCanvasGroup != null)
        {
            mainMenuCanvasGroup.alpha = 1f;
            mainMenuCanvasGroup.interactable = true;
            mainMenuCanvasGroup.blocksRaycasts = true;
        }

        // Ses ayarlarını yükle
        if (AudioManager.Instance != null)
        {
            if (musicSlider != null)
                musicSlider.value = AudioManager.Instance.GetMusicVolume();

            if (sfxSlider != null)
                sfxSlider.value = AudioManager.Instance.GetSfxVolume();
        }

        // Ayarlar artık kodla kurulan temalı pencerede (ses, titreşim, grafik, dil).
        settingsUI = gameObject.AddComponent<SettingsUI>();
    }

    private SettingsUI settingsUI;

    // SETTINGS AÇ
    public void OpenSettings()
    {
        if (settingsUI != null)
        {
            if (settingsPanel != null)
                settingsPanel.SetActive(false);

            settingsUI.Show();
            return;
        }

        // Main Menu arkada kalır
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        // Settings açılır
        if (settingsPanel != null)
            settingsPanel.SetActive(true);

        // Main Menu karartılır
        if (mainMenuCanvasGroup != null)
        {
            mainMenuCanvasGroup.alpha = 1f - darkAmount;
            mainMenuCanvasGroup.interactable = false;
            mainMenuCanvasGroup.blocksRaycasts = false;
        }
    }

    // BACK BUTONU
    public void CloseSettings()
    {
        // Settings kapanır
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        // Main Menu tekrar açılır
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        // Main Menu normale döner
        if (mainMenuCanvasGroup != null)
        {
            mainMenuCanvasGroup.alpha = 1f;
            mainMenuCanvasGroup.interactable = true;
            mainMenuCanvasGroup.blocksRaycasts = true;
        }
    }

    // MUSIC
    public void ChangeMusicVolume(float value)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(value);
        }
    }

    // SFX
    public void ChangeSfxVolume(float value)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSfxVolume(value);
        }
    }
}