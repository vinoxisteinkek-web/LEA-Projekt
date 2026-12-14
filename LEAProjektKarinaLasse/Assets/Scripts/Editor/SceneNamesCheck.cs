using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// =====================================
// PRUEFUNG DER SZENENNAMEN (nur Editor)
// =====================================
// Prueft nach jedem Kompilieren, ob alle Namen aus SceneNames als aktive
// Szene in den Build Settings stehen. So faellt eine umbenannte Szene sofort
// auf und nicht erst beim Szenenwechsel im Spiel.
// Von Hand: Menue Tools > Szenennamen pruefen.
[InitializeOnLoad]
internal static class SceneNamesCheck
{
    static SceneNamesCheck()
    {
        EditorApplication.delayCall += () => Check(false);
    }

    [MenuItem("Tools/Szenennamen pruefen")]
    private static void CheckFromMenu() => Check(true);

    private static void Check(bool logSuccess)
    {
        var inBuild = new HashSet<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled)
                inBuild.Add(Path.GetFileNameWithoutExtension(scene.path));
        }

        int missing = 0;
        foreach (FieldInfo field in typeof(SceneNames).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!field.IsLiteral)
                continue;

            string name = (string)field.GetRawConstantValue();
            if (inBuild.Contains(name))
                continue;

            missing++;
            Debug.LogWarning("[SceneNames] Szene \"" + name + "\" (SceneNames." + field.Name
                + ") fehlt in den Build Settings oder ist dort deaktiviert.");
        }

        if (missing == 0 && logSuccess)
            Debug.Log("[SceneNames] Alle Szenennamen stehen in den Build Settings.");
    }
}
