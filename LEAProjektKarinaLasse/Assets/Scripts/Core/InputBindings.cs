using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

// =====================================
// TASTENBELEGUNG (Barrierefreiheit)
// =====================================
// Alle Spiel-Aktionen laufen ueber diese Klasse statt ueber feste Tasten.
// Der Spieler kann die Tasten im Settings-Menue aendern,
// die Belegung wird in PlayerPrefs gespeichert.
//
// Benutzung in Skripten:
//   InputBindings.GetDown(GameAction.Interact)   statt Input.GetKeyDown(KeyCode.E)
//   InputBindings.Get(GameAction.Handbrake)      statt Input.GetKey(KeyCode.Space)
//   InputBindings.GetHorizontal() / GetVertical() statt Input.GetAxisRaw(...)
//
// Neue Aktion: Eintrag im Enum, in Defaults und in Names (Texttabelle) anlegen.

/// <summary>Alle Spiel-Aktionen, die der Spieler umbelegen kann.</summary>
public enum GameAction
{
    MoveForward,
    MoveBackward,
    MoveLeft,
    MoveRight,
    Interact,
    Drop,
    Use,
    Flashlight,
    Handbrake
}

/// <summary>
/// Zentrale Tastenbelegung: Abfrage, Aendern (mit Tausch bei Doppelbelegung),
/// Speichern in PlayerPrefs und Anzeige der Tastennamen.
/// </summary>
public static class InputBindings
{
    private const string KeyPrefix = "Binding_";

    // Standardbelegung
    private static readonly Dictionary<GameAction, KeyCode> Defaults = new Dictionary<GameAction, KeyCode>
    {
        { GameAction.MoveForward,  KeyCode.W },
        { GameAction.MoveBackward, KeyCode.S },
        { GameAction.MoveLeft,     KeyCode.A },
        { GameAction.MoveRight,    KeyCode.D },
        { GameAction.Interact,     KeyCode.E },
        { GameAction.Drop,         KeyCode.Q },
        { GameAction.Use,          KeyCode.Mouse0 },
        { GameAction.Flashlight,   KeyCode.F },
        { GameAction.Handbrake,    KeyCode.Space },
    };

    // Anzeigenamen im Menue (Schluessel aus der Texttabelle)
    private static readonly Dictionary<GameAction, string> Names = new Dictionary<GameAction, string>
    {
        { GameAction.MoveForward,  "action.move_forward" },
        { GameAction.MoveBackward, "action.move_backward" },
        { GameAction.MoveLeft,     "action.move_left" },
        { GameAction.MoveRight,    "action.move_right" },
        { GameAction.Interact,     "action.interact" },
        { GameAction.Drop,         "action.drop" },
        { GameAction.Use,          "action.use" },
        { GameAction.Flashlight,   "action.flashlight" },
        { GameAction.Handbrake,    "action.handbrake" },
    };

    // Tasten mit uebersetztem Namen (Schluessel aus der Texttabelle).
    // Indexer-Schreibweise: ein versehentlich doppelter Eintrag ueberschreibt nur,
    // statt beim Spielstart eine Exception zu werfen.
    private static readonly Dictionary<KeyCode, string> KeyNameKeys = new Dictionary<KeyCode, string>
    {
        [KeyCode.Mouse0] = "key.left_mouse",
        [KeyCode.Mouse1] = "key.right_mouse",
        [KeyCode.Mouse2] = "key.middle_mouse",
        [KeyCode.Mouse3] = "key.mouse4",
        [KeyCode.Mouse4] = "key.mouse5",
        [KeyCode.Mouse5] = "key.mouse6",
        [KeyCode.Mouse6] = "key.mouse7",
        [KeyCode.LeftShift] = "key.left_shift",
        [KeyCode.RightShift] = "key.right_shift",
        [KeyCode.LeftControl] = "key.left_ctrl",
        [KeyCode.RightControl] = "key.right_ctrl",
        [KeyCode.LeftAlt] = "key.left_alt",
        [KeyCode.RightAlt] = "key.right_alt",
        [KeyCode.AltGr] = "key.alt_gr",
        [KeyCode.LeftWindows] = "key.windows",
        [KeyCode.RightWindows] = "key.windows",
        [KeyCode.Menu] = "key.menu",
        [KeyCode.Return] = "key.enter",
        [KeyCode.KeypadEnter] = "key.numpad_enter",
        [KeyCode.Space] = "key.space",
        [KeyCode.Tab] = "key.tab",
        [KeyCode.Backspace] = "key.backspace",
        [KeyCode.Escape] = "key.escape",
        [KeyCode.CapsLock] = "key.caps_lock",
        [KeyCode.Delete] = "key.delete",
        [KeyCode.Insert] = "key.insert",
        [KeyCode.Home] = "key.home",
        [KeyCode.End] = "key.end",
        [KeyCode.PageUp] = "key.page_up",
        [KeyCode.PageDown] = "key.page_down",
        [KeyCode.Print] = "key.print",
        [KeyCode.ScrollLock] = "key.scroll_lock",
        [KeyCode.Pause] = "key.pause_key",
        [KeyCode.Numlock] = "key.num_lock",
        [KeyCode.KeypadPeriod] = "key.numpad_decimal",
        [KeyCode.UpArrow] = "key.arrow_up",
        [KeyCode.DownArrow] = "key.arrow_down",
        [KeyCode.LeftArrow] = "key.arrow_left",
        [KeyCode.RightArrow] = "key.arrow_right",
    };

    // Satzzeichen-Tasten: sprachneutral als Zeichen (Unity benennt sie nach der US-Tastatur)
    private static readonly Dictionary<KeyCode, string> KeySymbols = new Dictionary<KeyCode, string>
    {
        [KeyCode.Comma] = ",",
        [KeyCode.Period] = ".",
        [KeyCode.Minus] = "-",
        [KeyCode.Plus] = "+",
        [KeyCode.Equals] = "=",
        [KeyCode.Slash] = "/",
        [KeyCode.Backslash] = "\\",
        [KeyCode.Semicolon] = ";",
        [KeyCode.Quote] = "'",
        [KeyCode.BackQuote] = "`",
        [KeyCode.LeftBracket] = "[",
        [KeyCode.RightBracket] = "]",
        [KeyCode.Hash] = "#",
        [KeyCode.Less] = "<",
    };

    // Rechenzeichen auf dem Ziffernblock ("Num +" usw.)
    private static readonly Dictionary<KeyCode, string> NumpadSymbols = new Dictionary<KeyCode, string>
    {
        [KeyCode.KeypadPlus] = "+",
        [KeyCode.KeypadMinus] = "-",
        [KeyCode.KeypadMultiply] = "*",
        [KeyCode.KeypadDivide] = "/",
        [KeyCode.KeypadEquals] = "=",
    };

    // [E], [Q] und [F] in Hinweistexten (siehe FormatPrompt)
    private static readonly Regex PromptKey = new Regex(@"\[(E|Q|F)\]");
    private static readonly MatchEvaluator PromptKeyReplacer = ReplacePromptKey;

    private static readonly Dictionary<GameAction, KeyCode> current = new Dictionary<GameAction, KeyCode>();

    /// <summary>Wird ausgeloest, wenn sich eine Belegung geaendert hat (auch beim Zuruecksetzen).</summary>
    public static event Action OnBindingsChanged;

    /// <summary>Alle Aktionen in der Reihenfolge des Enums.</summary>
    public static GameAction[] AllActions => (GameAction[])Enum.GetValues(typeof(GameAction));

    // ==================================================
    // LADEN
    // ==================================================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        current.Clear();
        foreach (GameAction a in AllActions)
            current[a] = (KeyCode)PlayerPrefs.GetInt(KeyPrefix + a, (int)DefaultFor(a));
    }

    private static void EnsureLoaded()
    {
        if (current.Count == 0)
            Load();
    }

    // Standardtaste einer Aktion. Fehlt der Eintrag in Defaults (neue Aktion vergessen),
    // gibt es eine Warnung statt einer Exception beim Spielstart.
    private static KeyCode DefaultFor(GameAction action)
    {
        if (Defaults.TryGetValue(action, out KeyCode key))
            return key;

        Debug.LogWarning("[InputBindings] Keine Standardtaste fuer " + action + " in Defaults eingetragen.");
        return KeyCode.None;
    }

    // ==================================================
    // ABFRAGEN
    // ==================================================

    /// <summary>Die aktuell belegte Taste einer Aktion.</summary>
    public static KeyCode GetKeyFor(GameAction action)
    {
        EnsureLoaded();
        return current[action];
    }

    /// <summary>
    /// Wahr im Pausemenue (timeScale = 0). Dann zaehlen Spiel-Tasten nicht,
    /// sonst wuerde z. B. E eine Tuer oeffnen oder ein Mausklick ein Item benutzen.
    /// </summary>
    public static bool Paused => Time.timeScale == 0f;

    /// <summary>Taste der Aktion wird gehalten (nicht im Pausemenue).</summary>
    public static bool Get(GameAction action)     => !Paused && Input.GetKey(GetKeyFor(action));

    /// <summary>Taste der Aktion wurde in diesem Frame gedrueckt (nicht im Pausemenue).</summary>
    public static bool GetDown(GameAction action) => !Paused && Input.GetKeyDown(GetKeyFor(action));

    /// <summary>Taste der Aktion wurde in diesem Frame losgelassen (nicht im Pausemenue).</summary>
    public static bool GetUp(GameAction action)   => !Paused && Input.GetKeyUp(GetKeyFor(action));

    /// <summary>Links/rechts als -1, 0 oder 1. Die Pfeiltasten funktionieren immer zusaetzlich.</summary>
    public static float GetHorizontal()
    {
        float v = 0f;
        if (Get(GameAction.MoveRight) || Input.GetKey(KeyCode.RightArrow)) v += 1f;
        if (Get(GameAction.MoveLeft)  || Input.GetKey(KeyCode.LeftArrow))  v -= 1f;
        return v;
    }

    /// <summary>Vor/zurueck als -1, 0 oder 1. Die Pfeiltasten funktionieren immer zusaetzlich.</summary>
    public static float GetVertical()
    {
        float v = 0f;
        if (Get(GameAction.MoveForward)  || Input.GetKey(KeyCode.UpArrow))   v += 1f;
        if (Get(GameAction.MoveBackward) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
        return v;
    }

    // ==================================================
    // AENDERN
    // ==================================================

    /// <summary>
    /// Fest belegte Tasten, die beim Umbelegen nicht vergeben werden koennen:
    /// 1 bis 9 (Hauptfeld und Ziffernblock) fuer die Antwortauswahl in Dialogen.
    /// Esc (Pause) lehnt das Settings-Menue ohnehin ab.
    /// </summary>
    public static bool IsReserved(KeyCode key)
    {
        return (key >= KeyCode.Alpha1 && key <= KeyCode.Alpha9)
            || (key >= KeyCode.Keypad1 && key <= KeyCode.Keypad9);
    }

    /// <summary>
    /// Belegt eine Aktion neu und speichert sofort. Ist die Taste schon vergeben,
    /// werden die beiden Tasten getauscht (keine Doppelbelegung).
    /// Fest belegte Tasten (<see cref="IsReserved"/>) werden ignoriert.
    /// </summary>
    public static void SetKey(GameAction action, KeyCode key)
    {
        if (IsReserved(key))
        {
            Debug.LogWarning("[InputBindings] " + key + " ist fest belegt und kann nicht vergeben werden.");
            return;
        }

        EnsureLoaded();
        KeyCode old = current[action];

        foreach (GameAction other in AllActions)
        {
            if (other != action && current[other] == key)
            {
                current[other] = old;
                PlayerPrefs.SetInt(KeyPrefix + other, (int)old);
            }
        }

        current[action] = key;
        PlayerPrefs.SetInt(KeyPrefix + action, (int)key);
        PlayerPrefs.Save();
        OnBindingsChanged?.Invoke();
    }

    /// <summary>Setzt alle Aktionen auf die Standardbelegung zurueck.</summary>
    public static void ResetToDefaults()
    {
        foreach (GameAction a in AllActions)
        {
            current[a] = DefaultFor(a);
            PlayerPrefs.DeleteKey(KeyPrefix + a);
        }
        PlayerPrefs.Save();
        OnBindingsChanged?.Invoke();
    }

    // ==================================================
    // ANZEIGE
    // ==================================================

    /// <summary>Name der Aktion in der aktuellen Sprache, z. B. "Taschenlampe".</summary>
    public static string GetActionName(GameAction action)
    {
        return Names.TryGetValue(action, out string key) ? Loc.Get(key) : action.ToString();
    }

    /// <summary>Name der Taste, die gerade auf der Aktion liegt.</summary>
    public static string GetKeyName(GameAction action) => KeyToString(GetKeyFor(action));

    /// <summary>
    /// Anzeigename einer Taste in der aktuellen Sprache, z. B. "Leertaste" / "Space".
    /// Buchstaben, Ziffern und F-Tasten erscheinen wie auf der Tastatur,
    /// Satzzeichen als Zeichen, der Ziffernblock als "Num 5".
    /// </summary>
    public static string KeyToString(KeyCode key)
    {
        if (KeyNameKeys.TryGetValue(key, out string locKey))
            return Loc.Get(locKey);

        if (KeySymbols.TryGetValue(key, out string symbol))
            return symbol;

        if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9)
            return ((int)(key - KeyCode.Alpha0)).ToString();

        if (key >= KeyCode.Keypad0 && key <= KeyCode.Keypad9)
            return Loc.Get("key.numpad", (int)(key - KeyCode.Keypad0));

        if (NumpadSymbols.TryGetValue(key, out string numpadSymbol))
            return Loc.Get("key.numpad", numpadSymbol);

        return key.ToString();
    }

    /// <summary>
    /// Ersetzt [E], [Q] und [F] in Hinweistexten durch die aktuell belegten Tasten fuer
    /// Interagieren, Fallenlassen und Taschenlampe, z. B. "[E] Tanken" -> "[G] Tanken".
    /// Alle Platzhalter werden in einem Durchgang ersetzt. Eine eingesetzte Taste wird
    /// also nicht noch einmal ersetzt (wichtig, wenn z. B. Interagieren auf Q liegt).
    /// </summary>
    public static string FormatPrompt(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        return PromptKey.Replace(text, PromptKeyReplacer);
    }

    private static string ReplacePromptKey(Match match)
    {
        switch (match.Groups[1].Value)
        {
            case "E": return "[" + GetKeyName(GameAction.Interact) + "]";
            case "Q": return "[" + GetKeyName(GameAction.Drop) + "]";
            default:  return "[" + GetKeyName(GameAction.Flashlight) + "]";
        }
    }
}
