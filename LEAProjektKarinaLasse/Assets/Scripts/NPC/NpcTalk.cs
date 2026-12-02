using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// =====================================================
// NPC ANSPRECHEN: [E] Sprechen
// Kurzer Dialog in der normalen Dialogzeile unten.
// NPC-Sätze in npcColor (weiß), Spieler-Sätze in der Farbe,
// die das Dialogfeld sonst hat (wie bei den Selbstgesprächen).
// Beim zweiten Ansprechen kommt nur noch repeatLine.
// Läuft der Spieler weg (maxDistance), bricht der Dialog ab.
// =====================================================
public class NpcTalk : WorldInteractable
{
    [Serializable]
    public class Line
    {
        [Tooltip("Haken = der Spieler sagt diesen Satz")]
        public bool player;
        [LocKey] public string text = "";
    }

    [Header("Dialog")]
    public List<Line> lines = new List<Line>();
    [Tooltip("Satz, wenn man den NPC ein weiteres Mal anspricht (leer = ganzer Dialog nochmal)")]
    [LocKey] public string repeatLine = "";

    [Header("UI")]
    public TextMeshProUGUI dialogueText;
    public Color npcColor = Color.white;
    public float textSpeed = 0.04f;
    public float lineDelay = 1.4f;
    public float maxDistance = 5f;

    [Header("Stimmen (Gemurmel beim Tippen)")]
    public AudioSource npcVoice;
    public AudioClip npcTalking;
    public AudioSource playerVoice;
    public AudioClip playerTalking;

    [Header("Zum Spieler drehen")]
    public float turnSpeed = 240f;

    [Header("Steuerung durch andere Skripte")]
    [Tooltip("Aus = der Spieler kann den NPC gerade nicht ansprechen (z. B. Kunde läuft noch durch den Laden)")]
    public bool allowPlayerInteract = true;

    public bool IsTalking { get; private set; }
    public bool HasTalked => talkedOnce;

    // Wird aufgerufen, wenn ein Gespräch zu Ende ist
    public event Action OnFinished;

    private bool talkedOnce;
    private Transform playerT;
    private Color baseColor;

    void Reset() { promptText = "prompt.talk"; }

    // nicht ansprechbar, solange schon ein anderer Text (Story) angezeigt wird
    public override bool CanInteract(GameObject p) =>
        allowPlayerInteract && !IsTalking && dialogueText != null && !dialogueText.gameObject.activeSelf;

    public override void Interact(GameObject p)
    {
        if (IsTalking) return;
        playerT = p.transform;
        StartCoroutine(Talk());
    }

    // NPC fängt von selbst an zu reden (z. B. Jumpscare)
    public void Speak(Transform listener)
    {
        if (IsTalking) return;
        playerT = listener;
        StartCoroutine(Talk());
    }

    private IEnumerator Talk()
    {
        IsTalking = true;
        var list = new List<Line>();
        if (!talkedOnce || string.IsNullOrEmpty(repeatLine)) list.AddRange(lines);
        else list.Add(new Line { text = repeatLine });
        talkedOnce = true;

        baseColor = dialogueText.color;
        foreach (var l in list)
        {
            if (TooFar()) break;
            string line = Loc.Get(l.text);
            dialogueText.color = l.player ? baseColor : npcColor;
            dialogueText.text = line;
            dialogueText.maxVisibleCharacters = 0;
            dialogueText.gameObject.SetActive(true);

            AudioSource src = l.player ? playerVoice : npcVoice;
            AudioClip clip = l.player ? playerTalking : npcTalking;
            if (src != null && clip != null) { src.clip = clip; src.loop = true; src.Play(); }

            for (int i = 1; i <= line.Length; i++)
            {
                dialogueText.maxVisibleCharacters = i;
                yield return new WaitForSeconds(textSpeed);
                if (TooFar()) break;
            }
            if (src != null && clip != null) src.Stop();

            float t = 0f;
            while (t < lineDelay && !TooFar()) { t += Time.deltaTime; yield return null; }
        }

        dialogueText.gameObject.SetActive(false);
        dialogueText.color = baseColor;
        dialogueText.maxVisibleCharacters = 99999;
        IsTalking = false;
        OnFinished?.Invoke();
    }

    // NPC wird mitten im Gespräch ausgeblendet -> Dialogzeile aufräumen
    void OnDisable()
    {
        if (!IsTalking) return;
        StopAllCoroutines();
        if (npcVoice != null) npcVoice.Stop();
        if (playerVoice != null && playerVoice.clip == playerTalking) playerVoice.Stop();
        if (dialogueText != null) { dialogueText.gameObject.SetActive(false); dialogueText.color = baseColor; dialogueText.maxVisibleCharacters = 99999; }
        IsTalking = false;
    }

    private bool TooFar() => playerT != null && Vector3.Distance(playerT.position, transform.position) > maxDistance;

    void Update()
    {
        if (!IsTalking || playerT == null) return;
        Vector3 d = playerT.position - transform.position; d.y = 0f;
        if (d.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), turnSpeed * Time.deltaTime);
    }
}
