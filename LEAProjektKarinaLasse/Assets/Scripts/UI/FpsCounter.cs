using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ============================================================
// FPS-ANZEIGE (nur zum Testen)
// ------------------------------------------------------------
// F3 blendet oben rechts FPS und Millisekunden pro Frame ein/aus.
// Beim Spielstart ist die Anzeige immer aus (wird nicht gespeichert).
//
// Im Build gibt es die Anzeige nur, wenn die .exe mit dem
// Startparameter -fps gestartet wird (z. B. per Verknuepfung:
// "...\Black Creek True Story.exe" -fps). Ohne -fps wird das Objekt
// gar nicht erst erzeugt -> normale Spieler koennen sie nicht nutzen.
// Im Editor geht F3 immer.
//
// Solange die Anzeige an ist, ist die FPS-Begrenzung aus
// FrameRateSettings aufgehoben, damit man die echten FPS sieht.
// Beim Ausblenden wird die Begrenzung wiederhergestellt.
// ============================================================
public class FpsCounter : MonoBehaviour
{
    private const KeyCode ToggleKey = KeyCode.F3;
    private const string LaunchArg = "-fps";
    private const float RefreshInterval = 0.5f; // Sekunden zwischen zwei Aktualisierungen

    private GameObject canvasObject;
    private TextMeshProUGUI label;
    private bool visible;

    private int frames;
    private float elapsed;

    // Werte vor dem Einblenden, damit die Begrenzung danach wieder stimmt
    private int savedTargetFrameRate;
    private int savedVSyncCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (!IsAllowed()) return;
        var go = new GameObject("[FpsCounter]");
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        go.AddComponent<FpsCounter>();
    }

    private static bool IsAllowed()
    {
        if (Application.isEditor) return true;
        foreach (string arg in Environment.GetCommandLineArgs())
            if (string.Equals(arg, LaunchArg, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    private void Awake()
    {
        BuildUI();
        canvasObject.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(ToggleKey) && CanToggle())
            SetVisible(!visible);

        if (!visible) return;

        // unscaled, damit es auch im Pausemenue (timeScale = 0) stimmt
        frames++;
        elapsed += Time.unscaledDeltaTime;
        if (elapsed < RefreshInterval) return;

        float fps = frames / elapsed;
        float ms = elapsed * 1000f / frames;
        label.text = string.Format(CultureInfo.CurrentCulture, "{0:0} FPS | {1:0.0} ms", fps, ms);
        frames = 0;
        elapsed = 0f;
    }

    // F3 nicht nutzen, wenn das Steuerungsmenue gerade auf eine neue Taste wartet
    // oder eine Spielaktion auf F3 liegt (dann hat die Aktion Vorrang).
    private static bool CanToggle()
    {
        if (ControlsMenu.IsRebinding) return false;
        foreach (GameAction action in InputBindings.AllActions)
            if (InputBindings.GetKeyFor(action) == ToggleKey)
                return false;
        return true;
    }

    private void SetVisible(bool show)
    {
        if (show == visible) return;
        visible = show;
        canvasObject.SetActive(show);

        if (show)
        {
            savedTargetFrameRate = Application.targetFrameRate;
            savedVSyncCount = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1; // unbegrenzt
            frames = 0;
            elapsed = 0f;
            label.text = "-- FPS";
        }
        else
        {
            RestoreFrameLimit();
        }
    }

    private void RestoreFrameLimit()
    {
        QualitySettings.vSyncCount = savedVSyncCount;
        Application.targetFrameRate = savedTargetFrameRate;
    }

    private void OnDestroy()
    {
        if (visible) RestoreFrameLimit();
    }

    private void BuildUI()
    {
        canvasObject = new GameObject("FpsCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000; // ueber allem, auch ueber dem Ladebildschirm (1000)

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject textObject = new GameObject("FpsText");
        textObject.transform.SetParent(canvasObject.transform, false);
        label = textObject.AddComponent<TextMeshProUGUI>();
        label.fontSize = 24;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.TopRight;
        label.raycastTarget = false;
        label.outlineWidth = 0.2f; // dunkler Rand, damit es auch auf hellem Grund lesbar bleibt
        label.outlineColor = new Color32(0, 0, 0, 255);

        RectTransform rt = label.rectTransform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-12f, -8f);
        rt.sizeDelta = new Vector2(400f, 40f);
    }
}
