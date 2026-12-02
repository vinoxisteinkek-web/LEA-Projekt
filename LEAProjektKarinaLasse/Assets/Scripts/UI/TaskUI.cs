using System.Collections.Generic;
using UnityEngine;

// =====================================================
// AUFGABEN IM SUPERMARKT (Story 1)
// Merkt sich, welche Aufgaben gerade offen sind, und zeigt sie
// ueber die einheitliche Aufgaben-Anzeige (TaskHud) an.
// Die Texte stehen in der Texttabelle (task.s1.*).
// =====================================================
public class TaskUI : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private PlayerController player;

    [Header("Task Amounts")]
    [SerializeField] private int maxDirt = 3;
    [SerializeField] private int maxPuddles = 3;
    [SerializeField] private int maxTrash = 3;

    private bool lightTaskActive;
    private bool taskListActive;
    private bool radioOnTaskActive;
    private bool mainTasksActive;
    private bool radioOffTaskActive;
    private bool lightOffTaskActive;
    private bool goHomeTaskActive;
    private string extraTaskKey;

    private readonly List<TaskHud.Task> list = new List<TaskHud.Task>();

    private void Start()
    {
        // Erste Aufgabe
        ShowLightTask();
    }

    // =====================================
    // ANZEIGE
    // =====================================

    private void Refresh()
    {
        list.Clear();
        if (lightTaskActive) list.Add(new TaskHud.Task("task.s1.lights_on"));
        if (taskListActive) list.Add(new TaskHud.Task("task.s1.read_note"));
        if (radioOnTaskActive) list.Add(new TaskHud.Task("task.s1.radio_on"));
        if (!string.IsNullOrEmpty(extraTaskKey)) list.Add(new TaskHud.Task(extraTaskKey));
        if (mainTasksActive && player != null)
        {
            list.Add(new TaskHud.Task("task.s1.dust", player.dirtCount, maxDirt));
            list.Add(new TaskHud.Task("task.s1.floor", player.puddleCount, maxPuddles));
            list.Add(new TaskHud.Task("task.s1.trash", player.trashCount, maxTrash));
        }
        if (radioOffTaskActive) list.Add(new TaskHud.Task("task.s1.radio_off"));
        if (lightOffTaskActive) list.Add(new TaskHud.Task("task.s1.lights_off"));
        if (goHomeTaskActive) list.Add(new TaskHud.Task("task.s1.drive_home"));
        TaskHud.ShowList(list);
    }

    // =====================================
    // LICHT AN
    // =====================================

    public void ShowLightTask()
    {
        lightTaskActive = true;
        Refresh();
    }

    public void CompleteLightTask()
    {
        lightTaskActive = false;
        ShowTaskListTask();
    }

    // =====================================
    // BOSS-NOTIZ
    // =====================================

    private void ShowTaskListTask()
    {
        taskListActive = true;
        Refresh();
    }

    public void CompleteTaskListTask()
    {
        taskListActive = false;
        Refresh();
    }

    // =====================================
    // RADIO AN
    // =====================================

    public void ShowRadioOnTask()
    {
        radioOnTaskActive = true;
        Refresh();
    }

    public void CompleteRadioOnTask()
    {
        radioOnTaskActive = false;
        Refresh();
    }

    // =====================================
    // HAUPTAUFGABEN (Staub, Boden, Muell)
    // =====================================

    public void ShowMainTasks()
    {
        mainTasksActive = true;
        UpdateTasks();
    }

    public void UpdateTasks()
    {
        if (player == null || !mainTasksActive)
            return;

        if (AreAllTasksComplete())
        {
            mainTasksActive = false;
            ShowRadioOffTask();
        }
        Refresh();
    }

    public bool AreAllTasksComplete()
    {
        if (player == null)
            return false;

        return player.dirtCount >= maxDirt &&
               player.puddleCount >= maxPuddles &&
               player.trashCount >= maxTrash;
    }

    // =====================================
    // RADIO AUS
    // =====================================

    public void ShowRadioOffTask()
    {
        if (!AreAllTasksComplete() || radioOffTaskActive)
            return;

        radioOffTaskActive = true;
        Refresh();
    }

    public void CompleteRadioOffTask()
    {
        radioOffTaskActive = false;
        ShowLightOffTask();
    }

    // =====================================
    // LICHT AUS
    // =====================================

    public void ShowLightOffTask()
    {
        if (lightOffTaskActive)
            return;

        lightOffTaskActive = true;
        Refresh();
    }

    public void CompleteLightOffTask()
    {
        lightOffTaskActive = false;
        Refresh();
        // Danach: Tür abschließen (StoryManagerStore), dann "Nach Hause fahren"
    }

    // =====================================
    // ZUSATZ-AUFGABE (eine Zeile, Schluessel aus der Texttabelle)
    // =====================================

    public void ShowExtraTask(string key)
    {
        extraTaskKey = key;
        Refresh();
    }

    public void HideExtraTask()
    {
        extraTaskKey = null;
        Refresh();
    }

    // =====================================
    // NACH HAUSE
    // =====================================

    public void ShowGoHomeTask()
    {
        goHomeTaskActive = true;
        Refresh();
    }

    public void CompleteGoHomeTask()
    {
        if (!goHomeTaskActive)
            return;

        goHomeTaskActive = false;
        Refresh();
    }
}
