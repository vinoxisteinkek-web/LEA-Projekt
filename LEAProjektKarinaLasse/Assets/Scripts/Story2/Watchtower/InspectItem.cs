using UnityEngine;

// =====================================================
// UNTERSUCHBARER GEGENSTAND (Watchtower-Kabine)
// [E] Untersuchen -> der Spieler sagt die Sätze aus 'lines'.
// Jeder Gegenstand zählt einmal für "Die Kabine untersuchen".
// =====================================================
public class InspectItem : WorldInteractable
{
    public WatchtowerStory story;
    [LocKey] public string[] lines = { "common.ellipsis" };
    [Tooltip("Nur von innen benutzbar: Spieler muss in diesem Bereich stehen (Trigger-BoxCollider, leer = überall)")]
    public Collider insideArea;

    public bool Inspected { get; protected set; }

    void Reset() { promptText = "prompt.inspect"; }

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
        story.OnInspected(this);
    }
}
