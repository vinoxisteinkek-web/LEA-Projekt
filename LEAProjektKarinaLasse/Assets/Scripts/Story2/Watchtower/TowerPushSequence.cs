using System.Collections;
using UnityEngine;

// =====================================================
// STORY 2 - ENDE: DER KILLER SCHUBST DEN SPIELER VOM TOWER
// Wird von WatchtowerStory "scharf geschaltet" (Arm), nachdem die
// Kabine untersucht wurde. Betritt der Spieler dann das obere
// Treppenpodest (pushZone):
//   1. Spieler eingefroren (redet Jacob noch, erst ausreden lassen)
//   2. Jacob dreht sich ruckartig um -> der Killer steht direkt hinter ihm
//   3. Killer packt zu und stößt ihn übers Geländer
//   4. Sturz (Kamera fällt rückwärts, Blick auf den Killer oben)
//   5. Aufprall -> Schwarzbild -> Story 2 abgeschlossen -> Hauptmenü
// =====================================================
public class TowerPushSequence : MonoBehaviour
{
    [Header("Referenzen")]
    public WatchtowerStory story;
    public GameObject player;
    public Transform playerCamera;
    [Tooltip("Bereich auf dem oberen Treppenpodest (Trigger-BoxCollider)")]
    public BoxCollider pushZone;

    [Header("Killer")]
    public GameObject killer;
    public Animator killerAnimator;
    [Tooltip("Hier steht der Killer, wenn der Spieler sich umdreht (hinter dem Spieler)")]
    public Transform killerPoint;
    [Tooltip("So dicht steht der Killer hinter dem Spieler (Meter)")]
    public float killerDistance = 0.95f;
    public float killerEyeHeight = 1.7f;

    [Header("Sound")]
    public AudioSource audioSource;
    [Tooltip("Geräusch hinter dem Spieler (leer = keins)")]
    public AudioClip creakSound;
    [Tooltip("Schreck-Sound, wenn man den Killer sieht")]
    public AudioClip stingSound;
    [Tooltip("Stoß")]
    public AudioClip pushSound;
    [Tooltip("Schrei beim Fallen")]
    public AudioClip fallScream;
    [Tooltip("Aufprall unten")]
    public AudioClip impactSound;

    [Header("Timing")]
    [Tooltip("Kurze Pause, bevor Jacob sich umdreht")]
    public float turnDelay = 0.15f;
    [Tooltip("Dauer der Drehung (klein = ruckartig)")]
    public float turnDuration = 0.18f;
    [Tooltip("Überschwingen am Ende der Drehung: 0 = keins, 1,5 = ca. 8 %")]
    [Range(0f, 2.5f)] public float turnOvershoot = 1.5f;
    public float stareDuration = 0.9f;

    [Header("Sturz")]
    public float pushSpeed = 2.6f;
    public float pushUpSpeed = 2.6f;
    public float gravity = 9.81f;
    public float holdBlackSeconds = 3f;

    [Header("Danach")]
    public string menuScene = SceneNames.Menu;

    [Header("Demo-Ende (Text auf Schwarz vor dem Menü)")]
    public bool showDemoEnd = true;
    [LocKey] public string demoEndTitle = "ui.demo.title";
    [LocKey] public string demoEndSubtitle = "ui.demo.thanks";
    [Tooltip("Rote Zeile darunter, leer = keine")]
    [LocKey] public string demoEndTeaser = "ui.demo.teaser";
    [Tooltip("So lange bleibt die Karte stehen (oder bis eine Taste gedrückt wird)")]
    public float demoEndSeconds = 9f;

    public bool IsRunning => running;

    private bool armed, running;

    void Start()
    {
        if (killer != null) killer.SetActive(false);
    }

    public void Arm() => armed = true;

    void Update()
    {
        if (!armed || running || player == null || pushZone == null) return;
        // Pivot des Spielers liegt unter dem Boden -> etwas höher prüfen
        Vector3 p = player.transform.position + Vector3.up * 1.0f;
        if (pushZone.bounds.Contains(p))
        {
            running = true;
            StartCoroutine(Sequence());
        }
    }

    private IEnumerator Sequence()
    {
        Freeze();
        story?.HideTask();

        // Redet Jacob noch (z. B. über den letzten Gegenstand)? Erst ausreden lassen
        while (story != null && story.IsTalking) yield return null;

        // 1) optional: Geräusch hinter dem Spieler (creakSound leer = still)
        Play(creakSound);
        yield return new WaitForSeconds(turnDelay);

        // 2) Killer steht hinter ihm, Kamera dreht sich um
        // dicht hinter den Spieler stellen (Richtung KillerPoint, höchstens killerDistance entfernt)
        Vector3 pFlat = player.transform.position; pFlat.y = killerPoint.position.y;
        Vector3 toPoint = killerPoint.position - pFlat;
        Vector3 killerPos = pFlat + toPoint.normalized * Mathf.Min(toPoint.magnitude, killerDistance);
        Vector3 toPlayer = player.transform.position - killerPos; toPlayer.y = 0f;
        killer.transform.SetPositionAndRotation(killerPos, Quaternion.LookRotation(toPlayer.normalized));
        killer.SetActive(true);

        Vector3 eye = killerPos + Vector3.up * killerEyeHeight;
        Quaternion from = playerCamera.rotation;
        Quaternion to = Quaternion.LookRotation(eye - playerCamera.position);
        bool stung = false;
        for (float t = 0f; t < turnDuration; t += Time.deltaTime)
        {
            float k = SnapEase(t / turnDuration, turnOvershoot);
            playerCamera.rotation = Quaternion.SlerpUnclamped(from, to, k);
            if (!stung && k > 0.6f) { stung = true; Play(stingSound); }
            yield return null;
        }
        playerCamera.rotation = to;
        yield return new WaitForSeconds(stareDuration);

        // 3) Packen + Stoß
        if (killerAnimator != null) killerAnimator.SetTrigger("Grab");
        Vector3 pushDir = playerCamera.position - eye; pushDir.y = 0f; pushDir.Normalize();
        Vector3 lungeFrom = killer.transform.position;
        Vector3 lungeTo = lungeFrom + pushDir * 0.5f;
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            killer.transform.position = Vector3.Lerp(lungeFrom, lungeTo, t / 0.25f);
            yield return null;
        }
        Play(pushSound);

        // 4) Sturz: Kamera löst sich vom Spieler und fällt rückwärts
        playerCamera.SetParent(null, true);
        Vector3 pos = playerCamera.position;
        float groundY = GroundY(pos + pushDir * 4f, pos.y);
        Vector3 vel = pushDir * pushSpeed + Vector3.up * pushUpSpeed;
        Play(fallScream);
        float roll = 0f;
        while (pos.y > groundY + 0.35f)
        {
            vel += Vector3.down * gravity * Time.deltaTime;
            pos += vel * Time.deltaTime;
            playerCamera.position = pos;

            // Killer schaut hinterher, Kamera schaut zu ihm hoch
            Vector3 look = pos - killer.transform.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) killer.transform.rotation = Quaternion.Slerp(killer.transform.rotation, Quaternion.LookRotation(look), 5f * Time.deltaTime);
            roll += 40f * Time.deltaTime;
            playerCamera.rotation = Quaternion.LookRotation(killer.transform.position + Vector3.up * killerEyeHeight - pos) * Quaternion.Euler(0f, 0f, roll);
            yield return null;
        }

        // 5) Aufprall -> sofort schwarz, Umgebungsgeräusche aus
        if (story != null && story.blackScreen != null)
        {
            story.blackScreen.gameObject.SetActive(true);
            story.blackScreen.alpha = 1f;
        }
        foreach (var src in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (src != audioSource) src.Stop();
        Play(impactSound);
        yield return new WaitForSeconds(holdBlackSeconds);

        StoryProgress.CompleteStory2();
        if (showDemoEnd) yield return DemoEndCard();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneLoader.Load(menuScene);
    }

    // =================================
    // DEMO-ENDE: Text auf Schwarz, dann Hauptmenü
    // =================================
    private IEnumerator DemoEndCard()
    {
        var go = new GameObject("DemoEndCard", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(CanvasGroup));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900; // unter dem Ladebildschirm (1000)
        var scaler = go.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;
        var group = go.GetComponent<CanvasGroup>();
        group.alpha = 0f;

        var bg = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        bg.transform.SetParent(go.transform, false);
        var br = (RectTransform)bg.transform;
        br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
        bg.GetComponent<UnityEngine.UI.Image>().color = Color.black;

        TMPro.TextMeshProUGUI Line(string text, float size, float y, float alpha, TMPro.FontStyles style)
        {
            var t = new GameObject("Text", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            t.transform.SetParent(go.transform, false);
            var r = (RectTransform)t.transform;
            r.anchorMin = new Vector2(0f, 0.5f); r.anchorMax = new Vector2(1f, 0.5f);
            r.anchoredPosition = new Vector2(0f, y); r.sizeDelta = new Vector2(0f, size * 1.6f);
            var tmp = t.GetComponent<TMPro.TextMeshProUGUI>();
            tmp.text = Loc.Get(text); tmp.fontSize = size; tmp.fontStyle = style;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 1f, 1f, alpha);
            tmp.characterSpacing = 8f;
            return tmp;
        }
        Line(demoEndTitle, 64, 60f, 1f, TMPro.FontStyles.Bold);
        Line(demoEndSubtitle, 30, -20f, 0.75f, TMPro.FontStyles.Normal);
        var teaser = Line(demoEndTeaser, 24, -110f, 0f, TMPro.FontStyles.Italic);
        var hint = Line("ui.demo.continue", 18, -440f, 0f, TMPro.FontStyles.Normal);

        // einblenden
        for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) { group.alpha = t / 1.5f; yield return null; }
        group.alpha = 1f;
        // Teaser etwas später
        for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) { teaser.color = new Color(0.8f, 0.15f, 0.15f, t / 1.5f); yield return null; }

        // warten: Taste oder Zeit
        float shown = 0f;
        while (shown < demoEndSeconds)
        {
            shown += Time.unscaledDeltaTime;
            if (shown > 2f) hint.color = new Color(1f, 1f, 1f, Mathf.Min(0.45f, (shown - 2f) * 0.5f));
            if (shown > 2f && Input.anyKeyDown && !Input.GetKeyDown(KeyCode.Escape)) break;
            yield return null;
        }
        // SceneLoader deckt den Wechsel mit Schwarz ab, die Karte verschwindet mit der Szene
    }

    // schnell los, kurz übers Ziel hinaus, dann einrasten (ruckartiges Umdrehen)
    private static float SnapEase(float x, float overshoot)
    {
        x = Mathf.Clamp01(x);
        float c3 = overshoot + 1f;
        float t = x - 1f;
        return 1f + c3 * t * t * t + overshoot * t * t;
    }

    private void Play(AudioClip clip)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
    }

    private void Freeze()
    {
        foreach (var b in player.GetComponentsInChildren<Behaviour>())
            if (b is PlayerController || b is CameraController || b is PlayerInteractor || b is PickupItem)
            {
                if (b is PlayerInteractor pi && pi.promptText != null) pi.promptText.gameObject.SetActive(false);
                b.enabled = false;
            }
        var rb = player.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic) rb.linearVelocity = Vector3.zero;
    }

    // Boden an der Stelle, wo der Spieler aufkommt (Tower-Teile weiter oben ignorieren)
    private float GroundY(Vector3 around, float fromY)
    {
        float y = 0f, best = float.MaxValue;
        foreach (var h in Physics.RaycastAll(new Vector3(around.x, fromY, around.z), Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(player.transform)) continue;
            if (h.point.y > fromY - 3f) continue;
            if (h.distance < best) { best = h.distance; y = h.point.y; }
        }
        return y;
    }
}
