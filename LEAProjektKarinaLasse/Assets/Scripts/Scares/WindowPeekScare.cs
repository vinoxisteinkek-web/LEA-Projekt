using System.Collections;
using UnityEngine;

// =====================================================
// KILLER AM FENSTER (kurzer Jumpscare, ca. 1 s)
//  Arm() schaltet scharf (per UnityEvent,
//    Tankstelle: CashierInteractable -> onPaid,
//    Supermarkt: StoryManagerStore -> onRadioTurnedOff).
//
//  Modus "Seitlich reinschauen" (standStill = aus, Tankstelle):
//    Sobald das Fenster im Bild ist, lehnt er sich von der Seite ins
//    Fenster (Sound + Ruckler), hält kurz und geht wieder hinter die Wand.
//  Modus "Steht am Fenster" (standStill = an, Supermarkt):
//    Er steht ab Arm() still in der Fenster-Pose. Erst wenn der Spieler
//    ihn wirklich sehen kann (im Bild + freie Sichtlinie), kommen Sound
//    und Ruckler – und während des Rucklers ist er plötzlich weg.
//
// Nach 'duration' ist alles vorbei (Killer weg, Sound aus). Läuft nur einmal.
// =====================================================
public class WindowPeekScare : MonoBehaviour
{
    [Header("Killer")]
    [Tooltip("Killer-Modell (Kind-Objekt). Ist bis zum Auftritt ausgeblendet.")]
    public GameObject killer;
    [Tooltip("Pose hinter der Wand (nur für 'Seitlich reinschauen')")]
    public Transform hiddenPose;
    [Tooltip("Pose am / im Fenster")]
    public Transform peekPose;
    [Tooltip("An: steht still am Fenster und verschwindet beim Ruckler. Aus: schaut seitlich rein und zieht sich zurück.")]
    public bool standStill = false;

    [Header("Ablauf (Sekunden)")]
    [Tooltip("Wartezeit nach Arm()")]
    public float delay = 0.35f;
    [Tooltip("Gesamtdauer – danach ist er weg und der Sound aus")]
    public float duration = 1.0f;
    [Tooltip("So schnell lehnt er sich ins Fenster (nur seitlich)")]
    public float inTime = 0.1f;
    [Tooltip("So lange braucht er am Ende zurück hinter die Wand (nur seitlich)")]
    public float outTime = 0.35f;
    [Tooltip("So lange nach dem Schreck verschwindet er (nur 'steht still')")]
    public float despawnAfter = 0.2f;

    [Header("Auslösen")]
    [Tooltip("Gleich beim Start scharf (nur zum Testen)")]
    public bool armOnStart = false;
    [Tooltip("Punkt, der im Bild sein muss (leer = Kopf in der Fenster-Pose)")]
    public Transform viewPoint;
    [Tooltip("Bildrand, der nicht zählt (Anteil der Bildbreite/-höhe)")]
    [Range(0f, 0.4f)] public float screenMargin = 0.05f;
    [Tooltip("So lange (s) wartet er nach Arm() auf einen Blick, danach verfällt er (0 = unbegrenzt)")]
    public float armedTimeout = 8f;
    [Tooltip("Sichtlinie prüfen: zwischen Kamera und Kopf darf nichts sein")]
    public bool requireLineOfSight = false;
    [Tooltip("Collider, durch die man durchsieht (z. B. die Scheibe)")]
    public Collider[] seeThrough;
    [Tooltip("Sichtblocker ohne Collider (z. B. Aufsteller auf der Theke)")]
    public Renderer[] occluders;
    [Tooltip("Scheibe (Z-Achse zeigt nach draußen). Steht der Spieler auf seiner Seite, wird der Jumpscare abgebrochen.")]
    public Transform windowPlane;

    [Header("Sound")]
    public AudioSource audioSource;
    public AudioClip scareSound;
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("Stille am Anfang des Sounds überspringen (s)")]
    public float soundStartOffset = 0.08f;
    [Tooltip("Ausblenden am Ende der Dauer (s)")]
    public float fadeOut = 0.15f;

    [Header("Kamera-Ruckler (wie beim Kassierer)")]
    public bool shakeCamera = true;
    public float shakeDuration = 0.6f;
    [Tooltip("So lange (s) bleibt der Ruckler voll stark, erst danach klingt er ab (0 = klingt sofort ab)")]
    public float shakeHold = 0f;
    public float shakePosition = 0.12f;
    public float shakeRotation = 6f;
    public float shakeFrequency = 30f;

    [Header("Licht (optional)")]
    [Tooltip("Kleines Licht, damit man ihn hinter der Scheibe erkennt. Ist nur während des Jumpscares an.")]
    public Light peekLight;

    public bool HasPlayed => played;

    private bool armed, played, shown;
    private float armedTime;
    private float peekLightIntensity;

    // Ruckler
    private Transform shakeCam;
    private float shakeTime = -1f;
    private Vector3 appliedPos;
    private Quaternion appliedRot = Quaternion.identity;
    private bool shakeApplied;

    void Awake()
    {
        if (killer != null) killer.SetActive(false);
        if (peekLight != null)
        {
            peekLightIntensity = peekLight.intensity;
            peekLight.enabled = false;
        }
    }

    void Start()
    {
        if (armOnStart) Arm();
    }

    void OnDisable() => RemoveShake();

    // Scharf schalten (z. B. per UnityEvent)
    public void Arm()
    {
        if (played || killer == null || peekPose == null) return;
        if (!standStill && hiddenPose == null) return;
        armed = true;
        armedTime = Time.time;
    }

    public void Disarm()
    {
        armed = false;
        HideKiller();
    }

    void Update()
    {
        RemoveShake();

        if (!armed || played) return;
        float since = Time.time - armedTime;
        if (since < delay) return;
        if (armedTimeout > 0f && since > delay + armedTimeout) { Disarm(); return; }

        var cam = Camera.main;

        // Spieler steht draußen auf seiner Seite -> abbrechen
        if (cam != null && windowPlane != null && SameSideAsKiller(cam.transform.position)) { Disarm(); return; }

        if (standStill && !shown)
        {
            killer.transform.SetPositionAndRotation(peekPose.position, peekPose.rotation);
            killer.SetActive(true);
            shown = true;
        }

        if (cam == null || !CanSee(cam)) return;

        armed = false;
        played = true;
        StartCoroutine(standStill ? PlayStand(cam) : PlayPeek(cam));
    }

    // ---------- Modus: steht still, verschwindet im Ruckler ----------
    private IEnumerator PlayStand(Camera cam)
    {
        if (peekLight != null) { peekLight.intensity = peekLightIntensity; peekLight.enabled = true; }
        StartSound();
        StartShake(cam);

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (shown && t >= despawnAfter) HideKiller();
            FadeSound(t);
            yield return null;
        }
        Finish();
    }

    // ---------- Modus: schaut seitlich rein ----------
    private IEnumerator PlayPeek(Camera cam)
    {
        Transform k = killer.transform;
        k.SetPositionAndRotation(hiddenPose.position, hiddenPose.rotation);
        killer.SetActive(true);
        shown = true;
        if (peekLight != null)
        {
            peekLight.intensity = 0f;
            peekLight.enabled = true;
        }
        StartSound();
        StartShake(cam);

        float holdEnd = Mathf.Max(inTime, duration - outTime);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float w;
            if (t < inTime)
            {
                float u = t / Mathf.Max(0.01f, inTime);
                w = 1f - (1f - u) * (1f - u);           // schnell rein
            }
            else if (t < holdEnd)
            {
                w = 1f;                                  // kurz halten
            }
            else
            {
                float u = (t - holdEnd) / Mathf.Max(0.01f, duration - holdEnd);
                w = 1f - u * u;                          // zurück hinter die Wand
            }
            k.SetPositionAndRotation(Vector3.Lerp(hiddenPose.position, peekPose.position, w),
                                     Quaternion.Slerp(hiddenPose.rotation, peekPose.rotation, w));
            if (peekLight != null) peekLight.intensity = peekLightIntensity * w;
            FadeSound(t);
            yield return null;
        }
        Finish();
    }

    private void StartSound()
    {
        if (audioSource == null || scareSound == null) return;
        audioSource.clip = scareSound;
        audioSource.loop = false;
        audioSource.volume = volume;
        audioSource.time = Mathf.Clamp(soundStartOffset, 0f, Mathf.Max(0f, scareSound.length - 0.05f));
        audioSource.Play();
    }

    private void FadeSound(float t)
    {
        if (audioSource != null && audioSource.isPlaying && fadeOut > 0f && t > duration - fadeOut)
            audioSource.volume = volume * Mathf.Clamp01((duration - t) / fadeOut);
    }

    private void StartShake(Camera cam)
    {
        if (!shakeCamera || cam == null) return;
        shakeCam = cam.transform;
        shakeTime = 0f;
    }

    private void HideKiller()
    {
        if (killer != null) killer.SetActive(false);
        shown = false;
        if (peekLight != null)
        {
            peekLight.enabled = false;
            peekLight.intensity = peekLightIntensity;
        }
    }

    // weg – zusammen mit dem Sound
    private void Finish()
    {
        HideKiller();
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.volume = volume;
        }
    }

    // ---------- Sichtprüfung ----------
    private Vector3 TargetPoint => viewPoint != null ? viewPoint.position : peekPose.position + peekPose.up * 1.7f;

    private bool CanSee(Camera cam)
    {
        Vector3 p = TargetPoint;
        Vector3 v = cam.WorldToViewportPoint(p);
        if (!(v.z > 0f && v.x > screenMargin && v.x < 1f - screenMargin && v.y > screenMargin && v.y < 1f - screenMargin))
            return false;
        if (!requireLineOfSight) return true;

        Vector3 from = cam.transform.position;
        Vector3 dir = p - from;
        float dist = dir.magnitude;
        if (dist < 0.01f) return true;
        dir /= dist;

        foreach (var h in Physics.RaycastAll(from, dir, dist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (IsSeeThrough(h.collider)) continue;
            if (killer != null && h.collider.transform.IsChildOf(killer.transform)) continue;
            if (h.collider.transform.IsChildOf(cam.transform.root)) continue;   // Spieler selbst
            return false;
        }
        if (occluders != null)
        {
            var ray = new Ray(from, dir);
            foreach (var r in occluders)
                if (r != null && r.enabled && r.gameObject.activeInHierarchy && r.bounds.IntersectRay(ray, out float d) && d < dist)
                    return false;
        }
        return true;
    }

    private bool IsSeeThrough(Collider c)
    {
        if (seeThrough == null) return false;
        foreach (var s in seeThrough) if (s == c) return true;
        return false;
    }

    private bool SameSideAsKiller(Vector3 camPos)
    {
        Vector3 n = windowPlane.forward;
        float k = Vector3.Dot(peekPose.position - windowPlane.position, n);
        float c = Vector3.Dot(camPos - windowPlane.position, n);
        return k * c > 0f;
    }

    // Ruckler: wird nach allen anderen Kamera-Scripts addiert und im nächsten Frame wieder abgezogen
    void LateUpdate()
    {
        if (shakeTime < 0f || shakeCam == null) return;

        shakeTime += Time.deltaTime;
        float total = Mathf.Max(0.01f, shakeDuration);
        if (shakeTime >= total) { shakeTime = -1f; return; }

        // erst 'shakeHold' Sekunden volle Stärke, danach klingt er ab
        float hold = Mathf.Clamp(shakeHold, 0f, total * 0.95f);
        float t = Mathf.Max(0f, shakeTime - hold) / (total - hold);
        float strength = (1f - t) * (1f - t);
        float s = Time.time * shakeFrequency;
        appliedPos = new Vector3(
            (Mathf.PerlinNoise(s, 0f) - 0.5f) * 2f,
            (Mathf.PerlinNoise(0f, s) - 0.5f) * 2f,
            0f) * shakePosition * strength;
        appliedRot = Quaternion.Euler(
            (Mathf.PerlinNoise(s, 10f) - 0.5f) * 2f * shakeRotation * strength,
            (Mathf.PerlinNoise(20f, s) - 0.5f) * 2f * shakeRotation * strength,
            (Mathf.PerlinNoise(s, 30f) - 0.5f) * 2f * shakeRotation * strength);

        shakeCam.localPosition += appliedPos;
        shakeCam.localRotation *= appliedRot;
        shakeApplied = true;
    }

    private void RemoveShake()
    {
        if (!shakeApplied || shakeCam == null) return;
        shakeCam.localPosition -= appliedPos;
        shakeCam.localRotation *= Quaternion.Inverse(appliedRot);
        shakeApplied = false;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (hiddenPose != null && !standStill)
        {
            Gizmos.color = Color.gray;
            Gizmos.DrawLine(hiddenPose.position, hiddenPose.position + hiddenPose.up * 1.8f);
        }
        if (peekPose != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(peekPose.position, peekPose.position + peekPose.up * 1.8f);
            Gizmos.DrawWireSphere(peekPose.position + peekPose.up * 1.7f, 0.15f);
        }
        if (viewPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(viewPoint.position, Vector3.one * 0.25f);
        }
    }
#endif
}
