using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// =====================================
// CONTROLS-UEBERSICHT IM SETTINGS-MENUE
// =====================================
// Zeigt alle belegbaren Aktionen mit ihrer aktuellen Taste.
// Klick (oder Enter) auf eine Taste -> "Press a key..." -> naechste gedrueckte
// Taste wird uebernommen. ESC bricht ab. Ist die Taste schon vergeben,
// werden die beiden Belegungen getauscht. Fest belegte Tasten (1-9 fuer die
// Antwortauswahl) werden abgelehnt, die Zeile zeigt dann "Fest belegt".
// Waehrend auf eine Taste gewartet wird, ist die Menue-Navigation per
// Tastatur aus, damit z. B. Enter oder eine Pfeiltaste nur belegt wird.

/// <summary>Liste der belegbaren Aktionen im Settings-Menue mit Umbelegen per Tastendruck.</summary>
public class ControlsMenu : MonoBehaviour
{
    [Serializable]
    public class Row
    {
        public GameAction action;
        public Button keyButton;
        public TextMeshProUGUI keyText;
    }

    [SerializeField] private List<Row> rows = new List<Row>();
    [SerializeField] private Button resetButton;

    [Header("Farben")]
    [SerializeField] private Color normalKeyColor = new Color(0.85f, 0.25f, 0.25f, 1f);
    [SerializeField] private Color listeningKeyColor = new Color(1f, 0.85f, 0.85f, 1f);

    private static KeyCode[] allKeys;

    private Row listeningRow;
    private int listenStartFrame;
    private int restoreNavigationFrame = -1;

    /// <summary>
    /// Wahr, solange auf einen Tastendruck gewartet wird
    /// (andere Skripte koennen das abfragen, z. B. um ESC zu ignorieren).
    /// </summary>
    public static bool IsRebinding { get; private set; }

    private void Awake()
    {
        if (allKeys == null)
            allKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));

        foreach (Row row in rows)
        {
            Row r = row;
            if (r.keyButton != null)
                r.keyButton.onClick.AddListener(() => StartListening(r));
        }

        if (resetButton != null)
            resetButton.onClick.AddListener(ResetControls);
    }

    private void OnEnable()
    {
        InputBindings.OnBindingsChanged += RefreshAll;
        Loc.OnLanguageChanged += RefreshAll;
        RefreshAll();
    }

    private void OnDisable()
    {
        InputBindings.OnBindingsChanged -= RefreshAll;
        Loc.OnLanguageChanged -= RefreshAll;
        StopListening();

        // Menue zu: Navigation sofort wieder einschalten (Update laeuft jetzt nicht mehr)
        SetUiNavigation(true);
        restoreNavigationFrame = -1;
    }

    // ==================================================
    // NEU BELEGEN
    // ==================================================

    private void StartListening(Row row)
    {
        StopListening();

        listeningRow = row;
        listenStartFrame = Time.frameCount;
        IsRebinding = true;
        restoreNavigationFrame = -1;
        SetUiNavigation(false);

        if (row.keyText != null)
        {
            row.keyText.text = Loc.Get("ui.settings.press_key");
            row.keyText.color = listeningKeyColor;
        }
    }

    private void StopListening()
    {
        if (listeningRow == null)
            return;

        Row row = listeningRow;
        listeningRow = null;
        IsRebinding = false;
        RefreshRow(row);

        // Erst im naechsten Frame wieder einschalten: sonst loest das Enter,
        // das gerade belegt wurde, im selben Frame noch einen Klick auf die Taste aus.
        restoreNavigationFrame = Time.frameCount + 1;
    }

    private void Update()
    {
        if (restoreNavigationFrame >= 0 && Time.frameCount >= restoreNavigationFrame)
        {
            restoreNavigationFrame = -1;
            SetUiNavigation(true);
        }

        if (listeningRow == null)
            return;

        // Den Klick, der das Warten gestartet hat, nicht mitzaehlen
        if (Time.frameCount <= listenStartFrame)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            StopListening();
            return;
        }

        KeyCode key = PressedKey();
        if (key == KeyCode.None)
            return;

        if (InputBindings.IsReserved(key))
        {
            ShowReserved(listeningRow);
            return;
        }

        GameAction action = listeningRow.action;
        StopListening();
        InputBindings.SetKey(action, key); // loest RefreshAll aus
    }

    // Die in diesem Frame gedrueckte Taste (Controller-Tasten zaehlen nicht)
    private static KeyCode PressedKey()
    {
        foreach (KeyCode key in allKeys)
        {
            if (key == KeyCode.None || key == KeyCode.Escape)
                continue;

            // Controller-Tasten ueberspringen
            if (key >= KeyCode.JoystickButton0)
                continue;

            if (Input.GetKeyDown(key))
                return key;
        }
        return KeyCode.None;
    }

    // Fest belegte Taste gedrueckt: Hinweis zeigen und weiter auf eine andere Taste warten
    private void ShowReserved(Row row)
    {
        if (row.keyText != null)
            row.keyText.text = Loc.Get("ui.settings.key_reserved");
    }

    private static void SetUiNavigation(bool on)
    {
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = on;
    }

    // ==================================================
    // ANZEIGE
    // ==================================================

    private void ResetControls()
    {
        StopListening();
        InputBindings.ResetToDefaults();
    }

    private void RefreshAll()
    {
        foreach (Row row in rows)
        {
            if (row != listeningRow)
                RefreshRow(row);
        }
    }

    private void RefreshRow(Row row)
    {
        if (row.keyText == null)
            return;

        row.keyText.text = InputBindings.GetKeyName(row.action);
        row.keyText.color = normalKeyColor;
    }
}
