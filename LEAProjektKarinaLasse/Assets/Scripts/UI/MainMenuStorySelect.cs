using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// =====================================
// HAUPTMENUE + STORY AUSWAHL
// =====================================
// Hauptmenü: Titel, Play, Settings, Quit, Hintergrund (Cassys Haus).
// "Play" öffnet "Choose Story":
//  - alle freigeschalteten Storys sind spielbar (Button = Name),
//  - genau ein ausgegrauter "?"-Button für die nächste Story,
//  - alles danach bleibt unsichtbar.
// Klick auf eine Story wählt sie aus: der Name leuchtet heller und der
// Hintergrund wechselt. "Starten" (unten rechts) startet die gewählte Story,
// ein Doppelklick auf die Story startet sie direkt.
// Klick (oder Enter) auf das "?" dunkelt den Hintergrund ab und zeigt den Hinweis (LockedHint).
// Tastatur: MenuKeyboardNav auf dem Canvas und auf dem StorySelectPanel.
public class MainMenuStorySelect : MonoBehaviour
{
    [Serializable]
    public class StoryEntry
    {
        public string displayName = "Story";
        public string sceneName = "";
        public Texture background;
    }

    [Header("Hauptmenue (wird beim Oeffnen der Auswahl ausgeblendet)")]
    [SerializeField] private GameObject[] mainMenuObjects;

    [Header("Story Auswahl")]
    [SerializeField] private GameObject storySelectPanel;
    [Tooltip("Reihenfolge = Story 1, Story 2, ...")]
    [SerializeField] private StoryEntry[] stories;
    [Tooltip("Plätze für die Story-Buttons (Reihenfolge = Story 1, 2, 3 ...)")]
    [SerializeField] private Button[] storySlots;
    [Tooltip("Startet die ausgewählte Story (ausgegraut, solange keine gewählt ist)")]
    [SerializeField] private Button startButton;

    [Header("Hintergrund")]
    [SerializeField] private MenuBackground background;
    [Tooltip("Hintergrund im Hauptmenü")]
    [SerializeField] private Texture mainBackground;
    [Tooltip("So dunkel wird es beim gesperrten '?'")]
    [Range(0f, 1f)][SerializeField] private float lockedDim = 0.65f;

    [Header("Farben")]
    [SerializeField] private Color unlockedTextColor = new Color(0.577f, 0.169f, 0.169f, 1f);
    [Tooltip("Name der ausgewählten Story")]
    [SerializeField] private Color selectedTextColor = new Color(1f, 0.32f, 0.32f, 1f);
    [SerializeField] private Color lockedTextColor = new Color(0.3f, 0.3f, 0.3f, 1f);
    [Tooltip("Text von \"Starten\", sobald eine Story gewählt ist")]
    [SerializeField] private Color startTextColor = new Color(0.774f, 0.098f, 0.098f, 1f);

    private const string LockedHintName = "LockedHint";

    private int selectedStory;   // 0 = noch nichts ausgewählt
    private bool starting;       // verhindert doppeltes Laden (z. B. Doppelklick + Starten)

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        CloseStorySelect();
    }

    // ==================================================
    // BUTTONS
    // ==================================================

    public void OpenStorySelect()
    {
        SetMainMenuVisible(false);

        if (storySelectPanel != null)
            storySelectPanel.SetActive(true);

        selectedStory = 0;
        RefreshSlots();
    }

    public void CloseStorySelect()
    {
        if (storySelectPanel != null)
            storySelectPanel.SetActive(false);

        SetMainMenuVisible(true);
        selectedStory = 0;

        if (background != null)
            background.Show(mainBackground, 0f);
    }

    /// <summary>"Starten"-Button: startet die ausgewählte Story.</summary>
    public void StartSelectedStory()
    {
        if (selectedStory > 0)
            PlayStory(selectedStory);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void PlayStory(int storyNumber)
    {
        if (starting || !IsPlayable(storyNumber)) return;

        starting = true;
        SceneLoader.Load(stories[storyNumber - 1].sceneName);
    }

    // alte Button-Verknüpfungen funktionieren weiter
    public void PlayStory1() => PlayStory(1);
    public void PlayStory2() => PlayStory(2);

    // ==================================================
    // AUSWAHL
    // ==================================================

    private void SelectStory(int storyNumber)
    {
        if (!IsPlayable(storyNumber)) return;

        selectedStory = storyNumber;
        HideLockedHints();

        Texture image = stories[storyNumber - 1].background;
        if (background != null)
            background.Show(image != null ? image : mainBackground, 0f);

        RefreshSelectionVisuals();
    }

    private void ShowLocked(Button slot)
    {
        selectedStory = 0;
        HideLockedHints();

        Transform hint = slot.transform.Find(LockedHintName);
        if (hint != null)
            hint.gameObject.SetActive(true);

        if (background != null)
            background.Show(null, lockedDim); // gleiches Bild, nur dunkler

        RefreshSelectionVisuals();
    }

    private bool IsPlayable(int storyNumber)
    {
        int i = storyNumber - 1;
        return stories != null && i >= 0 && i < stories.Length
            && StoryProgress.IsUnlocked(storyNumber)
            && !string.IsNullOrEmpty(stories[i].sceneName);
    }

    // ==================================================
    // STORY-PLÄTZE AUFBAUEN
    // ==================================================

    private void RefreshSlots()
    {
        if (storySlots == null) return;

        int storyCount = stories != null ? stories.Length : 0;
        bool lockedShown = false;

        for (int i = 0; i < storySlots.Length; i++)
        {
            Button slot = storySlots[i];
            if (slot == null) continue;

            int storyNumber = i + 1;
            bool exists = i < storyCount;
            bool unlocked = exists && StoryProgress.IsUnlocked(storyNumber);

            if (unlocked)
            {
                SetupSlot(slot, stories[i].displayName, true, storyNumber);
            }
            else if (!lockedShown)
            {
                // genau ein "?" für die nächste Story
                lockedShown = true;
                SetupSlot(slot, "?", false, storyNumber);
            }
            else
            {
                slot.gameObject.SetActive(false);
            }
        }

        HideLockedHints();
        RefreshSelectionVisuals();
    }

    private void SetupSlot(Button slot, string label, bool playable, int storyNumber)
    {
        slot.gameObject.SetActive(true);
        // Auch das "?" bleibt bedienbar, damit man es per Tastatur erreicht
        // (Enter zeigt dann den Hinweis). Die Farbe kommt aus RefreshSelectionVisuals.
        slot.interactable = true;

        var text = LabelOf(slot);
        if (text != null)
            text.text = label;

        // Klick (oder Enter) = auswählen, beim "?" den Hinweis zeigen
        slot.onClick.RemoveAllListeners();
        if (playable)
            slot.onClick.AddListener(() => SelectStory(storyNumber));
        else
            slot.onClick.AddListener(() => ShowLocked(slot));

        // Doppelklick = direkt starten.
        // Drüberfahren mit der Maus ändert den Hintergrund absichtlich nicht mehr.
        var trigger = slot.GetComponent<EventTrigger>();
        if (trigger == null) trigger = slot.gameObject.AddComponent<EventTrigger>();
        trigger.triggers.Clear();

        if (playable)
        {
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(data =>
            {
                if (data is PointerEventData p && p.button == PointerEventData.InputButton.Left && p.clickCount >= 2)
                    PlayStory(storyNumber);
            });
            trigger.triggers.Add(click);
        }
    }

    // Farben der Story-Namen und Zustand von "Starten" passend zur Auswahl
    private void RefreshSelectionVisuals()
    {
        if (storySlots != null)
        {
            for (int i = 0; i < storySlots.Length; i++)
            {
                Button slot = storySlots[i];
                if (slot == null || !slot.gameObject.activeSelf) continue;

                var text = LabelOf(slot);
                if (text == null) continue;

                if (!IsPlayable(i + 1)) text.color = lockedTextColor;
                else text.color = (i + 1 == selectedStory) ? selectedTextColor : unlockedTextColor;
            }
        }

        if (startButton != null)
        {
            bool canStart = selectedStory > 0 && IsPlayable(selectedStory);
            startButton.interactable = canStart;

            var startText = startButton.GetComponentInChildren<TMP_Text>(true);
            if (startText != null)
                startText.color = canStart ? startTextColor : lockedTextColor;
        }
    }

    private void HideLockedHints()
    {
        if (storySlots == null) return;

        foreach (Button slot in storySlots)
        {
            if (slot == null) continue;
            Transform hint = slot.transform.Find(LockedHintName);
            if (hint != null)
                hint.gameObject.SetActive(false);
        }
    }

    // Beschriftung eines Story-Buttons (nicht der LockedHint darunter)
    private static TextMeshProUGUI LabelOf(Button slot)
    {
        foreach (var t in slot.GetComponentsInChildren<TextMeshProUGUI>(true))
            if (t.gameObject.name != LockedHintName)
                return t;
        return null;
    }

    private void SetMainMenuVisible(bool visible)
    {
        if (mainMenuObjects == null)
            return;

        foreach (GameObject go in mainMenuObjects)
        {
            if (go != null)
                go.SetActive(visible);
        }
    }

    // ==================================================
    // TESTEN (Rechtsklick auf die Komponente im Inspector)
    // ==================================================

    [ContextMenu("Story 2 freischalten (Test)")]
    private void DebugUnlockStory2()
    {
        StoryProgress.CompleteStory1();
        RefreshSlots();
    }

    [ContextMenu("Fortschritt zuruecksetzen (Test)")]
    private void DebugResetProgress()
    {
        StoryProgress.ResetProgress();
        RefreshSlots();
    }
}
