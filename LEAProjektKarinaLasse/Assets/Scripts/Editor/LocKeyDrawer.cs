using UnityEditor;
using UnityEngine;

// Zeigt bei [LocKey]-Feldern unter dem Schluessel den deutschen Text an
// (oder einen Hinweis, wenn der Schluessel in der Tabelle fehlt).
[CustomPropertyDrawer(typeof(LocKeyAttribute))]
public class LocKeyDrawer : PropertyDrawer
{
    private static GUIStyle previewStyle;

    private static GUIStyle PreviewStyle
    {
        get
        {
            if (previewStyle == null)
            {
                previewStyle = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true, richText = false };
                previewStyle.normal.textColor = new Color(0.62f, 0.62f, 0.62f);
            }
            return previewStyle;
        }
    }

    private static string Preview(SerializedProperty property)
    {
        if (property.propertyType != SerializedPropertyType.String) return null;
        string key = property.stringValue;
        if (string.IsNullOrEmpty(key)) return null;
        string de = Loc.GetIn(GameLanguage.German, key);
        if (de == null) return "⚠ Schlüssel fehlt in Texts.csv";
        return "DE: " + de.Replace("\n", " / ");
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float h = EditorGUIUtility.singleLineHeight;
        string p = Preview(property);
        if (p != null)
            h += PreviewStyle.CalcHeight(new GUIContent(p), Mathf.Max(100f, EditorGUIUtility.currentViewWidth - 60f)) + 2f;
        return h;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.String)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }
        var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        EditorGUI.PropertyField(line, property, label);

        string p = Preview(property);
        if (p == null) return;
        var rest = new Rect(position.x + EditorGUIUtility.labelWidth, line.yMax + 1f,
                            position.width - EditorGUIUtility.labelWidth, position.height - line.height - 1f);
        EditorGUI.LabelField(rest, p, PreviewStyle);
    }
}

// Menue: Tabelle nach dem Bearbeiten neu laden
public static class LocMenu
{
    [MenuItem("Tools/Sprache/Texttabelle neu laden")]
    private static void Reload()
    {
        AssetDatabase.Refresh();
        Loc.ReloadTable();
        Debug.Log("[Loc] Texts.csv neu geladen.");
    }

    [MenuItem("Tools/Sprache/Auf Deutsch stellen")]
    private static void SetGerman() => Loc.Current = GameLanguage.German;

    [MenuItem("Tools/Sprache/Auf Englisch stellen")]
    private static void SetEnglish() => Loc.Current = GameLanguage.English;
}

// Tabelle automatisch neu laden, wenn sie gespeichert wurde
public class LocTablePostprocessor : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        foreach (var p in imported)
        {
            if (p.Replace('\\', '/').EndsWith("Resources/Localization/Texts.csv"))
            {
                Loc.ReloadTable();
                break;
            }
        }
    }
}
