using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// =====================================================
// AUTO VON CASSY (Story 1): [E] Einsteigen
// Bildschirm wird schwarz, Motor startet, dann geht es
// in die nächste Szene. Im Supermarkt startet das Auto
// stattdessen die Heimfahrt über den StoryManagerStore.
// =====================================================
public class CarTravel : WorldInteractable
{
    public enum Mode { LoadScene, StoreGoHome }

    public Mode mode = Mode.LoadScene;
    [Tooltip("Nur bei LoadScene: Szene, die danach geladen wird")]
    public string sceneName = SceneNames.Supermarket;
    [Tooltip("Aus = man kann (noch) nicht einsteigen")]
    public bool usable = true;
    [Tooltip("Text, wenn man noch nicht einsteigen kann (leer = kein Hinweis)")]
    [LocKey] public string notReadyPrompt = "";

    [Header("Abblenden")]
    public float fadeDuration = 1.5f;
    public float holdBlack = 1.2f;

    [Header("Sounds")]
    public AudioSource audioSource;
    public AudioClip doorSound;
    public AudioClip engineSound;

    private bool busy;

    void Reset() { promptText = "prompt.get_in"; }

    public void SetUsable(bool u) { usable = u; }

    public override bool CanInteract(GameObject p) => !busy && (usable || !string.IsNullOrEmpty(notReadyPrompt));

    public override string GetPrompt() => Loc.Get(usable ? promptText : notReadyPrompt);

    public override void Interact(GameObject p)
    {
        if (busy || !usable) return;
        busy = true;
        StartCoroutine(Drive(p));
    }

    private IEnumerator Drive(GameObject p)
    {
        if (audioSource != null && doorSound != null) audioSource.PlayOneShot(doorSound);

        // Spieler anhalten
        var pc = p.GetComponentInParent<PlayerController>();
        if (pc != null)
        {
            var rb = pc.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;
            pc.enabled = false;
        }

        if (mode == Mode.StoreGoHome)
        {
            if (audioSource != null && engineSound != null) audioSource.PlayOneShot(engineSound);
            if (StoryManagerStore.Instance != null) StoryManagerStore.Instance.ReachedHomeTrigger();
            yield break;
        }

        CanvasGroup fade = CreateFade();
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            fade.alpha = Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }
        fade.alpha = 1f;
        if (audioSource != null && engineSound != null) audioSource.PlayOneShot(engineSound);
        yield return new WaitForSeconds(holdBlack);
        SceneLoader.Load(sceneName);
    }

    private static CanvasGroup CreateFade()
    {
        var go = new GameObject("CarFade");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        var group = go.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        var bg = new GameObject("Black");
        bg.transform.SetParent(go.transform, false);
        var img = bg.AddComponent<Image>();
        img.color = Color.black;
        var r = img.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        return group;
    }
}
