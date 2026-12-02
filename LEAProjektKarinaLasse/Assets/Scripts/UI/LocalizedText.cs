using TMPro;
using UnityEngine;

// =====================================================
// Feste Beschriftung (Menues, Buttons, Ueberschriften ...):
// setzt den Text aus der Uebersetzungstabelle und
// aktualisiert ihn sofort, wenn die Sprache gewechselt wird.
// =====================================================
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [LocKey] public string key;
    [Tooltip("Optional: Text komplett in Grossbuchstaben")]
    public bool upperCase = false;

    private TMP_Text text;

    void Awake() => text = GetComponent<TMP_Text>();

    void OnEnable()
    {
        Loc.OnLanguageChanged += Refresh;
        Refresh();
    }

    void OnDisable() => Loc.OnLanguageChanged -= Refresh;

    public void SetKey(string newKey)
    {
        key = newKey;
        Refresh();
    }

    public void Refresh()
    {
        if (text == null) text = GetComponent<TMP_Text>();
        if (text == null || string.IsNullOrEmpty(key)) return;
        string s = Loc.Get(key);
        text.text = upperCase ? s.ToUpperInvariant() : s;
    }
}
