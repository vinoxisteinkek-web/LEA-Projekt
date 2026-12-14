using UnityEngine;

// =====================================
// STORY-FORTSCHRITT (gespeichert in PlayerPrefs)
// =====================================
// Merkt sich dauerhaft (auch nach Spielneustart), welche Storys
// schon durchgespielt wurden.
// Story N gilt als freigeschaltet, wenn Story N-1 durchgespielt ist
// (Story 1 ist immer frei).

/// <summary>Dauerhaft gespeicherter Story-Fortschritt (durchgespielt / freigeschaltet).</summary>
public static class StoryProgress
{
    private static string Key(int story) => "Story" + story + "Completed";

    // ---------- allgemein (Story 1, 2, 3, ...) ----------

    /// <summary>Wahr, wenn die Story schon einmal durchgespielt wurde.</summary>
    public static bool IsCompleted(int story)
    {
        return PlayerPrefs.GetInt(Key(story), 0) == 1;
    }

    /// <summary>Markiert die Story als durchgespielt und speichert sofort.</summary>
    public static void Complete(int story)
    {
        PlayerPrefs.SetInt(Key(story), 1);
        PlayerPrefs.Save();
    }

    /// <summary>Wahr, wenn die Story spielbar ist: Story 1 immer, sonst nach der vorherigen.</summary>
    public static bool IsUnlocked(int story)
    {
        return story <= 1 || IsCompleted(story - 1);
    }

    // ---------- bisherige Aufrufe (bleiben gleich) ----------

    /// <summary>Kurzform fuer <c>IsCompleted(1)</c>.</summary>
    public static bool IsStory1Completed() => IsCompleted(1);

    /// <summary>Kurzform fuer <c>Complete(1)</c>.</summary>
    public static void CompleteStory1() => Complete(1);

    // Story 2 (Tankstelle + Watchtower) durchgespielt -> Story 3 kann freigeschaltet werden

    /// <summary>Kurzform fuer <c>IsCompleted(2)</c>.</summary>
    public static bool IsStory2Completed() => IsCompleted(2);

    /// <summary>Kurzform fuer <c>Complete(2)</c>.</summary>
    public static void CompleteStory2() => Complete(2);

    /// <summary>Zum Testen: loescht den Fortschritt der Storys 1 bis 10.</summary>
    public static void ResetProgress()
    {
        for (int i = 1; i <= 10; i++)
            PlayerPrefs.DeleteKey(Key(i));
        PlayerPrefs.Save();
    }
}
