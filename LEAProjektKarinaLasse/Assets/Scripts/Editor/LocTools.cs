using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor-Werkzeuge für die Sprachtabelle:
/// prüft alle [LocKey]-Felder in Prefabs und Build-Szenen und meldet Werte,
/// die (noch) kein Schlüssel in Texts.csv sind. Optional werden alte, ausgeschriebene
/// Texte automatisch durch ihren Schlüssel ersetzt.
/// </summary>
public static class LocTools
{
    /// <summary>Optionale Zuordnung alter Texte (Ordner mit ~ wird von Unity nicht importiert).</summary>
    private const string MigrationMap = "Scripts/Editor/LocMigration~/old_map.tsv";

    [MenuItem("Tools/Sprache/Alle Szenen und Prefabs prüfen")]
    private static void ValidateMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Debug.Log(Scan(LoadDefaultMap(), false));
    }

    [MenuItem("Tools/Sprache/Ausgeschriebene Texte auf Schlüssel umstellen")]
    private static void MigrateMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Debug.Log(Scan(LoadDefaultMap(), true));
    }

    /// <summary>Alte Zuordnung, falls vorhanden – sonst nur die Texte aus Texts.csv.</summary>
    private static Dictionary<string, string> LoadDefaultMap()
    {
        var path = Path.Combine(Application.dataPath, MigrationMap);
        return File.Exists(path) ? LoadMap(path) : new Dictionary<string, string>();
    }

    /// <summary>Liest eine Zuordnung "alter Text [TAB] Schlüssel" (\n im Text = Zeilenumbruch).</summary>
    public static Dictionary<string, string> LoadMap(string path)
    {
        var map = new Dictionary<string, string>();
        foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
        {
            var p = line.Split('\t');
            if (p.Length < 2) continue;
            var old = p[0].Replace("\\n", "\n").Replace("\\t", "\t").Replace("\\\\", "\\");
            map[old] = p[1];
            map[Norm(old)] = p[1];
        }
        return map;
    }

    /// <summary>
    /// Geht alle Prefabs (Assets/) und alle Build-Szenen durch.
    /// map != null: alte Texte werden über map bzw. über den Text in der Tabelle auf Schlüssel umgestellt.
    /// write = true: Änderungen werden gespeichert, sonst nur gemeldet.
    /// </summary>
    public static string Scan(Dictionary<string, string> map, bool write)
    {
        Loc.ReloadTable();
        var ctx = new Ctx { map = map, write = write };
        if (map != null)
        {
            foreach (var key in Loc.AllKeys)
                foreach (GameLanguage lang in Enum.GetValues(typeof(GameLanguage)))
                {
                    var txt = Loc.GetIn(lang, key);
                    if (string.IsNullOrEmpty(txt)) continue;
                    txt = Norm(txt);
                    if (!ctx.reverse.ContainsKey(txt)) ctx.reverse[txt] = key;
                }
        }
        foreach (var t in typeof(Loc).Assembly.GetTypes())
            if (typeof(MonoBehaviour).IsAssignableFrom(t) && !t.IsAbstract && HasLocField(t, 0))
                ctx.types.Add(t);

        var report = new StringBuilder();
        report.AppendLine("Sprach-Check: " + ctx.types.Count + " Skripte mit [LocKey]-Feldern" + (write ? " (Änderungen gespeichert)" : ""));

        // Prefabs zuerst (Basis vor Varianten), damit Szenen-Instanzen die neuen Werte erben
        var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => PrefabUtility.GetPrefabAssetType(AssetDatabase.LoadMainAssetAtPath(p)) == PrefabAssetType.Variant ? 1 : 0)
            .ToList();
        foreach (var p in prefabs)
        {
            ctx.Begin();
            var root = PrefabUtility.LoadPrefabContents(p);
            bool dirty = false;
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                dirty |= Process(mb, Path.GetFileName(p), ctx);
            if (dirty && write) PrefabUtility.SaveAsPrefabAsset(root, p);
            PrefabUtility.UnloadPrefabContents(root);
            if (ctx.Touched) report.AppendLine("Prefab " + Path.GetFileName(p) + ": " + ctx.Summary());
        }

        foreach (var bs in EditorBuildSettings.scenes)
        {
            if (!bs.enabled) continue;
            var scene = SceneManager.GetSceneByPath(bs.path);
            bool opened = false;
            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(bs.path, OpenSceneMode.Additive);
                opened = true;
            }
            ctx.Begin();
            bool dirty = false;
            foreach (var r in scene.GetRootGameObjects())
                foreach (var mb in r.GetComponentsInChildren<MonoBehaviour>(true))
                    dirty |= Process(mb, scene.name, ctx);
            if (dirty && write)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            report.AppendLine("Szene " + scene.name + ": " + ctx.Summary());
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }

        report.AppendLine("Gesamt: " + ctx.totalChanged + (write ? " umgestellt, " : " umstellbar, ") + ctx.totalOk + " ok, " + ctx.totalMissing + " ohne Schlüssel");
        if (ctx.problems.Length > 0)
        {
            report.AppendLine("Ohne Schlüssel in Texts.csv:");
            report.Append(ctx.problems);
        }
        return report.ToString();
    }

    // ------------------------------------------------------------------

    private class Ctx
    {
        public Dictionary<string, string> map;
        public readonly Dictionary<string, string> reverse = new Dictionary<string, string>();
        public readonly List<Type> types = new List<Type>();
        public bool write;
        public readonly StringBuilder problems = new StringBuilder();
        public int changed, ok, missing, totalChanged, totalOk, totalMissing;

        public void Begin() { changed = ok = missing = 0; }
        public bool Touched => changed > 0 || missing > 0;
        public string Summary() => changed + (write ? " umgestellt, " : " umstellbar, ") + ok + " ok, " + missing + " ohne Schlüssel";
    }

    private static string Norm(string s) => s.Replace("\r\n", "\n").Trim();

    private static bool Process(MonoBehaviour mb, string where, Ctx ctx)
    {
        if (mb == null) return false;
        var type = mb.GetType();
        if (!ctx.types.Contains(type)) return false;

        var so = new SerializedObject(mb);
        var it = so.GetIterator();
        bool enter = true, dirty = false;
        while (it.Next(enter))
        {
            enter = it.propertyType != SerializedPropertyType.String;
            if (it.propertyType != SerializedPropertyType.String) continue;
            var field = ResolveField(type, it.propertyPath);
            if (field == null || !Attribute.IsDefined(field, typeof(LocKeyAttribute))) continue;

            string value = it.stringValue;
            if (string.IsNullOrEmpty(value)) continue;
            if (Loc.Has(value)) { ctx.ok++; ctx.totalOk++; continue; }

            string key = ctx.map != null ? Lookup(value, ctx) : null;
            if (key != null)
            {
                ctx.changed++; ctx.totalChanged++;
                dirty = true;
                if (ctx.write) it.stringValue = key;
            }
            else
            {
                ctx.missing++; ctx.totalMissing++;
                var shown = value.Replace("\n", "\\n");
                if (shown.Length > 60) shown = shown.Substring(0, 60) + "…";
                ctx.problems.AppendLine("  " + where + " | " + PathOf(mb.transform) + " | " + type.Name + "." + it.propertyPath + " = \"" + shown + "\"");
            }
        }
        if (dirty && ctx.write) so.ApplyModifiedPropertiesWithoutUndo();
        return dirty;
    }

    private static string Lookup(string value, Ctx ctx)
    {
        if (ctx.map.TryGetValue(value, out var key)) return key;
        if (ctx.map.TryGetValue(Norm(value), out key)) return key;
        if (ctx.reverse.TryGetValue(Norm(value), out key)) return key;
        return null;
    }

    private static string PathOf(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    private static FieldInfo FindField(Type t, string name)
    {
        for (; t != null; t = t.BaseType)
        {
            var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (f != null) return f;
        }
        return null;
    }

    /// <summary>Findet das C#-Feld zu einem SerializedProperty-Pfad (auch in Listen/Arrays von Klassen).</summary>
    private static FieldInfo ResolveField(Type type, string propertyPath)
    {
        FieldInfo field = null;
        var current = type;
        foreach (var segment in propertyPath.Replace(".Array.data[", "[").Split('.'))
        {
            var name = segment;
            int bracket = name.IndexOf('[');
            if (bracket >= 0) name = name.Substring(0, bracket);
            field = FindField(current, name);
            if (field == null) return null;
            current = field.FieldType;
            if (bracket >= 0)
            {
                if (current.IsArray) current = current.GetElementType();
                else if (current.IsGenericType) current = current.GetGenericArguments()[0];
            }
        }
        return field;
    }

    private static bool HasLocField(Type t, int depth)
    {
        if (t == null || depth > 4) return false;
        for (var b = t; b != null && b != typeof(MonoBehaviour) && b != typeof(object); b = b.BaseType)
            foreach (var f in b.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (Attribute.IsDefined(f, typeof(LocKeyAttribute))) return true;
                var ft = f.FieldType;
                if (ft.IsArray) ft = ft.GetElementType();
                else if (ft.IsGenericType && ft.GetGenericTypeDefinition() == typeof(List<>)) ft = ft.GetGenericArguments()[0];
                if (ft.Assembly == typeof(Loc).Assembly && !typeof(UnityEngine.Object).IsAssignableFrom(ft)
                    && !ft.IsEnum && ft != t && HasLocField(ft, depth + 1)) return true;
            }
        return false;
    }
}
