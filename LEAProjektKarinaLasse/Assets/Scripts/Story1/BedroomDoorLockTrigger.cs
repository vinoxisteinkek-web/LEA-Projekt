using System.Collections;
using UnityEngine;

// =====================================================
// STORY 1 - HAUS NACH DEM EINKAUF: SCHLAFZIMMER
// Sobald der Spieler das Schlafzimmer betritt, fällt die Tür
// hinter ihm knarzend zu und ist danach abgeschlossen.
// Auf ein Objekt mit Trigger-Collidern (dürfen mehrere sein)
// legen, die nur das Innere des Zimmers abdecken.
// =====================================================
[RequireComponent(typeof(Collider))]
public class BedroomDoorLockTrigger : MonoBehaviour
{
    [SerializeField] private DoorInteraction door;
    [SerializeField] private AudioClip closeSound;

    [Tooltip("So lange braucht die Tür zum Zufallen (Sekunden). 0 = so lang wie der Sound")]
    [SerializeField] private float closeDuration = 0f;

    [Tooltip("Kurze Pause, nachdem der Spieler das Zimmer betreten hat")]
    [SerializeField] private float delay = 0.4f;

    private bool done;
    private bool waiting;
    private int insideCount;
    private Collider playerBody;
    private float swingRadius = -1f;

    private void Reset()
    {
        foreach (var col in GetComponents<Collider>())
            col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Nur der feste Körper des Spielers zählt (nicht seine Trigger, z. B. "Head")
        if (done || door == null || other.isTrigger)
            return;

        if (other.GetComponentInParent<PlayerController>() == null)
            return;

        playerBody = other;
        insideCount++;

        if (!waiting)
            StartCoroutine(CloseRoutine());
    }

    private void OnTriggerExit(Collider other)
    {
        if (done || other != playerBody)
            return;

        insideCount = Mathf.Max(0, insideCount - 1);
    }

    private IEnumerator CloseRoutine()
    {
        waiting = true;

        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        // Erst zufallen lassen, wenn der Spieler wirklich im Zimmer ist
        // und nicht mehr im Schwenkbereich der Tür steht
        while (insideCount <= 0 || IsPlayerInDoorSwing())
            yield return null;

        done = true;

        // Trigger-Volumen abschalten, damit sie keine Blicke auf Türen abfangen
        foreach (var col in GetComponents<Collider>())
            col.enabled = false;

        float duration = closeDuration > 0f
            ? closeDuration
            : (closeSound != null ? closeSound.length : 0.6f);

        door.CloseBySelf(closeSound, duration, true);
    }

    private bool IsPlayerInDoorSwing()
    {
        if (playerBody == null)
            return false;

        if (swingRadius < 0f)
            swingRadius = GetSwingRadius();

        Vector3 hinge = door.transform.position;
        Vector3 p = playerBody.bounds.center;
        hinge.y = 0f;
        p.y = 0f;

        float playerRadius = Mathf.Max(playerBody.bounds.extents.x, playerBody.bounds.extents.z);
        return Vector3.Distance(hinge, p) < swingRadius + playerRadius + 0.1f;
    }

    // Weitester Punkt des Türblatts vom Scharnier (= Drehpunkt der Tür)
    private float GetSwingRadius()
    {
        float r = 0f;
        Vector3 hinge = door.transform.position;

        foreach (var rend in door.GetComponentsInChildren<Renderer>())
        {
            Bounds b = rend.bounds;
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, 0f, i < 2 ? b.min.z : b.max.z);
                r = Mathf.Max(r, Vector2.Distance(new Vector2(c.x, c.z), new Vector2(hinge.x, hinge.z)));
            }
        }

        return r > 0.01f ? r : 1f;
    }
}
