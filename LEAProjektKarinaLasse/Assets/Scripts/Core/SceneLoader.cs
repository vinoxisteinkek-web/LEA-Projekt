using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================
// SZENEN LADEN MIT LADEBILDSCHIRM
// =====================================
// Statt SceneManager.LoadScene("X") einfach SceneLoader.Load(SceneNames.X) aufrufen.
// Laedt die Szene im Hintergrund (asynchron), zeigt solange einen
// schwarzen Bildschirm mit "Loading..." und blendet danach weich aus.
// Der Ladebildschirm wird komplett per Code erzeugt – kein Prefab noetig.

/// <summary>Laedt Szenen asynchron mit Ladebildschirm.</summary>
public static class SceneLoader
{
    private static bool isLoading;

    /// <summary>Wahr, solange eine Szene geladen wird (z. B. damit das Pausemenue nicht aufgeht).</summary>
    public static bool IsLoading => isLoading;

    /// <summary>
    /// Laedt eine Szene mit Ladebildschirm. Namen am besten aus <see cref="SceneNames"/> nehmen.
    /// Steht die Szene nicht in den Build Settings, wird ein Fehler geloggt und stattdessen
    /// das Hauptmenue geladen, statt dass der Ladebildschirm stehen bleibt.
    /// Waehrend eines Ladevorgangs werden weitere Aufrufe ignoriert.
    /// </summary>
    public static void Load(string sceneName)
    {
        if (isLoading)
            return;

        if (!CanLoad(sceneName))
        {
            Debug.LogError("[SceneLoader] Szene \"" + sceneName + "\" steht nicht in den Build Settings. Lade das Hauptmenue.");
            if (sceneName == SceneNames.Menu || !CanLoad(SceneNames.Menu))
                return;
            sceneName = SceneNames.Menu;
        }

        isLoading = true;

        GameObject go = new GameObject("SceneLoader");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<SceneLoaderRunner>().Begin(sceneName);
    }

    private static bool CanLoad(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
    }

    internal static void Finished()
    {
        isLoading = false;
    }

    // Falls das Spiel im Editor neu gestartet wird
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        isLoading = false;
    }
}


/// <summary>Fuehrt einen Ladevorgang aus: Ladebildschirm, asynchrones Laden, Ausblenden.</summary>
public class SceneLoaderRunner : MonoBehaviour
{
    private const float FadeOutDuration = 0.6f;
    private const float DotInterval = 0.4f;

    private CanvasGroup group;
    private TextMeshProUGUI loadingText;
    private float dotTimer;
    private int dots;

    /// <summary>Baut den Ladebildschirm auf und startet das Laden der Szene.</summary>
    public void Begin(string sceneName)
    {
        BuildUI();
        StartCoroutine(LoadRoutine(sceneName));
    }

    private void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // ueber allem anderen

        gameObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.blocksRaycasts = true;

        // Schwarzer Hintergrund
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(transform, false);
        Image img = bg.AddComponent<Image>();
        img.color = Color.black;
        RectTransform bgRect = img.rectTransform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // "Loading..." unten rechts
        GameObject textGO = new GameObject("LoadingText");
        textGO.transform.SetParent(transform, false);
        loadingText = textGO.AddComponent<TextMeshProUGUI>();
        loadingText.text = Loc.Get("ui.loading");
        loadingText.fontSize = 28;
        loadingText.color = new Color(1f, 1f, 1f, 0.7f);
        loadingText.alignment = TextAlignmentOptions.BottomRight;
        loadingText.raycastTarget = false;
        RectTransform tRect = loadingText.rectTransform;
        tRect.anchorMin = new Vector2(1f, 0f);
        tRect.anchorMax = new Vector2(1f, 0f);
        tRect.pivot = new Vector2(1f, 0f);
        tRect.anchoredPosition = new Vector2(-40f, 30f);
        tRect.sizeDelta = new Vector2(400f, 60f);
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        // Einen Frame warten, damit der schwarze Bildschirm sicher sichtbar ist
        yield return null;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            // Sollte nach der Pruefung in SceneLoader.Load nicht vorkommen – trotzdem nie haengen bleiben
            Debug.LogError("[SceneLoader] Laden von \"" + sceneName + "\" konnte nicht gestartet werden.");
            Time.timeScale = 1f;
            SceneLoader.Finished();
            Destroy(gameObject);
            yield break;
        }

        while (!op.isDone)
        {
            TickLoadingText();
            yield return null;
        }

        // Neue Szene ist da – Zeit wieder normal laufen lassen
        // (falls waehrend des Ladens pausiert wurde, wuerde die neue Szene sonst einfrieren)
        Time.timeScale = 1f;

        // kurz warten, bis sie sich eingerichtet hat
        yield return null;
        yield return null;

        yield return FadeOut();

        SceneLoader.Finished();
        Destroy(gameObject);
    }

    // Punkte hinter "Loading" animieren (unabhaengig von Time.timeScale, z. B. aus dem Pausemenue)
    private void TickLoadingText()
    {
        dotTimer += Time.unscaledDeltaTime;
        if (dotTimer <= DotInterval)
            return;

        dotTimer = 0f;
        dots = (dots + 1) % 4;
        loadingText.text = Loc.Get("ui.loading") + new string('.', dots);
    }

    private IEnumerator FadeOut()
    {
        loadingText.gameObject.SetActive(false);

        float time = 0f;
        while (time < FadeOutDuration)
        {
            time += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01(time / FadeOutDuration);
            yield return null;
        }
    }
}
