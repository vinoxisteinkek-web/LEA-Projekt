using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================
// ZAHLENWERT NEBEN EINEM SLIDER
// Auf ein TextMeshPro-Objekt neben dem Slider legen und den Slider zuweisen.
// - Percent01:        Slider 0 bis 1 als Prozent ("80 %")
// - PercentOfDefault: Prozent vom Standardwert, z. B. Mausempfindlichkeit
//                     200 = 100 %, Spanne 50-400 = 25-200 %
// Das Format kommt aus der Texttabelle (ui.settings.percent: "{0} %" / "{0}%").
// =====================================================

/// <summary>Zeigt den Wert eines Sliders als Prozentzahl an.</summary>
[RequireComponent(typeof(TMP_Text))]
public class SliderValueLabel : MonoBehaviour
{
    /// <summary>Wie der Slider-Wert in Prozent umgerechnet wird.</summary>
    public enum Format
    {
        Percent01,
        PercentOfDefault
    }

    public Slider slider;
    public Format format = Format.Percent01;

    [Tooltip("Nur fuer PercentOfDefault: dieser Slider-Wert entspricht 100 %")]
    public float defaultValue = GameSettings.DefaultSensitivity;

    private TMP_Text text;
    private float shownValue = float.NaN;

    private void Awake() => text = GetComponent<TMP_Text>();

    private void OnEnable()
    {
        Loc.OnLanguageChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => Loc.OnLanguageChanged -= Refresh;

    // Auch SetValueWithoutNotify (z. B. beim Oeffnen des Menues) soll ankommen,
    // deshalb wird der Wert hier verglichen statt auf onValueChanged zu hoeren.
    private void Update()
    {
        if (slider != null && slider.value != shownValue)
            Refresh();
    }

    /// <summary>Zeigt den aktuellen Wert des Sliders an.</summary>
    public void Refresh()
    {
        if (text == null || slider == null)
            return;

        shownValue = slider.value;
        text.text = Loc.Get("ui.settings.percent", Mathf.RoundToInt(ToPercent(shownValue)));
    }

    private float ToPercent(float value)
    {
        if (format == Format.PercentOfDefault)
            return defaultValue > 0f ? value / defaultValue * 100f : 0f;

        return value * 100f;
    }
}
