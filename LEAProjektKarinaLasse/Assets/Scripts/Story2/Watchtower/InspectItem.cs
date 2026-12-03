using System.Collections;
using UnityEngine;

// =====================================================
// UNTERSUCHBARER GEGENSTAND (Watchtower-Kabine)
// [E] Untersuchen -> der Spieler sagt die Sätze aus 'lines'.
// Jeder Gegenstand zählt einmal für "Die Kabine untersuchen".
// Optional: inspectSound läuft erst beim Untersuchen und nur
// inspectSoundDuration Sekunden (z. B. Rauschen des Funkgeräts).
// =====================================================
public class InspectItem : WorldInteractable
{
    public WatchtowerStory story;
    [LocKey] public string[] lines = { "common.ellipsis" };
    [Tooltip("Nur von innen benutzbar: Spieler muss in diesem Bereich stehen (Trigger-BoxCollider, leer = überall)")]
    public Collider insideArea;

    [Header("Sound beim Untersuchen (optional)")]
    [Tooltip("Läuft erst, wenn man den Gegenstand untersucht (z. B. Rauschen des Funkgeräts). Vorher ist er stumm.")]
    public AudioSource inspectSound;
    [Tooltip("So viele Sekunden läuft der Sound, danach ist er wieder aus")]
    public float inspectSoundDuration = 3f;

    public bool Inspected { get; protected set; }

    void Reset() { promptText = "prompt.inspect"; }

    protected virtual void Start()
    {
        // Sound erst beim Untersuchen, nicht schon beim Laden der Szene
        if (inspectSound != null)
        {
            inspectSound.playOnAwake = false;
            inspectSound.Stop();
        }
    }

    public override bool CanInteract(GameObject player) => !Inspected && story != null && story.CanInspect && PlayerInside(player);

    // Pivot des Spielers liegt unter dem Boden -> etwas höher prüfen (wie beim Treppenpodest)
    protected bool PlayerInside(GameObject player)
    {
        if (insideArea == null || player == null) return true;
        return insideArea.bounds.Contains(player.transform.position + Vector3.up * 1.0f);
    }

    public override void Interact(GameObject player)
    {
        if (Inspected || story == null) return;
        MarkInspected();
    }

    // zählt den Gegenstand und lässt den Spieler die Sätze sagen
    protected void MarkInspected()
    {
        if (Inspected || story == null) return;
        Inspected = true;
        if (inspectSound != null && inspectSoundDuration > 0f) StartCoroutine(PlayInspectSound());
        story.OnInspected(this);
    }

    // Sound für inspectSoundDuration Sekunden, am Ende kurz ausblenden (kein Knacken)
    private IEnumerator PlayInspectSound()
    {
        float volume = inspectSound.volume;
        float fade = Mathf.Min(0.3f, inspectSoundDuration);

        inspectSound.Play();
        yield return new WaitForSeconds(inspectSoundDuration - fade);

        for (float t = 0f; t < fade; t += Time.deltaTime)
        {
            inspectSound.volume = volume * (1f - t / fade);
            yield return null;
        }

        inspectSound.Stop();
        inspectSound.volume = volume;
    }
}
