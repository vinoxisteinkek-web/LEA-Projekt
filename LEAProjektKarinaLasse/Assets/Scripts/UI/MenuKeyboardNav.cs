using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// =====================================================
// TASTATUR-BEDIENUNG FUER MENUES (Barrierefreiheit)
// Auf das Panel eines Menues legen (Hauptmenue, Story-Auswahl, Pausemenue).
// - Beim Einblenden wird firstSelected ausgewaehlt: Pfeiltasten und Enter
//   funktionieren sofort, ohne vorher die Maus zu benutzen.
// - Ist nichts ausgewaehlt (z. B. nach einem Mausklick ins Leere), holt die
//   naechste Pfeiltaste, WASD, Tab oder Enter die Auswahl zurueck.
// - Tab / Shift+Tab springen zum naechsten / vorherigen Element.
// - Liegen mehrere Menues uebereinander (Hauptmenue + Settings), bedient die
//   Tastatur nur das zuletzt eingeblendete. Wird es geschlossen, ist im Menue
//   darunter wieder das zuletzt gewaehlte Element ausgewaehlt.
// Wie eine Auswahl aussieht, steht in den Buttons (Selected Color = Highlighted Color).
// =====================================================

/// <summary>Macht ein Menue-Panel per Tastatur bedienbar (Erstauswahl, Tab, Menue-Stapel).</summary>
public class MenuKeyboardNav : MonoBehaviour
{
    [Tooltip("Wird beim Einblenden ausgewaehlt. Leer = erstes bedienbares Element im Panel")]
    public Selectable firstSelected;

    // Offene Menues, das zuletzt eingeblendete steht am Ende
    private static readonly List<MenuKeyboardNav> open = new List<MenuKeyboardNav>();

    private static readonly KeyCode[] WakeKeys =
    {
        KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
        KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D,
        KeyCode.Tab, KeyCode.Return, KeyCode.KeypadEnter
    };

    private GameObject lastSelected;

    private bool IsTop => open.Count > 0 && open[open.Count - 1] == this;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => open.Clear();

    private void OnEnable()
    {
        // Das Menue darunter merkt sich seine Auswahl (z. B. "Einstellungen"),
        // auch wenn sie erst im selben Frame gesetzt wurde
        if (open.Count > 0 && open[open.Count - 1] != this)
            open[open.Count - 1].RememberSelection();

        open.Remove(this);
        open.Add(this);
        StartCoroutine(SelectNextFrame(null));
    }

    private void OnDisable()
    {
        bool wasTop = IsTop;
        open.Remove(this);
        if (!wasTop)
            return;

        if (open.Count > 0)
        {
            open[open.Count - 1].Restore();
        }
        else if (EventSystem.current != null && IsInside(EventSystem.current.currentSelectedGameObject))
        {
            // Kein Menue mehr offen: Auswahl loesen, damit Enter im Spiel nichts ausloest
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    /// <summary>Waehlt das erste Element des Menues aus.</summary>
    public void SelectFirst()
    {
        Selectable s = firstSelected != null && IsUsable(firstSelected.gameObject) ? firstSelected : FindFirst();
        if (s != null)
            Select(s.gameObject);
    }

    private void RememberSelection()
    {
        var es = EventSystem.current;
        if (es != null && IsUsable(es.currentSelectedGameObject))
            lastSelected = es.currentSelectedGameObject;
    }

    // Das Menue darunter ist wieder oben: zuletzt gewaehltes Element wiederherstellen
    private void Restore()
    {
        if (isActiveAndEnabled)
            StartCoroutine(SelectNextFrame(lastSelected));
    }

    private IEnumerator SelectNextFrame(GameObject preferred)
    {
        // Einen Frame warten: das Panel baut sich evtl. noch auf (z. B. die Story-Plaetze)
        yield return null;

        if (!IsTop)
            yield break;

        if (IsUsable(preferred)) Select(preferred);
        else SelectFirst();
    }

    private void Update()
    {
        var es = EventSystem.current;
        if (!IsTop || es == null || !es.sendNavigationEvents)
            return; // sendNavigationEvents ist aus, solange eine Taste neu belegt wird

        GameObject current = es.currentSelectedGameObject;
        if (IsUsable(current))
        {
            lastSelected = current;
            if (Input.GetKeyDown(KeyCode.Tab))
                Step(current.GetComponent<Selectable>(), Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            return;
        }

        if (AnyWakeKeyDown())
            SelectFirst();
    }

    // Tab: wie Pfeil runter (oder rechts), Shift+Tab wie Pfeil hoch (oder links); am Ende von vorn
    private void Step(Selectable from, bool backwards)
    {
        Selectable next = backwards ? from.FindSelectableOnUp() : from.FindSelectableOnDown();
        if (next == null)
            next = backwards ? from.FindSelectableOnLeft() : from.FindSelectableOnRight();

        if (next != null && IsUsable(next.gameObject)) Select(next.gameObject);
        else SelectFirst();
    }

    private Selectable FindFirst()
    {
        foreach (Selectable s in GetComponentsInChildren<Selectable>())
        {
            if (IsUsable(s.gameObject))
                return s;
        }
        return null;
    }

    private bool IsUsable(GameObject go)
    {
        if (go == null || !go.activeInHierarchy || !IsInside(go))
            return false;

        Selectable s = go.GetComponent<Selectable>();
        return s != null && s.IsInteractable() && s.navigation.mode != Navigation.Mode.None;
    }

    private bool IsInside(GameObject go) => go != null && go.transform.IsChildOf(transform);

    private static void Select(GameObject go)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(go);
    }

    private static bool AnyWakeKeyDown()
    {
        foreach (KeyCode key in WakeKeys)
        {
            if (Input.GetKeyDown(key))
                return true;
        }
        return false;
    }
}
