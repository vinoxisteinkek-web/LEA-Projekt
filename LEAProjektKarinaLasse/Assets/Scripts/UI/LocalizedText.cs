using TMPro;
using UnityEngine;

// =====================================================
// Feste Beschriftung (Menues, Buttons, Ueberschriften ...):
// setzt den Text aus der Uebersetzungstabelle und
// aktualisiert ihn sofort, wenn die Sprache gewechselt wird.
// =====================================================

/// <summary>Setzt einen TextMeshPro-Text aus der Texttabelle und folgt dem Sprachwechsel.</summary>
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [LocKey] public string key;
    [Tooltip("Optional: Text komplett in Grossbuchstaben")]
    public bool upperCase = false;

    // Schriften, die nur Grossbuchstaben haben. Ihr ß sieht aus wie ein B
    // ("SCHLIEBEN"), deshalb wird es dort als "ss" gesetzt und als "SS" gezeichnet.
    private static readonly string[] CapsOnlyFonts = { "Blackcraft" };

    private TMP_Text text;

    void Awake() => text = GetComponent<TMP_Text>();

    void OnEnable()
    {
        Loc.OnLanguageChanged += Refresh;
        Refresh();
    }

    void OnDisable() => Loc.OnLanguageChanged -= Refresh;

    /// <summary>Setzt einen neuen Schluessel und zeigt den Text sofort an.</summary>
    public void SetKey(string newKey)
    {
        key = newKey;
        Refresh();
    }

    /// <summary>Holt den Text neu aus der Tabelle (z. B. nach einem Sprachwechsel).</summary>
    public void Refresh()
    {
        if (text == null) text = GetComponent<TMP_Text>();
        if (text == null || string.IsNullOrEmpty(key)) return;
        string s = Loc.Get(key);
        text.text = upperCase ? Loc.ToUpperDisplay(s) : ForFont(s, text);
    }

    /// <summary>
    /// Passt einen Text an die Schrift des Ziels an: In Grossbuchstaben-Schriften
    /// (Stimmungsschrift Blackcraft, TMP-Stil UpperCase oder SmallCaps) wird ß als "ss"
    /// gesetzt, damit dort "SS" steht statt eines B.
    /// </summary>
    public static string ForFont(string s, TMP_Text target)
    {
        if (string.IsNullOrEmpty(s) || target == null || s.IndexOf('ß') < 0)
            return s;

        bool capsStyle = (target.fontStyle & (FontStyles.UpperCase | FontStyles.SmallCaps)) != 0;
        return capsStyle || IsCapsOnlyFont(target.font) ? s.Replace("ß", "ss") : s;
    }

    private static bool IsCapsOnlyFont(TMP_FontAsset font)
    {
        if (font == null)
            return false;

        foreach (string name in CapsOnlyFonts)
        {
            if (font.name.StartsWith(name))
                return true;
        }
        return false;
    }
}
