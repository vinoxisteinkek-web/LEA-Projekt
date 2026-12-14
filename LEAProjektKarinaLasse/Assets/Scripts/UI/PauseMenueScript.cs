using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PauseMenuScript : MonoBehaviour
{
    public GameObject pauseMenu;

    public Slider sensitivitySlider;
    public Slider volumeSlider;

    // Optional – Sensitivität läuft jetzt über GameSettings,
    // die Referenz wird nicht mehr zwingend gebraucht (z.B. im Hauptmenü).
    public CameraController cameraController;

    private bool isPaused = false;

    // Cursor-Zustand vor dem Pausieren (z.B. frei waehrend eines Dialogs)
    private CursorLockMode previousLockState = CursorLockMode.Locked;
    private bool previousCursorVisible = false;

    [SerializeField]
    private TextMeshProUGUI closeText;

    // Button "Main Menu" im Pause-Menue-Prefab. Wird per Name gesucht,
    // damit er in jeder Szene ohne Zuweisung funktioniert.
    private const string MainMenuSceneName = SceneNames.Menu;
    private const string MainMenuButtonName = "MainMenuButton";
    private Button mainMenuButton;

    // Musik-Slider im Pause-Menue-Prefab (per Name gesucht, keine Zuweisung nötig)
    private const string MusicSliderName = "MusicSlider";
    private Slider musicSlider;

    private void Start()
    {
        // ForFont: in der Stimmungsschrift wird ß als SS gezeichnet (sonst "SCHLIEBEN")
        if (closeText != null) closeText.text = LocalizedText.ForFont(Loc.Get("ui.settings.close"), closeText);
        pauseMenu.SetActive(false);

        // Maus-Sensitivität
        sensitivitySlider.minValue = 50f;
        sensitivitySlider.maxValue = 400f;
        sensitivitySlider.SetValueWithoutNotify(GameSettings.Sensitivity);

        // Lautstärke
        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.SetValueWithoutNotify(GameSettings.Volume);

        sensitivitySlider.onValueChanged.AddListener(ChangeSensitivity);
        volumeSlider.onValueChanged.AddListener(ChangeVolume);

        // Gespeichert wird beim Loslassen eines Sliders (und beim Schliessen des Menues),
        // nicht bei jeder einzelnen Bewegung
        SaveOnRelease(sensitivitySlider);
        SaveOnRelease(volumeSlider);

        // Musik
        musicSlider = FindSlider(MusicSliderName);
        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            musicSlider.onValueChanged.AddListener(ChangeMusicVolume);
            SaveOnRelease(musicSlider);
        }

        SetupMainMenuButton();
    }

    private static void SaveOnRelease(Slider slider)
    {
        if (slider == null)
            return;

        var trigger = slider.GetComponent<EventTrigger>();
        if (trigger == null) trigger = slider.gameObject.AddComponent<EventTrigger>();

        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        entry.callback.AddListener(_ => GameSettings.Save());
        trigger.triggers.Add(entry);
    }

    private Slider FindSlider(string sliderName)
    {
        foreach (Slider s in pauseMenu.GetComponentsInChildren<Slider>(true))
        {
            if (s.name == sliderName)
                return s;
        }
        return null;
    }

    private void SetupMainMenuButton()
    {
        foreach (Button b in pauseMenu.GetComponentsInChildren<Button>(true))
        {
            if (b.name == MainMenuButtonName)
            {
                mainMenuButton = b;
                break;
            }
        }

        if (mainMenuButton == null)
            return;

        // Im Hauptmenue selbst ergibt der Button keinen Sinn
        bool inMainMenu = SceneManager.GetActiveScene().name == MainMenuSceneName;
        mainMenuButton.gameObject.SetActive(!inMainMenu);

        mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    public void ReturnToMainMenu()
    {
        isPaused = false;
        pauseMenu.SetActive(false);
        GameSettings.Save();

        // Zeit wieder normal laufen lassen, sonst bleibt das Hauptmenue eingefroren
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneLoader.Load(MainMenuSceneName);
    }

    private int lastRebindFrame = -10;

    private void Update()
    {
        // Wird gerade eine Taste neu belegt, bricht ESC nur das Belegen ab
        if (ControlsMenu.IsRebinding) lastRebindFrame = Time.frameCount;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (Time.frameCount - lastRebindFrame <= 1)
                return;

            if (!isPaused)
            {
                // waehrend eines Ladebildschirms nicht pausieren
                if (!SceneLoader.IsLoading)
                    PauseGame();
            }
            else
            {
                // ESC schliesst das Pausemenue wieder
                ResumeGame();
            }
        }
    }

    public void PauseGame()
    {
        isPaused = true;

        // Slider immer mit den aktuellen globalen Werten synchronisieren
        sensitivitySlider.SetValueWithoutNotify(GameSettings.Sensitivity);
        volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);

        previousLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        pauseMenu.SetActive(true);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        isPaused = false;

        pauseMenu.SetActive(false);
        GameSettings.Save();

        Time.timeScale = 1f;

        if(SceneManager.GetActiveScene().name != MainMenuSceneName)
        {
            // Cursor so wiederherstellen, wie er vor der Pause war
            Cursor.lockState = previousLockState;
            Cursor.visible = previousCursorVisible;
        }
    }

    private void ChangeSensitivity(float value)
    {
        GameSettings.Sensitivity = value; // merkt sich den Wert + informiert alle CameraController
    }

    private void ChangeVolume(float value)
    {
        GameSettings.Volume = value; // merkt sich den Wert + setzt AudioListener.volume
    }

    private void ChangeMusicVolume(float value)
    {
        GameSettings.MusicVolume = value; // merkt sich den Wert + alle MusicVolume-Quellen passen sich an
    }
}
