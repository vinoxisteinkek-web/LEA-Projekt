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
// Fährt man mit der Maus über eine Story, wechselt der Hintergrund.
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

    [Header("Hintergrund")]
    [SerializeField] private MenuBackground background;
    [Tooltip("Hintergrund im Hauptmenü")]
    [SerializeField] private Texture mainBackground;
    [Tooltip("So dunkel wird es beim gesperrten '?'")]
    [Range(0f, 1f)][SerializeField] private float lockedDim = 0.65f;

    [Header("Farben")]
    [SerializeField] private Color unlockedTextColor = new Color(0.577f, 0.169f, 0.169f, 1f);
    [SerializeField] private Color lockedTextColor = new Color(0.3f, 0.3f, 0.3f, 1f);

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

        RefreshSlots();
    }

    public void CloseStorySelect()
    {
        if (storySelectPanel != null)
            storySelectPanel.SetActive(false);

        SetMainMenuVisible(true);

        if (background != null)
            background.Show(mainBackground, 0f);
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
        int i = storyNumber - 1;
        if (stories == null || i < 0 || i >= stories.Length) return;
        if (!StoryProgress.IsUnlocked(storyNumber)) return;
        if (string.IsNullOrEmpty(stories[i].sceneName)) return;

        SceneLoader.Load(stories[i].sceneName);
    }

    // alte Button-Verknüpfungen funktionieren weiter
    public void PlayStory1() => PlayStory(1);
    public void PlayStory2() => PlayStory(2);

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
    }

    private void SetupSlot(Button slot, string label, bool playable, int storyNumber)
    {
        slot.gameObject.SetActive(true);
        slot.interactable = playable;

        var text = slot.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null)
        {
            text.text = label;
            text.color = playable ? unlockedTextColor : lockedTextColor;
        }

        slot.onClick.RemoveAllListeners();
        if (playable)
            slot.onClick.AddListener(() => PlayStory(storyNumber));

        // Hover: Hintergrund wechseln (auch beim gesperrten Button)
        var trigger = slot.GetComponent<EventTrigger>();
        if (trigger == null) trigger = slot.gameObject.AddComponent<EventTrigger>();
        trigger.triggers.Clear();

        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => OnHoverStory(storyNumber, playable));
        trigger.triggers.Add(enter);
    }

    private void OnHoverStory(int storyNumber, bool playable)
    {
        if (background == null) return;

        int i = storyNumber - 1;
        if (playable && stories != null && i < stories.Length && stories[i].background != null)
            background.Show(stories[i].background, 0f);
        else
            background.Show(null, lockedDim); // gleiches Bild, nur dunkler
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
