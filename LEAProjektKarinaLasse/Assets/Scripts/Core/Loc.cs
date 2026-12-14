using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>Spielsprachen. Der Zahlenwert ist die Spalte in der Texttabelle (0 = Deutsch).</summary>
public enum GameLanguage { German = 0, English = 1 }

// =====================================================
// SPRACHSYSTEM (Deutsch / Englisch)
// Alle Texte stehen in Assets/Resources/Localization/Texts.csv
//   Schluessel;Deutsch;Englisch
// - Trennzeichen ist ';' (Excel mit deutscher Einstellung oeffnet das direkt)
// - Zeilenumbruch im Text: \n
// - Zeilen, die mit # beginnen, sind Kommentare
// Im Code:      Loc.Get("task.s1.lights_on")
// Mit Werten:   Loc.Get("hint.counter", 1, 3)   ->  {0} / {1} im Text
// Die gewaehlte Sprache wird in PlayerPrefs gespeichert. Beim allerersten
// Start wird die Windows-Sprache genommen (Deutsch, sonst Englisch).
// =====================================================

/// <summary>Uebersetzte Texte aus Texts.csv und die aktuelle Spielsprache.</summary>
public static class Loc
{
    private const string PrefKey = "Settings_Language";
    private const string TablePath = "Localization/Texts";

    private static Dictionary<string, string[]> table;
    private static GameLanguage current = GameLanguage.German;
    private static bool initialized;
    private static readonly HashSet<string> reportedMissing = new HashSet<string>();

    /// <summary>Wird ausgeloest, wenn die Sprache gewechselt wurde.</summary>
    public static event Action OnLanguageChanged;

    /// <summary>Aktuelle Sprache. Setzen speichert die Wahl und loest <see cref="OnLanguageChanged"/> aus.</summary>
    public static GameLanguage Current
    {
        get { Init(); return current; }
        set
        {
            Init();
            if (current == value) return;
            current = value;
            PlayerPrefs.SetInt(PrefKey, (int)value);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke();
        }
    }

    /// <summary>Anzahl der Sprachen im Enum <see cref="GameLanguage"/>.</summary>
    public static int LanguageCount => Enum.GetValues(typeof(GameLanguage)).Length;

    /// <summary>Name der Sprache, immer in ihrer eigenen Sprache.</summary>
    public static string LanguageName(GameLanguage lang) => lang == GameLanguage.German ? "Deutsch" : "English";

    /// <summary>Naechste / vorherige Sprache (fuer den Sprachwaehler).</summary>
    public static void Step(int direction)
    {
        int n = LanguageCount;
        int i = (((int)Current + direction) % n + n) % n;
        Current = (GameLanguage)i;
    }

    /// <summary>Text zum Schluessel in der aktuellen Sprache.</summary>
    public static string Get(string key)
    {
        if (string.IsNullOrEmpty(key)) return string.Empty;
        Init();
        if (table != null && table.TryGetValue(key.Trim(), out var row))
        {
            string s = row[(int)current];
            if (string.IsNullOrEmpty(s)) s = row[current == GameLanguage.German ? 1 : 0]; // andere Sprache als Notloesung
            return s ?? string.Empty;
        }
        if (reportedMissing.Add(key))
            Debug.LogWarning("[Loc] Schluessel fehlt in der Tabelle: " + key);
        return key;
    }

    /// <summary>Text mit Platzhaltern {0}, {1} ...</summary>
    public static string Get(string key, params object[] args)
    {
        string s = Get(key);
        if (args == null || args.Length == 0) return s;
        try { return string.Format(s, args); }
        catch (FormatException) { return s; }
    }

    /// <summary>Wahr, wenn der Schluessel in der Tabelle steht.</summary>
    public static bool Has(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        Init();
        return table != null && table.ContainsKey(key.Trim());
    }

    /// <summary>Text in einer bestimmten Sprache (z. B. fuer die Vorschau im Inspector).</summary>
    public static string GetIn(GameLanguage lang, string key)
    {
        if (string.IsNullOrEmpty(key)) return string.Empty;
        Init();
        if (table != null && table.TryGetValue(key.Trim(), out var row)) return row[(int)lang] ?? string.Empty;
        return null;
    }

    /// <summary>
    /// Text fuer eine Anzeige in Grossbuchstaben. Aus "ß" wird "SS": ToUpper laesst
    /// ß stehen, und die Stimmungsschrift zeichnet ß wie ein B ("SCHLIEBEN").
    /// </summary>
    public static string ToUpperDisplay(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return s.Replace("ß", "ss").ToUpperInvariant();
    }

    /// <summary>Alle Schluessel der Tabelle (fuer Editor-Werkzeuge).</summary>
    public static IEnumerable<string> AllKeys
    {
        get
        {
            Init();
            return table != null ? (IEnumerable<string>)table.Keys : new string[0];
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInit()
    {
        initialized = false;
        Init();
    }

    private static void Init()
    {
        if (initialized) return;
        initialized = true;

        if (PlayerPrefs.HasKey(PrefKey))
            current = (GameLanguage)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey), 0, LanguageCount - 1);
        else
            current = Application.systemLanguage == SystemLanguage.German ? GameLanguage.German : GameLanguage.English;

        LoadTable();
    }

    /// <summary>Tabelle neu einlesen (z. B. nachdem sie im Editor geaendert wurde).</summary>
    public static void ReloadTable()
    {
        Init();
        LoadTable();
        reportedMissing.Clear();
        OnLanguageChanged?.Invoke();
    }

    private static void LoadTable()
    {
        table = new Dictionary<string, string[]>();
        var asset = Resources.Load<TextAsset>(TablePath);
        if (asset == null)
        {
            Debug.LogError("[Loc] Uebersetzungstabelle nicht gefunden: Resources/" + TablePath + ".csv");
            return;
        }

        var duplicates = new List<string>();
        Parse(asset.text, table, duplicates);
        if (duplicates.Count > 0)
            Debug.LogWarning("[Loc] Doppelte Schluessel in Texts.csv (es gilt jeweils die letzte Zeile): " + string.Join(", ", duplicates));
    }

    // ---------- CSV ----------

    /// <summary>
    /// Liest die Tabelle (Schluessel;Deutsch;Englisch) in <paramref name="into"/>.
    /// Felder duerfen in "..." stehen (dann auch mit ; und Zeilenumbruch, "" = Anfuehrungszeichen),
    /// # am Zeilenanfang ist ein Kommentar, \n im Text wird zum Zeilenumbruch.
    /// Steht ein Schluessel mehrfach in der Tabelle, gilt die letzte Zeile.
    /// </summary>
    public static void Parse(string text, Dictionary<string, string[]> into) => Parse(text, into, null);

    /// <summary>
    /// Wie <see cref="Parse(string, Dictionary{string, string[]})"/>. Schluessel, die mehrfach
    /// vorkommen, werden zusaetzlich in <paramref name="duplicates"/> gesammelt (falls nicht null).
    /// </summary>
    public static void Parse(string text, Dictionary<string, string[]> into, List<string> duplicates)
    {
        if (string.IsNullOrEmpty(text)) return;
        text = text.TrimStart('﻿');
        var fields = new List<string>();
        int i = 0;
        bool firstRow = true;
        while (i < text.Length)
        {
            ReadRow(text, ref i, fields);

            string key = fields[0].Trim();
            if (key.Length == 0 || key.StartsWith("#")) continue;
            if (firstRow)
            {
                firstRow = false;
                if (IsHeader(key)) continue;
            }

            if (duplicates != null && into.ContainsKey(key)) duplicates.Add(key);
            string de = fields.Count > 1 ? Unescape(fields[1]) : "";
            string en = fields.Count > 2 ? Unescape(fields[2]) : "";
            into[key] = new[] { de, en };
        }
    }

    // Liest eine Zeile ab Position i in fields (mindestens ein Feld)
    // und setzt i hinter das Zeilenende.
    private static void ReadRow(string text, ref int i, List<string> fields)
    {
        fields.Clear();
        while (true)
        {
            fields.Add(ReadField(text, ref i));
            if (i < text.Length && text[i] == ';') { i++; continue; }
            break;
        }

        // Zeilenende ueberspringen
        if (i < text.Length && text[i] == '\r') i++;
        if (i < text.Length && text[i] == '\n') i++;
    }

    // Liest ein Feld bis zum naechsten ; oder Zeilenende. In "..." duerfen ; und
    // Zeilenumbrueche stehen, "" ist ein Anfuehrungszeichen; was nach dem schliessenden
    // Anfuehrungszeichen bis zum Feldende folgt, wird ignoriert.
    private static string ReadField(string text, ref int i)
    {
        int n = text.Length;
        var sb = new StringBuilder();
        if (i < n && text[i] == '"')
        {
            i++;
            while (i < n)
            {
                if (text[i] == '"')
                {
                    if (i + 1 < n && text[i + 1] == '"') { sb.Append('"'); i += 2; continue; }
                    i++;
                    break;
                }
                sb.Append(text[i++]);
            }
            while (i < n && text[i] != ';' && text[i] != '\n' && text[i] != '\r') i++;
        }
        else
        {
            while (i < n && text[i] != ';' && text[i] != '\n' && text[i] != '\r') sb.Append(text[i++]);
        }
        return sb.ToString();
    }

    // Erste Zeile darf eine Kopfzeile sein (Key / Schluessel / Schlüssel)
    private static bool IsHeader(string key)
    {
        string k = key.ToLowerInvariant();
        return k == "key" || k == "schluessel" || k == "schlüssel";
    }

    private static string Unescape(string s) => s.Replace("\\n", "\n");
}
