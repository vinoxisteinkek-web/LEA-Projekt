using UnityEngine;

/// <summary>
/// Aufgaben in der HouseScene (Story 1). Leitet an die einheitliche
/// Aufgaben-Anzeige (TaskHud) weiter. 'task' ist ein Schluessel aus der Texttabelle.
/// </summary>
public class HouseTaskUI : MonoBehaviour
{
    /// <summary>Zeigt die aktuelle Aufgabe an.</summary>
    public void ShowTask(string task) => TaskHud.Show(task);

    /// <summary>Blendet die Aufgaben aus.</summary>
    public void HideTask() => TaskHud.Clear();
}
