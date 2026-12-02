using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// =====================================================
// EINHEITLICHE AUFGABEN-ANZEIGE (oben links, in jeder Szene gleich)
//   AUFGABEN
//   Das Licht einschalten
//   Den Boden wischen (1/3)
// Aufgaben werden ueber Schluessel aus der Texttabelle gesetzt,
// dadurch wechseln sie mit der Sprache sofort mit.
//   TaskHud.Show("task.s2.refuel");
//   TaskHud.Show("task.s1.floor", 1, 3);
//   TaskHud.ShowList(liste);  /  TaskHud.Clear();
// =====================================================
public class TaskHud : MonoBehaviour
{
    public struct Task
    {
        public string key;
        public int current;
        public int total;
        public Task(string key, int current = -1, int total = -1)
        {
            this.key = key; this.current = current; this.total = total;
        }
    }

    public static TaskHud Instance { get; private set; }

    public TMP_Text header;
    public TMP_Text lines;
    [LocKey] public string headerKey = "ui.tasks.header";

    private readonly List<Task> tasks = new List<Task>();
    private readonly StringBuilder sb = new StringBuilder();

    void Awake()
    {
        Instance = this;
        Render();
    }

    void OnEnable() => Loc.OnLanguageChanged += Render;
    void OnDisable() => Loc.OnLanguageChanged -= Render;
    void OnDestroy() { if (Instance == this) Instance = null; }

    // ---------- statische Kurzformen ----------
    public static void Show(string key, int current = -1, int total = -1)
    {
        if (Instance != null) Instance.SetTasks(new List<Task> { new Task(key, current, total) });
    }

    public static void ShowList(List<Task> list)
    {
        if (Instance != null) Instance.SetTasks(list);
    }

    public static void Clear()
    {
        if (Instance != null) Instance.SetTasks(null);
    }

    // ---------------------------------------------------
    public void SetTasks(List<Task> list)
    {
        tasks.Clear();
        if (list != null)
            foreach (var t in list) if (!string.IsNullOrEmpty(t.key)) tasks.Add(t);
        Render();
    }

    private void Render()
    {
        bool any = tasks.Count > 0;
        if (header != null && header.gameObject.activeSelf != any) header.gameObject.SetActive(any);
        if (lines != null && lines.gameObject.activeSelf != any) lines.gameObject.SetActive(any);
        if (!any) return;

        if (header != null) header.text = Loc.Get(headerKey).ToUpperInvariant();
        sb.Clear();
        for (int i = 0; i < tasks.Count; i++)
        {
            var t = tasks[i];
            if (i > 0) sb.Append('\n');
            sb.Append(Loc.Get(t.key));
            if (t.total > 0)
                sb.Append(" (").Append(Mathf.Clamp(t.current, 0, t.total)).Append('/').Append(t.total).Append(')');
        }
        if (lines != null) lines.text = sb.ToString();
    }
}
