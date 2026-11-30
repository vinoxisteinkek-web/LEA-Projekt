using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// =====================================================
// STORY 2 - TEIL 2: DER WATCHTOWER
//  1. Spieler fährt nachts weiter (Auto rollt beim Einblenden)
//  2. Er sieht das rote Auto von der Tankstelle am Straßenrand
//  3. Anhalten -> [E] Aussteigen -> nachsehen, wo der Fahrer ist
//     (vorbeifahren -> Jacob will zurück; weiter weg -> Abblende, Auto steht wieder dort)
//  4. Zaun (Tor mit Kette) -> Loch im Zaun finden -> durch -> Blick wandert am Turm hoch
//  5. Den Tower hinaufsteigen
//  6. Kabine: 3 Dinge untersuchen
//  7. "Ich sollte hier weg" -> runtergehen -> TowerPushSequence
// =====================================================
public class WatchtowerStory : MonoBehaviour
{
    [Header("Objekte")]
    public CarController car;
    public GameObject player;
    public Transform redCar;
    public Transform tower;
    [Tooltip("Ab dieser Höhe über dem Tower-Fuß (Spieler-Pivot) gilt der Spieler als oben auf dem Deck")]
    public float topHeight = 8.4f;
    public TowerPushSequence push;

    [Header("Zaun (Welt-Koordinaten)")]
    public Vector2 fenceMin = new Vector2(-10f, -9f);   // x / z
    public Vector2 fenceMax = new Vector2(10f, 11f);

    [Header("UI")]
    public TextMeshProUGUI dialogueText;
    public TextMeshProUGUI taskText;
    public TextMeshProUGUI promptText;
    public CanvasGroup blackScreen;

    [Header("Stimme")]
    public AudioSource playerVoiceAudioSource;
    public AudioClip playerTalking;

    [Header("Sound Auto")]
    [Tooltip("Autotür fällt zu (beim Aussteigen)")]
    public AudioClip carDoorShutSound;

    [Header("Timing")]
    public float startSpeed = 13f;
    public float startFadeDuration = 2.5f;
    public float spotRedCarDistance = 70f;
    public float stopNearRedCarDistance = 25f;
    [Tooltip("So weit (m) muss man am roten Auto vorbei sein, damit Jacob umkehren will")]
    public float drivePastDistance = 25f;
    [Tooltip("Vorbeigefahren und so weit (m) weg: Abblende, Auto steht wieder am roten Auto")]
    public float returnDistance = 100f;
    [Tooltip("Dort steht das Auto danach: so viele Meter vor dem roten Auto (entlang der Straße)")]
    public float returnStopBefore = 6f;
    public float textSpeed = 0.03f;
    public float dialogueEndDelay = 0.8f;
    [Tooltip("Zusätzliche Lesezeit pro Buchstabe")]
    public float readTimePerChar = 0.02f;

    [Header("Texte (Spieler)")]
    public string[] linesDriving = { "Almost there." };
    public string[] linesSpotRedCar = { "Wait... the red car from the gas station?" };
    public string[] linesAfterExit = { "The hood's still warm... where's the driver?" };
    public string[] linesAtFence = { "Chained shut. There has to be another way in." };
    public string[] linesInsideFence = { "A light up there... maybe the driver went up." };
    public string[] linesOnTop = { "Hello? ...Nobody. But someone was here." };
    public string[] linesDoneExploring = { "I need to get out of here. Now." };
    [Tooltip("Satz, wenn man am roten Auto vorbeifährt")]
    public string[] linesDrivePast = { "I should go investigate the tower. Maybe the driver needs help." };

    [Header("Aufgaben")]
    public string taskStopAtCar = "Am roten Auto anhalten";
    public string taskFindDriver = "Nachsehen, wo der Fahrer ist";
    public string taskFindWayIn = "Einen Weg durch den Zaun finden";
    public string taskClimb = "Den Tower hinaufsteigen";
    public string taskExplore = "Die Kabine untersuchen";
    public string taskLeave = "Den Tower verlassen";
    public int itemsToInspect = 3;

    [Header("Kamerafahrten")]
    [Tooltip("Ziel beim Hochschauen, z. B. das Licht der Wandlampe (leer = Turmspitze)")]
    public Transform towerLight;
    [Tooltip("Blick zum roten Auto: hinschwenken / halten / zurück (Sekunden)")]
    public float redCarLookIn = 0.6f;
    public float redCarLookHold = 1.0f;
    public float redCarLookOut = 0.6f;
    [Tooltip("Turm: zum Fuß schwenken / hochfahren / oben halten / wieder senken (Sekunden)")]
    public float towerPanDuration = 1.0f;
    public float towerTiltDuration = 2.0f;
    public float towerHoldDuration = 1.2f;
    public float towerLowerDuration = 0.8f;
    [Tooltip("Blick danach (Grad): 0 = geradeaus, negativ = nach oben")]
    public float towerEndPitch = 0f;

    [Header("Test")]
    [Tooltip("Zum Testen: startet direkt vor dem Loch im Zaun (ohne Fahrt)")]
    public bool testStartAtFence = false;
    public Transform fenceHole;

    public bool CanInspect { get; private set; }
    public bool IsTalking => speechRunning;

    private int inspected;
    private readonly Queue<string[]> speechQueue = new Queue<string[]>();
    private Coroutine speechRoutine;
    private bool speechRunning;
    private Vector3 roadOrigin, roadDir = Vector3.right;   // Start + Fahrtrichtung (zum Erkennen von Vorbeifahren)
    private readonly List<Behaviour> frozenBehaviours = new List<Behaviour>();
    private float playerPivotHeight = 0.54f;

    void Start()
    {
        if (player != null)
        {
            if (GroundY(player.transform.position, out float gy)) playerPivotHeight = player.transform.position.y - gy;
            player.SetActive(false);
        }
        Hide(dialogueText); Hide(taskText); Hide(promptText);
        if (blackScreen != null) { blackScreen.gameObject.SetActive(true); blackScreen.alpha = 1f; }

        roadOrigin = car.transform.position;
        roadDir = Vector3.ProjectOnPlane(car.transform.forward, Vector3.up).normalized;
        car.controlsEnabled = false;
        car.engineRunning = true;
        car.LowFuelWarning = false;
        car.fuel = 0.95f;
        if (car.driverCamera != null) car.driverCamera.gameObject.SetActive(true);

        StartCoroutine(Sequence());
    }

    // =================================
    // ABLAUF
    // =================================
    private IEnumerator Sequence()
    {
        if (testStartAtFence) yield return TestStart();
        else yield return Drive();
        yield return OnFoot();
    }

    // Test: ohne Fahrt direkt vor dem Zaun starten
    private IEnumerator TestStart()
    {
        car.controlsEnabled = false;
        car.engineRunning = false;
        car.StopImmediately();
        car.transform.SetPositionAndRotation(new Vector3(2f, car.transform.position.y, 25.8f), Quaternion.Euler(0f, 90f, 0f));
        if (car.driverCamera != null) car.driverCamera.gameObject.SetActive(false);
        Vector3 p = (fenceHole != null ? fenceHole.position : redCar.position) + new Vector3(0f, 0f, 3f);
        if (GroundY(p, out float gy)) p.y = gy;
        p.y += playerPivotHeight;
        player.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 180f, 0f));
        player.SetActive(true);
        yield return Fade(1f, 0f, 1f);
    }

    private IEnumerator Drive()
    {
        yield return new WaitForSeconds(0.5f);
        car.SetSpeed(startSpeed);
        yield return Fade(1f, 0f, startFadeDuration);
        car.controlsEnabled = true;

        yield return new WaitForSeconds(2f);
        SayNow(linesDriving);

        // rotes Auto entdecken
        while (Flat(car.transform.position, redCar.position) > spotRedCarDistance) yield return null;
        ShowTask(taskStopAtCar);
        SayNow(linesSpotRedCar);
        yield return LookAtRedCar();

        // anhalten + aussteigen
        bool exited = false, wasNear = false, drovePast = false;
        while (!exited)
        {
            float dist = Flat(car.transform.position, redCar.position);
            bool stopped = Mathf.Abs(car.CurrentSpeed) < 0.5f;
            bool near = dist < stopNearRedCarDistance;
            if (near) wasNear = true;

            // Vorbeigefahren -> Jacob will zurück; noch weiter weg -> Abblende, Auto steht wieder am roten Auto
            float along = Vector3.Dot(car.transform.position - redCar.position, roadDir);
            float alongSpeed = car.CurrentSpeed * Vector3.Dot(car.transform.forward, roadDir);
            if (wasNear && Mathf.Abs(along) > drivePastDistance && along * alongSpeed > 0f && Mathf.Abs(car.CurrentSpeed) > 2f)
            {
                wasNear = false;
                drovePast = true;
                SayNow(linesDrivePast);
            }
            if (drovePast && dist > returnDistance)
            {
                Hide(promptText);
                yield return ReturnToRedCar();
                drovePast = false;
                continue;
            }

            if (stopped && near)
            {
                ShowPrompt(InputBindings.FormatPrompt("[E] Aussteigen"));
                if (InputBindings.GetDown(GameAction.Interact))
                {
                    Hide(promptText);
                    yield return ExitCar();
                    exited = true;
                }
            }
            else if (stopped && Flat(car.transform.position, redCar.position) < stopNearRedCarDistance * 2.5f)
                ShowPrompt("Näher an das rote Auto fahren");
            else Hide(promptText);
            yield return null;
        }

    }

    private IEnumerator OnFoot()
    {
        ShowTask(taskFindDriver);
        yield return new WaitForSeconds(0.6f);
        SayNow(linesAfterExit);

        // Zaun erreichen (oder gleich durchs Loch)
        while (!NearFence() && !InsideFence()) yield return null;
        if (!InsideFence())
        {
            ShowTask(taskFindWayIn);
            SayNow(linesAtFence);
        }

        // durch das Loch
        while (!InsideFence()) yield return null;
        ShowTask(taskClimb);
        yield return LookUpAtTower();   // Kamerafahrt, dabei sagt Jacob linesInsideFence

        // oben angekommen
        while (player.transform.position.y < tower.position.y + topHeight) yield return null;
        CanInspect = true;
        UpdateExploreTask();
        SayNow(linesOnTop);
    }

    // =================================
    // KAMERAFAHRTEN
    // =================================
    // Rotes Auto entdeckt: Jacobs Blick schwenkt kurz hin (er geht vom Gas, die Lenkung geht gerade)
    private IEnumerator LookAtRedCar()
    {
        if (car.driverCamera == null || redCar == null) yield break;
        car.controlsEnabled = false;
        car.LookOverride = true;
        Vector2 start = car.LookAngles;
        Vector3 aim = redCar.position + Vector3.up * 0.8f;
        float total = redCarLookIn + redCarLookHold + redCarLookOut;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            Vector2 target = car.LookAnglesTowards(aim);
            Vector2 a;
            if (t < redCarLookIn) a = Vector2.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, redCarLookIn)));
            else if (t < redCarLookIn + redCarLookHold) a = target;
            else a = Vector2.Lerp(target, Vector2.zero, Mathf.SmoothStep(0f, 1f, (t - redCarLookIn - redCarLookHold) / Mathf.Max(0.01f, redCarLookOut)));
            car.SetLookAngles(a.x, a.y);
            yield return null;
        }
        car.SetLookAngles(0f, 0f);
        car.LookOverride = false;
        car.controlsEnabled = true;
    }

    // Vorbeigefahren und weit weg: Abblende, danach steht das Auto kurz vor dem roten Auto
    private IEnumerator ReturnToRedCar()
    {
        car.controlsEnabled = false;
        yield return Fade(0f, 1f, 0.8f);
        StopSpeech();
        float along = Vector3.Dot(redCar.position - roadOrigin, roadDir) - returnStopBefore;
        car.Teleport(roadOrigin + roadDir * along, Quaternion.LookRotation(roadDir, Vector3.up));
        car.SetLookAngles(0f, 0f);
        yield return new WaitForSeconds(0.4f);
        yield return Fade(1f, 0f, 0.8f);
        car.controlsEnabled = true;
    }

    // Durch den Zaun: Blick schwenkt zum Fuß des Turms, wandert hoch bis zum Licht, dann wieder runter
    private IEnumerator LookUpAtTower()
    {
        var cc = player != null ? player.GetComponentInChildren<CameraController>() : null;
        if (cc == null || tower == null) { SayNow(linesInsideFence); yield break; }

        StopSpeech();
        SetPlayerControl(false);
        Vector3 basePoint = tower.position + Vector3.up * 0.8f;
        Vector3 topPoint = towerLight != null ? towerLight.position : tower.position + Vector3.up * (topHeight + 2.5f);

        // 1) zum Fuß des Turms
        Vector2 start = cc.GetLookAngles();
        Vector2 atBase = cc.AnglesTowards(basePoint);
        for (float t = 0f; t < towerPanDuration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, towerPanDuration));
            cc.SetLookAngles(Mathf.Lerp(start.x, atBase.x, k), Mathf.Lerp(start.y, atBase.y, k));
            yield return null;
        }

        // 2) langsam hoch bis zum Licht, kurz vor oben sagt Jacob seinen Satz
        bool said = false;
        for (float t = 0f; t < towerTiltDuration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, towerTiltDuration));
            Vector2 a = cc.AnglesTowards(Vector3.Lerp(basePoint, topPoint, k));
            cc.SetLookAngles(a.x, a.y);
            if (!said && k > 0.8f) { said = true; SayNow(linesInsideFence); }
            yield return null;
        }
        Vector2 top = cc.AnglesTowards(topPoint);
        cc.SetLookAngles(top.x, top.y);
        if (!said) SayNow(linesInsideFence);

        // 3) oben kurz halten, 4) Blick senkt sich wieder (Richtung Turm)
        yield return new WaitForSeconds(towerHoldDuration);
        for (float t = 0f; t < towerLowerDuration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, towerLowerDuration));
            cc.SetLookAngles(Mathf.Lerp(top.x, towerEndPitch, k), top.y);
            yield return null;
        }
        cc.SetLookAngles(towerEndPitch, top.y);
        SetPlayerControl(true);
    }

    // Steuerung für Kamerafahrten aus/an (wieder an geht nur, was vorher an war)
    private void SetPlayerControl(bool on)
    {
        if (player == null) return;
        if (!on)
        {
            frozenBehaviours.Clear();
            foreach (var b in player.GetComponentsInChildren<Behaviour>())
                if (b.enabled && (b is PlayerController || b is CameraController || b is PlayerInteractor || b is PickupItem))
                {
                    if (b is PlayerInteractor pi && pi.promptText != null) pi.promptText.gameObject.SetActive(false);
                    b.enabled = false;
                    frozenBehaviours.Add(b);
                }
            var rb = player.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic) rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
        else
        {
            foreach (var b in frozenBehaviours) if (b != null) b.enabled = true;
            frozenBehaviours.Clear();
        }
    }

    public void OnInspected(InspectItem item)
    {
        inspected++;
        if (inspected < itemsToInspect)
        {
            UpdateExploreTask();
            SayQueued(item.lines);          // Kommentare laufen immer zu Ende
            return;
        }
        // letzter Gegenstand: Jumpscare sofort scharf (er wartet selbst, bis Jacob ausgeredet hat)
        CanInspect = false;
        ShowTask(taskLeave);
        if (push != null) push.Arm();
        SayQueued(item.lines);
        SayQueued(linesDoneExploring);
    }

    private void UpdateExploreTask() => ShowTask(taskExplore + " (" + inspected + "/" + itemsToInspect + ")");

    private bool InsideFence()
    {
        Vector3 p = player.transform.position;
        return p.x > fenceMin.x + 0.3f && p.x < fenceMax.x - 0.3f && p.z > fenceMin.y + 0.3f && p.z < fenceMax.y - 0.3f;
    }

    private bool NearFence()
    {
        Vector3 p = player.transform.position;
        return p.x > fenceMin.x - 3f && p.x < fenceMax.x + 3f && p.z > fenceMin.y - 3f && p.z < fenceMax.y + 3f;
    }

    private static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

    // =================================
    // AUSSTEIGEN (wie an der Tankstelle)
    // =================================
    private IEnumerator ExitCar()
    {
        car.controlsEnabled = false;
        car.StopImmediately();
        yield return Fade(0f, 1f, 0.6f);
        car.engineRunning = false;

        Vector3 c = car.transform.position;
        float halfWidth = 1.0f, halfLength = 2.6f;
        BoxCollider best = null;
        foreach (var b in car.GetComponents<BoxCollider>())
            if (!b.isTrigger && (best == null || b.size.x * b.size.z > best.size.x * best.size.z)) best = b;
        if (best != null)
        {
            Vector3 wc = car.transform.TransformPoint(best.center);
            c = new Vector3(wc.x, c.y, wc.z);
            halfWidth = best.size.x * car.transform.lossyScale.x * 0.5f;
            halfLength = best.size.z * car.transform.lossyScale.z * 0.5f;
        }
        const float margin = 0.6f;
        Vector3[] candidates =
        {
            c - car.transform.right * (halfWidth + margin),
            c + car.transform.right * (halfWidth + margin),
            c - car.transform.forward * (halfLength + margin),
            c + car.transform.forward * (halfLength + margin)
        };
        Vector3 exitPos = candidates[0];
        foreach (var p in candidates)
            if (!Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.7f, 0.35f, ~0, QueryTriggerInteraction.Ignore)) { exitPos = p; break; }
        if (GroundY(exitPos, out float ey)) exitPos.y = ey;
        exitPos.y += playerPivotHeight;

        if (car.driverCamera != null) car.driverCamera.gameObject.SetActive(false);
        // Blick Richtung rotes Auto / Tower
        Vector3 look = redCar.position - exitPos; look.y = 0f;
        player.transform.SetPositionAndRotation(exitPos, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.Euler(0f, car.transform.eulerAngles.y, 0f));
        player.SetActive(true);
        if (carDoorShutSound != null)
            AudioSource.PlayClipAtPoint(carDoorShutSound, car.transform.position);

        yield return new WaitForSeconds(0.3f);
        yield return Fade(1f, 0f, 1f);
    }

    // =================================
    // TEXT / UI
    // =================================
    // SayNow:    neue Situation -> alter Satz wird abgebrochen, der neue kommt sofort
    // SayQueued: Kommentare (z. B. Gegenstände) -> laufen immer zu Ende, nacheinander
    public void SayNow(string[] lines)
    {
        StopSpeech();
        SayQueued(lines);
    }

    public void SayQueued(string[] lines)
    {
        if (lines == null) return;
        bool any = false;
        foreach (var l in lines) if (!string.IsNullOrEmpty(l)) { any = true; break; }
        if (!any) return;
        speechQueue.Enqueue(lines);
        if (!speechRunning)
        {
            speechRunning = true;
            speechRoutine = StartCoroutine(SpeechLoop());
        }
    }

    public void StopSpeech()
    {
        speechQueue.Clear();
        if (speechRoutine != null) StopCoroutine(speechRoutine);
        speechRoutine = null;
        speechRunning = false;
        if (playerVoiceAudioSource != null) playerVoiceAudioSource.Stop();
        Hide(dialogueText);
    }

    private IEnumerator SpeechLoop()
    {
        while (speechQueue.Count > 0)
        {
            var lines = speechQueue.Dequeue();
            foreach (var l in lines) if (!string.IsNullOrEmpty(l)) yield return SayLine(l);
        }
        speechRunning = false;
        speechRoutine = null;
    }

    // Sprechen und warten, bis Jacob fertig ist
    public IEnumerator Say(string[] lines)
    {
        SayQueued(lines);
        while (speechRunning) yield return null;
    }

    private IEnumerator SayLine(string message)
    {
        if (dialogueText == null) yield break;
        dialogueText.text = message;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.gameObject.SetActive(true);
        if (playerVoiceAudioSource != null && playerTalking != null)
        {
            playerVoiceAudioSource.clip = playerTalking;
            playerVoiceAudioSource.loop = true;
            playerVoiceAudioSource.Play();
        }
        var wait = new WaitForSeconds(textSpeed);
        for (int i = 1; i <= message.Length; i++) { dialogueText.maxVisibleCharacters = i; yield return wait; }
        dialogueText.maxVisibleCharacters = int.MaxValue;
        if (playerVoiceAudioSource != null) playerVoiceAudioSource.Stop();
        yield return new WaitForSeconds(dialogueEndDelay + message.Length * readTimePerChar);
        dialogueText.gameObject.SetActive(false);
    }

    public void ShowTask(string text)
    {
        if (taskText == null) return;
        taskText.text = "Aufgabe:\n<size=80%>" + text + "</size>";
        taskText.gameObject.SetActive(true);
    }

    public void HideTask() => Hide(taskText);

    private void ShowPrompt(string text)
    {
        if (promptText == null) return;
        if (!promptText.gameObject.activeSelf || promptText.text != text)
        {
            promptText.text = text;
            promptText.gameObject.SetActive(true);
        }
    }

    private static void Hide(TextMeshProUGUI t) { if (t != null) t.gameObject.SetActive(false); }

    public IEnumerator Fade(float from, float to, float duration)
    {
        if (blackScreen == null) yield break;
        blackScreen.gameObject.SetActive(true);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            blackScreen.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        blackScreen.alpha = to;
        if (to <= 0f) blackScreen.gameObject.SetActive(false);
    }

    private bool GroundY(Vector3 pos, out float y)
    {
        y = 0f; bool found = false; float best = float.MaxValue;
        foreach (var h in Physics.RaycastAll(pos + Vector3.up * 2.5f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (player != null && h.collider.transform.IsChildOf(player.transform)) continue;
            if (car != null && h.collider.transform.IsChildOf(car.transform)) continue;
            if (h.distance < best) { best = h.distance; y = h.point.y; found = true; }
        }
        return found;
    }
}
