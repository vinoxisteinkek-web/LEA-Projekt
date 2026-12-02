using System.Collections;
using TMPro;
using UnityEngine;

// =====================================================
// OPTIONALER GEGENSTAND IN JACOBS HAUS: [E] Untersuchen
// Jacob sagt die Saetze aus 'lines' in der normalen Dialogzeile
// (orange, wie die Selbstgespraeche). Keine Aufgabe, beliebig oft.
// Gesperrt, solange schon ein anderer Text angezeigt wird.
// =====================================================
public class HouseInspect : WorldInteractable
{
    [Header("Gedanken von Jacob")]
    [LocKey] public string[] lines = { "common.ellipsis" };

    [Header("UI")]
    public TextMeshProUGUI dialogueText;
    public float textSpeed = 0.03f;
    public float lineDelay = 1.4f;
    public float maxDistance = 5f;

    [Header("Stimme (Gemurmel beim Tippen)")]
    public AudioSource playerVoice;
    public AudioClip playerTalking;

    public bool IsTalking { get; private set; }
    private Transform playerT;

    void Reset() { promptText = "prompt.inspect"; }

    public override bool CanInteract(GameObject p) =>
        !IsTalking && dialogueText != null && !dialogueText.gameObject.activeSelf;

    public override void Interact(GameObject p)
    {
        if (!CanInteract(p)) return;
        playerT = p.transform;
        StartCoroutine(Say());
    }

    private IEnumerator Say()
    {
        IsTalking = true;
        foreach (var key in lines)
        {
            string line = Loc.Get(key);
            if (TooFar()) break;
            dialogueText.text = line;
            dialogueText.maxVisibleCharacters = 0;
            dialogueText.gameObject.SetActive(true);

            if (playerVoice != null && playerTalking != null) { playerVoice.clip = playerTalking; playerVoice.loop = true; playerVoice.Play(); }
            for (int i = 1; i <= line.Length; i++)
            {
                dialogueText.maxVisibleCharacters = i;
                yield return new WaitForSeconds(textSpeed);
                if (TooFar()) break;
            }
            if (playerVoice != null && playerVoice.clip == playerTalking) playerVoice.Stop();

            float t = 0f;
            while (t < lineDelay && !TooFar()) { t += Time.deltaTime; yield return null; }
        }
        Cleanup();
    }

    void OnDisable() { if (IsTalking) { StopAllCoroutines(); Cleanup(); } }

    private void Cleanup()
    {
        if (playerVoice != null && playerVoice.clip == playerTalking) playerVoice.Stop();
        if (dialogueText != null) { dialogueText.gameObject.SetActive(false); dialogueText.maxVisibleCharacters = 99999; }
        IsTalking = false;
    }

    private bool TooFar() => playerT != null && Vector3.Distance(playerT.position, transform.position) > maxDistance;
}
