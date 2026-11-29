using UnityEngine;

// =====================================
// STORY-FORTSCHRITT (gespeichert in PlayerPrefs)
// =====================================
// Merkt sich dauerhaft (auch nach Spielneustart), welche Storys
// schon durchgespielt wurden.
// Story N gilt als freigeschaltet, wenn Story N-1 durchgespielt ist
// (Story 1 ist immer frei).
public static class StoryProgress
{
    private static string Key(int story) => "Story" + story + "Completed";

    // ---------- allgemein (Story 1, 2, 3, ...) ----------

    public static bool IsCompleted(int story)
    {
        return PlayerPrefs.GetInt(Key(story), 0) == 1;
    }

    public static void Complete(int story)
    {
        PlayerPrefs.SetInt(Key(story), 1);
        PlayerPrefs.Save();
    }

    public static bool IsUnlocked(int story)
    {
        return story <= 1 || IsCompleted(story - 1);
    }

    // ---------- bisherige Aufrufe (bleiben gleich) ----------

    public static bool IsStory1Completed() => IsCompleted(1);
    public static void CompleteStory1() => Complete(1);

    // Story 2 (Tankstelle + Watchtower) durchgespielt -> Story 3 kann freigeschaltet werden
    public static bool IsStory2Completed() => IsCompleted(2);
    public static void CompleteStory2() => Complete(2);

    // Zum Testen: Fortschritt zuruecksetzen
    public static void ResetProgress()
    {
        for (int i = 1; i <= 10; i++)
            PlayerPrefs.DeleteKey(Key(i));
        PlayerPrefs.Save();
    }
}
