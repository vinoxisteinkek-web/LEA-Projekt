using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =====================================================
// SPIELER KURZ FESTHALTEN
// Sperrt Laufen, Umschauen und Interagieren (z. B. während
// Radio-Nachrichten oder bei einem Jumpscare) und kann die
// Kamera automatisch auf einen Punkt drehen.
// =====================================================
public class PlayerLock
{
    private readonly List<Behaviour> frozen = new List<Behaviour>();

    public PlayerController Player { get; private set; }
    public CameraController Look { get; private set; }
    public bool IsLocked { get; private set; }

    public PlayerLock()
    {
        Player = Object.FindFirstObjectByType<PlayerController>();
        if (Player != null) Look = Player.GetComponentInChildren<CameraController>(true);
    }

    public void Lock()
    {
        if (IsLocked || Player == null) return;
        IsLocked = true;
        frozen.Clear();

        foreach (var b in Player.GetComponentsInChildren<Behaviour>())
        {
            if (b is PlayerController || b is CameraController || b is PlayerInteractor || b is PickupItem)
            {
                if (b is PlayerInteractor pi && pi.promptText != null) pi.promptText.gameObject.SetActive(false);
                if (b.enabled) { b.enabled = false; frozen.Add(b); }
            }
        }

        var rb = Player.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
            rb.linearVelocity = new Vector3(0f, Mathf.Min(rb.linearVelocity.y, 0f), 0f);
    }

    public void Unlock()
    {
        if (!IsLocked) return;
        IsLocked = false;
        foreach (var b in frozen) if (b != null) b.enabled = true;
        frozen.Clear();
    }

    // Dreht den Blick weich auf einen Punkt in der Welt
    public IEnumerator TurnTowards(Vector3 worldPoint, float duration)
    {
        if (Look == null) yield break;

        Vector2 from = Look.GetLookAngles();
        Vector2 to = Look.AnglesTowards(worldPoint);

        if (duration <= 0f)
        {
            Look.SetLookAngles(to.x, to.y);
            yield break;
        }

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            Look.SetLookAngles(Mathf.Lerp(from.x, to.x, k), Mathf.Lerp(from.y, to.y, k));
            yield return null;
        }
        Look.SetLookAngles(to.x, to.y);
    }
}
