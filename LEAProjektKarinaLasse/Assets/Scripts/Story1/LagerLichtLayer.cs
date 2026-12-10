using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Haelt das Lager (Hinterzimmer) im Supermarkt dunkel - auch durch die Wand kommt kein Licht.
///
/// Die Ladenlampen wirken nur auf den Rendering Layer "Default".
/// Alles, was fest im Lager steht (Waende, Boden, Regale ...), liegt nur auf dem Rendering Layer "Lager".
/// Darauf wirken nur die Taschenlampe und die Aussenlichter.
///
/// Bewegliche Dinge (Besen, Mop, Muellsaecke, NPCs) koennen zwischen Laden und Lager wechseln.
/// Dieses Script setzt ihren Layer deshalb laufend passend zu ihrer Position:
/// im Lager nur "Lager", ueberall sonst "Default" + "Lager".
/// </summary>
public class LagerLichtLayer : MonoBehaviour
{
    private const uint DefaultLayer = 1u << 0;
    private const uint LagerLayer = 1u << 1;

    [Tooltip("Bereiche in Weltkoordinaten, die zum Lager gehoeren (Lager + Gang zur Lagertuer)")]
    [SerializeField] private Bounds[] lagerBereiche =
    {
        new Bounds(new Vector3(11.365f, 6.0f, -15.765f), new Vector3(22.07f, 6.0f, 5.67f)),
        new Bounds(new Vector3(20.135f, 6.0f, -11.665f), new Vector3(4.53f, 6.0f, 2.53f)),
    };

    [Tooltip("Findet beim Start automatisch alle Objekte mit Tag \"Pickup\" und alle Figuren (SkinnedMeshRenderer)")]
    [SerializeField] private bool automatischSuchen = true;

    [Tooltip("Weitere bewegliche Renderer, die zwischen Laden und Lager wechseln koennen")]
    [SerializeField] private List<Renderer> weitereRenderer = new List<Renderer>();

    [Tooltip("Wie oft (in Sekunden) die Positionen geprueft werden")]
    [SerializeField] private float pruefIntervall = 0.1f;

    private readonly List<Renderer> beweglich = new List<Renderer>();
    private float naechstePruefung;

    private void Start()
    {
        if (automatischSuchen)
        {
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.CompareTag("Pickup"))
                    Hinzufuegen(t.GetComponentsInChildren<Renderer>(true));
            }

            Hinzufuegen(FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        }

        Hinzufuegen(weitereRenderer);
        Aktualisieren();
    }

    private void Update()
    {
        if (Time.time < naechstePruefung)
            return;

        naechstePruefung = Time.time + pruefIntervall;
        Aktualisieren();
    }

    private void Hinzufuegen(IEnumerable<Renderer> renderer)
    {
        foreach (var r in renderer)
        {
            if (r != null && !beweglich.Contains(r))
                beweglich.Add(r);
        }
    }

    private void Aktualisieren()
    {
        for (int i = 0; i < beweglich.Count; i++)
        {
            Renderer r = beweglich[i];
            if (r == null)
                continue;

            // Auch ausgeblendete Objekte vorbereiten, damit sie beim Einblenden nicht kurz aufleuchten
            Vector3 punkt = r.gameObject.activeInHierarchy ? r.bounds.center : r.transform.position;
            uint soll = ImLager(punkt) ? LagerLayer : (DefaultLayer | LagerLayer);
            uint maske = (r.renderingLayerMask & ~(DefaultLayer | LagerLayer)) | soll;

            if (r.renderingLayerMask != maske)
                r.renderingLayerMask = maske;
        }
    }

    private bool ImLager(Vector3 punkt)
    {
        for (int i = 0; i < lagerBereiche.Length; i++)
        {
            if (lagerBereiche[i].Contains(punkt))
                return true;
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.45f, 1f, 0.6f);
        foreach (var b in lagerBereiche)
            Gizmos.DrawWireCube(b.center, b.size);
    }
}
