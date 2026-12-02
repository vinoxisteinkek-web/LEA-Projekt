using System.Collections;
using TMPro;
using UnityEngine;

// =====================================================
// GEMEINSAMES HUD (Prefab Assets/Prefabs/UI/HUD.prefab)
// Haelt die Textfelder, die in allen Szenen gleich aussehen:
// Dialogzeile, Antwortauswahl, [E]-Hinweis, Hinweiszeile, Aufgaben.
// Die Story-Skripte schreiben wie bisher direkt in diese Textfelder.
// =====================================================
public class Hud : MonoBehaviour
{
    public static Hud Instance { get; private set; }

    public TMP_Text dialogue;
    public LineBars dialogueBars;
    public TMP_Text choices;
    public TMP_Text prompt;
    public TMP_Text hint;
    public TaskHud tasks;

    [Tooltip("Farbe, in der der Spieler spricht")]
    public Color playerColor = new Color32(0xFF, 0xB0, 0x00, 0xFF);
    [Tooltip("Abstand zwischen Dialog und Antwortauswahl")]
    public float choicesGap = 24f;
    public float thoughtTypeSpeed = 0.03f;

    private float choicesDefaultY;
    private Coroutine thought;

    void Awake()
    {
        Instance = this;
        if (choices != null) choicesDefaultY = choices.rectTransform.anchoredPosition.y;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void LateUpdate()
    {
        bool choicesOpen = choices != null && choices.gameObject.activeInHierarchy;
        if (dialogueBars != null) dialogueBars.IndicatorSuppressed = choicesOpen;
        if (!choicesOpen) return;

        // Antwortauswahl direkt unter den Dialog setzen, falls beide zu sehen sind
        float y = choicesDefaultY;
        if (dialogue != null && dialogue.gameObject.activeInHierarchy && dialogueBars != null && dialogueBars.HasContent)
            y = Mathf.Min(choicesDefaultY, dialogue.rectTransform.anchoredPosition.y + dialogueBars.LastBottom - choicesGap);
        var p = choices.rectTransform.anchoredPosition;
        if (!Mathf.Approximately(p.y, y)) { p.y = y; choices.rectTransform.anchoredPosition = p; }
    }

    /// <summary>Kurzer Gedanke des Spielers (orange). Nur, wenn gerade kein anderer Text laeuft.</summary>
    public static bool ShowThought(string key, float seconds = 2.5f)
    {
        var h = Instance;
        if (h == null || h.dialogue == null || h.dialogue.gameObject.activeSelf) return false;
        if (h.thought != null) h.StopCoroutine(h.thought);
        h.thought = h.StartCoroutine(h.Thought(Loc.Get(key), seconds));
        return true;
    }

    private IEnumerator Thought(string s, float seconds)
    {
        dialogue.color = playerColor;
        dialogue.text = s;
        dialogue.maxVisibleCharacters = 0;
        dialogue.gameObject.SetActive(true);
        for (int i = 1; i <= s.Length; i++)
        {
            if (!dialogue.gameObject.activeSelf || dialogue.text != s) { thought = null; yield break; }
            dialogue.maxVisibleCharacters = i;
            yield return new WaitForSeconds(thoughtTypeSpeed);
        }
        dialogue.maxVisibleCharacters = 99999;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            if (dialogue.text != s) { thought = null; yield break; }
            yield return null;
        }
        if (dialogue.text == s) dialogue.gameObject.SetActive(false);
        thought = null;
    }
}
