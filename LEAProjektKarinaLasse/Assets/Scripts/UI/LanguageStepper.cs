using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================
// SPRACHWAEHLER   ◁  Deutsch  ▷
// Klick auf einen Pfeil wechselt sofort die Sprache.
// Die Sprache steht immer in ihrer eigenen Sprache da.
// =====================================================
public class LanguageStepper : MonoBehaviour
{
    public Button leftButton;
    public Button rightButton;
    public TMP_Text valueText;

    void Awake()
    {
        if (leftButton != null) leftButton.onClick.AddListener(() => Loc.Step(-1));
        if (rightButton != null) rightButton.onClick.AddListener(() => Loc.Step(1));
    }

    void OnEnable()
    {
        Loc.OnLanguageChanged += Refresh;
        Refresh();
    }

    void OnDisable() => Loc.OnLanguageChanged -= Refresh;

    private void Refresh()
    {
        if (valueText != null) valueText.text = Loc.LanguageName(Loc.Current);
    }
}
