using System.Collections.Generic;
using UnityEngine;

// =====================================================
// INNENRAUM
// Solange der Spieler (seine Kamera) in so einem Bereich ist,
// kann er die Taschenlampe nicht benutzen (siehe PlayerController).
// Mit "Room Light" gilt das nur, solange dort das Licht an ist
// (z. B. Supermarkt: Licht aus -> Taschenlampe geht).
//
// Der Bereich ist eine einfache Box (Mitte + Größe, lokal zum Objekt).
// Absichtlich OHNE Collider: so blockiert die Box keine Raycasts
// (Aufheben, Interagieren, Ablegen ...).
// In der Scene-Ansicht als blaue Box sichtbar.
// =====================================================
public class IndoorZone : MonoBehaviour
{
    [Tooltip("Mitte der Box (lokal zum Objekt)")]
    public Vector3 center = Vector3.zero;

    [Tooltip("Größe der Box (lokal zum Objekt)")]
    public Vector3 size = new Vector3(5f, 3f, 5f);

    [Tooltip("Optional: Lichtschalter dieses Raums. Solange sein Licht aus ist, zählt der Bereich nicht als Innenraum und die Taschenlampe geht. Leer = zählt immer.")]
    public LightSwitch roomLight;

    /// <summary>Zählt der Bereich gerade als Innenraum? (ohne Lichtschalter immer, sonst nur bei Licht an)</summary>
    public bool Counts => roomLight == null || roomLight.LightsOn;

    private static readonly List<IndoorZone> zones = new List<IndoorZone>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => zones.Clear();

    void OnEnable()
    {
        if (!zones.Contains(this)) zones.Add(this);
    }

    void OnDisable() => zones.Remove(this);

    /// <summary>Liegt der Punkt in dieser Box? margin vergrößert die Box (z. B. gegen Flackern an der Tür).</summary>
    public bool Contains(Vector3 worldPoint, float margin = 0f)
    {
        Vector3 p = transform.InverseTransformPoint(worldPoint) - center;
        Vector3 h = size * 0.5f + Vector3.one * margin;
        return Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.y) <= h.y && Mathf.Abs(p.z) <= h.z;
    }

    /// <summary>Liegt der Punkt in irgendeinem aktiven Innenraum?</summary>
    public static bool IsInside(Vector3 worldPoint, float margin = 0f)
    {
        for (int i = zones.Count - 1; i >= 0; i--)
        {
            if (zones[i] == null) { zones.RemoveAt(i); continue; }
            if (!zones[i].Counts) continue;
            if (zones[i].Contains(worldPoint, margin)) return true;
        }
        return false;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.12f);
        Gizmos.DrawCube(center, size);
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.6f);
        Gizmos.DrawWireCube(center, size);
    }
#endif
}
