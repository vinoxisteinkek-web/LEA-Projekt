using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// =====================================================
// REITER IM SETTINGS-MENUE
// Sound | Tastenbelegung | Maus | Sprache
// Immer nur eine Seite sichtbar. Beim Oeffnen ist der erste Reiter aktiv.
// =====================================================
public class SettingsTabs : MonoBehaviour
{
    [Serializable]
    public class Tab
    {
        public Button button;
        public TMP_Text label;
        public GameObject page;
    }

    public List<Tab> tabs = new List<Tab>();
    public int defaultTab = 0;
    public Color activeColor = new Color32(0xC5, 0x19, 0x19, 0xFF);
    public Color inactiveColor = new Color32(0x8C, 0x85, 0x85, 0xFF);
    [Tooltip("Farbe eines nicht aktiven Reiters, solange die Maus darüber ist")]
    public Color hoverColor = new Color32(0xD1, 0xC7, 0xC7, 0xFF);

    public int Current { get; private set; } = -1;

    void Awake()
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            int index = i;
            Tab tab = tabs[i];
            if (tab.button == null) continue;
            tab.button.onClick.AddListener(() => Select(index));

            // Hover: nicht aktive Reiter werden heller
            var trigger = tab.button.GetComponent<EventTrigger>();
            if (trigger == null) trigger = tab.button.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerEnter, () => { if (Current != index) SetLabelColor(tab, hoverColor); });
            AddTrigger(trigger, EventTriggerType.PointerExit, () => SetLabelColor(tab, Current == index ? activeColor : inactiveColor));
        }
    }

    private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    private static void SetLabelColor(Tab tab, Color color)
    {
        if (tab.label != null) tab.label.color = color;
    }

    void OnEnable() => Select(defaultTab);

    public void Select(int index)
    {
        if (tabs.Count == 0) return;
        index = Mathf.Clamp(index, 0, tabs.Count - 1);
        Current = index;
        for (int i = 0; i < tabs.Count; i++)
        {
            bool on = i == index;
            if (tabs[i].page != null && tabs[i].page.activeSelf != on) tabs[i].page.SetActive(on);
            if (tabs[i].label != null) tabs[i].label.color = on ? activeColor : inactiveColor;
        }
    }
}
