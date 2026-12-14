using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Zeigt Dialog- und Intro-Zeilen mit Schreibmaschinen-Effekt und Sprechgeraeusch.
/// Die Zeilen kommen als Schluessel aus der Texttabelle. Wechselt die Sprache,
/// waehrend eine Zeile sichtbar ist, wird sie sofort neu uebersetzt.
/// </summary>
public class StoryMessageScript : MonoBehaviour
{
    [Header("Normaler Dialog")]
    public TextMeshProUGUI dialogueText;

    [Header("Intro Dialog")]
    public TextMeshProUGUI introText;

    [Header("Text Einstellungen")]
    public float textSpeed = 0.035f;

    // Normale Dialogzeilen verschwinden wie in den anderen Szenen von selbst:
    // nach dem Tippen bleiben sie dialogueEndDelay + readTimePerChar * Buchstaben stehen.
    [Tooltip("So lange bleibt eine Dialogzeile nach dem Tippen stehen (Sekunden)")]
    public float dialogueEndDelay = 1.5f;

    [Tooltip("Zusaetzliche Lesezeit pro Buchstabe (Sekunden)")]
    public float readTimePerChar = 0.025f;

    [Header("Player Voice")]
    public AudioSource playerVoiceAudioSource;
    public AudioClip playerTalking;

    private Coroutine typingCoroutine;

    // Die zuletzt gezeigte Zeile (fuer den Sprachwechsel)
    private TextMeshProUGUI shownTarget;
    private string shownKey;
    private string shownText;

    private void Start()
    {
        if (dialogueText != null)
        {
            dialogueText.gameObject.SetActive(false);
        }

        if (introText != null)
        {
            introText.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        Loc.OnLanguageChanged += RefreshLanguage;
    }

    private void OnDisable()
    {
        Loc.OnLanguageChanged -= RefreshLanguage;
    }

    // =========================
    // NORMALE DIALOGE
    // =========================

    /// <summary>
    /// Tippt eine Dialogzeile ein und blendet sie nach der Lesezeit wieder aus.
    /// </summary>
    /// <param name="message">Schluessel aus der Texttabelle (Texts.csv).</param>
    public void ShowMessage(string message)
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }

        StopPlayerVoice();

        typingCoroutine = StartCoroutine(TypeMessage(dialogueText, message, true));
    }

    // =========================
    // INTRO
    // =========================

    /// <summary>
    /// Tippt eine Intro-Zeile ein. Sie bleibt stehen, bis <see cref="HideMessage"/> aufgerufen wird.
    /// </summary>
    /// <param name="message">Schluessel aus der Texttabelle (Texts.csv).</param>
    public void ShowIntroMessage(string message)
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }

        StopPlayerVoice();

        typingCoroutine = StartCoroutine(TypeMessage(introText, message, false));
    }

    // =========================
    // SCHREIBMASCHINEN-EFFEKT
    // Der Text wird EINMAL komplett gesetzt, danach werden nur die
    // sichtbaren Zeichen hochgezaehlt (maxVisibleCharacters).
    // Vorher wurde pro Buchstabe ein neuer String erzeugt und der
    // komplette Text neu aufgebaut -> unnoetiger Muell fuer den GC.
    // =========================

    // autoHide = true: Zeile nach der Lesezeit wieder ausblenden (normale Dialoge)
    private IEnumerator TypeMessage(TextMeshProUGUI target, string key, bool autoHide)
    {
        if (target == null)
            yield break;

        shownTarget = target;
        shownKey = key;
        shownText = Loc.Get(key);

        target.text = shownText;
        target.maxVisibleCharacters = 0;
        target.gameObject.SetActive(true);

        StartPlayerVoice();

        WaitForSeconds wait = new WaitForSeconds(textSpeed);

        // Laenge in jedem Schritt neu lesen: ein Sprachwechsel aendert den Text
        for (int i = 1; i <= target.text.Length; i++)
        {
            target.maxVisibleCharacters = i;

            yield return wait;
        }

        target.maxVisibleCharacters = int.MaxValue;

        StopPlayerVoice();

        if (autoHide)
        {
            // typingCoroutine zeigt waehrend der Lesezeit noch auf diese Coroutine:
            // kommt vorher eine neue Zeile, wird sie gestoppt und blendet nichts aus.
            yield return new WaitForSeconds(dialogueEndDelay + target.text.Length * readTimePerChar);

            if (target != null && target.text == shownText)
            {
                target.gameObject.SetActive(false);
            }
        }

        typingCoroutine = null;
    }

    // Wechselt die Sprache (z. B. im Pausemenue), wird die sichtbare Zeile sofort neu
    // uebersetzt. Hat ein anderes Skript den Text inzwischen ersetzt, bleibt er unberuehrt.
    private void RefreshLanguage()
    {
        if (shownTarget == null || !shownTarget.gameObject.activeSelf || shownTarget.text != shownText)
            return;

        shownText = Loc.Get(shownKey);
        shownTarget.text = shownText;
    }

    // =========================
    // TEXT AUSBLENDEN
    // =========================

    /// <summary>Bricht das Tippen ab und blendet Dialog- und Intro-Zeile aus.</summary>
    public void HideMessage()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        StopPlayerVoice();

        if (dialogueText != null)
        {
            dialogueText.maxVisibleCharacters = int.MaxValue;
            dialogueText.gameObject.SetActive(false);
        }

        if (introText != null)
        {
            introText.maxVisibleCharacters = int.MaxValue;
            introText.gameObject.SetActive(false);
        }

        shownTarget = null;
    }

    // =========================
    // PLAYER VOICE
    // =========================

    private void StartPlayerVoice()
    {
        if (playerVoiceAudioSource == null)
            return;

        if (playerTalking == null)
            return;

        playerVoiceAudioSource.clip = playerTalking;
        playerVoiceAudioSource.loop = true;
        playerVoiceAudioSource.Play();
    }

    private void StopPlayerVoice()
    {
        if (playerVoiceAudioSource != null)
        {
            playerVoiceAudioSource.Stop();
        }
    }
}
