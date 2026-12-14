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
// Der aktive Reiter ist rot UND unterstrichen (nicht nur an der Farbe
// erkennbar, wichtig bei Rot-Gruen-Schwaeche). Mit der Tastatur ausgewaehlte
// Reiter sehen aus wie beim Maus-Hover.
// =====================================================

/// <summary>Reiterleiste der Settings: zeigt immer genau eine Seite.</summary>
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
    [Tooltip("Farbe eines nicht aktiven Reiters, solange die Maus darüber ist oder er per Tastatur ausgewählt ist")]
    public Color hoverColor = new Color32(0xD1, 0xC7, 0xC7, 0xFF);

    /// <summary>Index des aktiven Reiters (-1 vor dem ersten Oeffnen).</summary>
    public int Current { get; private set; } = -1;

    // Zustand pro Reiter fuer die Farbe
    private bool[] hovered;
    private bool[] selected;

    void Awake()
    {
        hovered = new bool[tabs.Count];
        selected = new bool[tabs.Count];

        for (int i = 0; i < tabs.Count; i++)
        {
            int index = i;
            Tab tab = tabs[i];
            if (tab.button == null) continue;
            tab.button.onClick.AddListener(() => Select(index));

            // Hover und Tastatur-Auswahl: nicht aktive Reiter werden heller
            var trigger = tab.button.GetComponent<EventTrigger>();
            if (trigger == null) trigger = tab.button.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerEnter, () => { hovered[index] = true; RefreshTab(index); });
            AddTrigger(trigger, EventTriggerType.PointerExit, () => { hovered[index] = false; RefreshTab(index); });
            AddTrigger(trigger, EventTriggerType.Select, () => { selected[index] = true; RefreshTab(index); });
            AddTrigger(trigger, EventTriggerType.Deselect, () => { selected[index] = false; RefreshTab(index); });
        }
    }

    private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    void OnEnable() => Select(defaultTab);

    void OnDisable()
    {
        // Beim naechsten Oeffnen steht die Maus nicht mehr ueber einem Reiter
        if (hovered == null) return;
        for (int i = 0; i < hovered.Length; i++) hovered[i] = false;
    }

    /// <summary>Macht den Reiter mit diesem Index aktiv und zeigt seine Seite.</summary>
    public void Select(int index)
    {
        if (tabs.Count == 0) return;
        index = Mathf.Clamp(index, 0, tabs.Count - 1);
        Current = index;
        for (int i = 0; i < tabs.Count; i++)
        {
            bool on = i == index;
            if (tabs[i].page != null && tabs[i].page.activeSelf != on) tabs[i].page.SetActive(on);
            RefreshTab(i);
        }
    }

    // Farbe und Unterstreichung eines Reiters aus seinem Zustand
    private void RefreshTab(int index)
    {
        TMP_Text label = tabs[index].label;
        if (label == null) return;

        bool active = index == Current;
        bool focused = (hovered != null && hovered[index]) || (selected != null && selected[index]);

        label.color = active ? activeColor : (focused ? hoverColor : inactiveColor);

        if (active) label.fontStyle |= FontStyles.Underline;
        else label.fontStyle &= ~FontStyles.Underline;
    }
}
