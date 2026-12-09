using TMPro;
using UnityEngine;

// =====================================================
// SPIELER-SEITE DER INTERAKTION
// Liegt auf dem Spieler. Schaut, worauf die Kamera zeigt,
// zeigt den Hinweis ("[E] Tanken") und löst Interact() aus.
// =====================================================
public class PlayerInteractor : MonoBehaviour
{
    public Camera playerCamera;
    public float reach = 2.8f;
    // Taste kommt jetzt aus InputBindings (Settings > Controls)
    public TextMeshProUGUI promptText;

    private WorldInteractable current;
    private bool holding;

    // Fester Puffer für den Blick-Raycast (RaycastAll legt jeden Frame ein neues Array an)
    private readonly RaycastHit[] hits = new RaycastHit[32];

    // Hinweistext nur neu zusammenbauen, wenn sich etwas ändert
    // (vorher entstanden jeden Frame neue Strings, solange man auf etwas schaut)
    private string cachedRaw;
    private int cachedPercent = -2;
    private string cachedText;

    void OnEnable()
    {
        InputBindings.OnBindingsChanged += ClearPromptCache;
        Loc.OnLanguageChanged += ClearPromptCache;
    }

    void Update()
    {
        if (playerCamera == null)
        {
            SetTarget(null);
            return;
        }

        SetTarget(FindTarget());
        if (current == null) return;

        if (current.holdDuration <= 0f)
        {
            ShowPrompt(current.GetPrompt(), -1f);
            if (InputBindings.GetDown(GameAction.Interact)) current.Interact(gameObject);
            return;
        }

        // E halten
        if (InputBindings.Get(GameAction.Interact))
        {
            holding = true;
            current.holdProgress = Mathf.Clamp01(current.holdProgress + Time.deltaTime / current.holdDuration);
            current.OnHold(current.holdProgress);
            ShowPrompt(current.GetPrompt(), current.holdProgress);
            if (current.holdProgress >= 1f)
            {
                holding = false;
                var t = current;
                t.Interact(gameObject);
                t.holdProgress = 0f;
            }
        }
        else
        {
            if (holding) { holding = false; current.OnHoldReleased(); if (!current.keepHoldProgress) current.holdProgress = 0f; }
            ShowPrompt(current.GetPrompt(), current.holdProgress > 0f ? current.holdProgress : -1f);
        }
    }

    private WorldInteractable FindTarget()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        int count = Physics.RaycastNonAlloc(ray, hits, reach, ~0, QueryTriggerInteraction.Collide);
        float best = float.MaxValue;
        WorldInteractable found = null;
        for (int i = 0; i < count; i++)
        {
            var h = hits[i];
            if (h.collider.transform.IsChildOf(transform)) continue;
            var wi = h.collider.GetComponentInParent<WorldInteractable>();
            if (wi == null)
            {
                // ein fester (nicht-Trigger) Collider ohne Interaktion verdeckt alles dahinter
                if (!h.collider.isTrigger && h.distance < best) { best = h.distance; found = null; }
                continue;
            }
            if (!wi.enabled || !wi.CanInteract(gameObject)) continue;
            if (h.distance < best) { best = h.distance; found = wi; }
        }
        return found;
    }

    private void SetTarget(WorldInteractable t)
    {
        if (t == current) { if (t == null) HidePrompt(); return; }
        if (current != null && holding) { current.OnHoldReleased(); holding = false; }
        current = t;
        if (current == null) HidePrompt();
    }

    // progress < 0 = ohne Fortschrittsbalken
    private void ShowPrompt(string raw, float progress)
    {
        if (promptText == null) return;
        int percent = progress < 0f ? -1 : Mathf.RoundToInt(progress * 100f);
        if (cachedText == null || percent != cachedPercent || !string.Equals(raw, cachedRaw))
        {
            cachedRaw = raw;
            cachedPercent = percent;
            string s = percent < 0 ? raw : raw + "\n<size=80%>" + Bar(progress) + "</size>";
            cachedText = InputBindings.FormatPrompt(s);
        }
        if (promptText.text != cachedText) promptText.text = cachedText;
        if (!promptText.gameObject.activeSelf) promptText.gameObject.SetActive(true);
    }

    // Tastenbelegung oder Sprache geändert -> Hinweistext neu bauen
    private void ClearPromptCache() => cachedText = null;

    private void HidePrompt()
    {
        if (promptText != null && promptText.gameObject.activeSelf) promptText.gameObject.SetActive(false);
    }

    private static string Bar(float t)
    {
        int n = 20, f = Mathf.RoundToInt(t * n);
        return "[" + new string('|', f) + new string('.', n - f) + "] " + Mathf.RoundToInt(t * 100f) + "%";
    }

    void OnDisable()
    {
        InputBindings.OnBindingsChanged -= ClearPromptCache;
        Loc.OnLanguageChanged -= ClearPromptCache;
        if (current != null && holding) current.OnHoldReleased();
        holding = false;
        current = null;
        HidePrompt();
    }
}
