using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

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

    /// <summary>Alle Schlüssel der Tabelle (für Editor-Werkzeuge).</summary>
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
        Parse(asset.text, table);
    }

    // ---------- CSV ----------
    public static void Parse(string text, Dictionary<string, string[]> into)
    {
        if (string.IsNullOrEmpty(text)) return;
        text = text.TrimStart('﻿');
        var fields = new List<string>();
        int i = 0, n = text.Length;
        bool firstRow = true;
        while (i < n)
        {
            fields.Clear();
            // eine Zeile lesen (Felder koennen in "..." stehen)
            while (true)
            {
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
                fields.Add(sb.ToString());
                if (i < n && text[i] == ';') { i++; continue; }
                break;
            }
            // Zeilenende ueberspringen
            if (i < n && text[i] == '\r') i++;
            if (i < n && text[i] == '\n') i++;

            if (fields.Count == 0) continue;
            string key = fields[0].Trim();
            if (key.Length == 0 || key.StartsWith("#")) continue;
            if (firstRow) { firstRow = false; if (key.ToLowerInvariant() == "key" || key.ToLowerInvariant() == "schluessel" || key.ToLowerInvariant() == "schlüssel") continue; }

            string de = fields.Count > 1 ? Unescape(fields[1]) : "";
            string en = fields.Count > 2 ? Unescape(fields[2]) : "";
            into[key] = new[] { de, en };
        }
    }

    private static string Unescape(string s) => s.Replace("\\n", "\n");
}
