using System.Collections;
using UnityEngine;

// =====================================================
// JUMPSCARE AN DER SUPERMARKT-TOILETTE (Story 1)
// Nach dem Timeskip steht ein Fremder in der Toilette.
// Öffnet der Spieler die Tür: Stinger + Kamera-Wackeln
// (wie beim Cashier an der Tankstelle), der Spieler ist
// kurz eingefroren und schaut ihn an. Er schreit ihn an
// (NpcTalk-Zeilen) und geht dann zur Ladentür raus.
// Passiert nur einmal.
// =====================================================
public class ToiletJumpscare : MonoBehaviour
{
    public DoorInteraction toiletDoor;
    [Tooltip("Der Fremde: braucht StoreCustomer (Weg nach draußen = pathOut) und NpcTalk (seine Sätze)")]
    public StoreCustomer stranger;

    [Header("Sound")]
    public AudioSource sfxSource;
    [Tooltip("Jumpscare-Stinger (Stinger.wav)")]
    public AudioClip stingerSound;
    [Range(0f, 1f)] public float stingerVolume = 1f;
    [Tooltip("Sein Schrei (optional)")]
    public AudioClip shoutSound;
    [Range(0f, 1f)] public float shoutVolume = 0.8f;

    [Header("Spieler")]
    [Tooltip("Spieler kann sich während des Anschreiens nicht bewegen")]
    public bool freezePlayer = true;
    [Tooltip("Wie schnell der Blick zum Fremden schnellt")]
    public float lookAtTime = 0.15f;

    [Header("Kamera-Wackeln (wie beim Cashier)")]
    public float shakeDuration = 0.7f;
    public float shakePosition = 0.12f;
    public float shakeRotation = 6f;
    public float shakeFrequency = 30f;

    [Tooltip("Sekunden nach dem Schreck, bis er losschreit")]
    public float pauseBeforeTalking = 0.5f;
    [Tooltip("Sekunden nach dem Anschreien, bis er losläuft")]
    public float leaveDelay = 0.4f;

    public bool Armed { get; private set; }
    private bool done;
    private PlayerLock playerLock;

    // Kamera-Wackeln
    private Transform playerCamera;
    private float shakeTime = -1f, shakeLength;
    private Vector3 appliedPos;
    private Quaternion appliedRot = Quaternion.identity;
    private bool shakeApplied;

    void Start()
    {
        if (toiletDoor != null) toiletDoor.OnOpened += OnDoorOpened;
        if (stranger != null && !Armed) stranger.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (toiletDoor != null) toiletDoor.OnOpened -= OnDoorOpened;
    }

    void OnDisable()
    {
        RemoveShake();
        if (playerLock != null) { playerLock.Unlock(); playerLock = null; }
    }

    // Ab jetzt wartet der Fremde in der Toilette
    public void Arm()
    {
        if (done) return;
        Armed = true;
        if (stranger != null)
        {
            stranger.gameObject.SetActive(true);
            var talk = stranger.GetComponent<NpcTalk>();
            if (talk != null) talk.allowPlayerInteract = false;
        }
    }

    private void OnDoorOpened()
    {
        if (!Armed || done || stranger == null) return;
        done = true;
        StartCoroutine(Scare());
    }

    private IEnumerator Scare()
    {
        var pc = FindFirstObjectByType<PlayerController>();

        // 1) Spieler einfrieren, Blick schnellt zum Fremden
        if (freezePlayer)
        {
            playerLock = new PlayerLock();
            playerLock.Lock();
            if (playerLock.Look != null) playerCamera = playerLock.Look._camera;
        }
        else if (pc != null)
        {
            var cam = pc.GetComponentInChildren<Camera>();
            if (cam != null) playerCamera = cam.transform;
        }

        // Fremder dreht sich sofort zum Spieler
        if (pc != null)
        {
            Vector3 d = pc.transform.position - stranger.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) stranger.transform.rotation = Quaternion.LookRotation(d);
        }

        // 2) Schreck: Stinger + Schrei + starkes Wackeln
        if (sfxSource != null && stingerSound != null) sfxSource.PlayOneShot(stingerSound, stingerVolume);
        if (sfxSource != null && shoutSound != null) sfxSource.PlayOneShot(shoutSound, shoutVolume);
        StartShake(shakeDuration);

        if (playerLock != null)
            yield return StartCoroutine(playerLock.TurnTowards(HeadPoint(), lookAtTime));

        yield return new WaitForSeconds(pauseBeforeTalking);

        // 3) Anschreien
        var talk = stranger.GetComponent<NpcTalk>();
        if (talk != null)
        {
            talk.Speak(pc != null ? pc.transform : null);
            yield return null;
            while (talk.IsTalking) yield return null;
        }

        // 4) Spieler wieder frei, Fremder geht raus
        if (playerLock != null) { playerLock.Unlock(); playerLock = null; }

        yield return new WaitForSeconds(leaveDelay);
        stranger.LeaveNow();
    }

    // Kopfhöhe des Fremden (Animator-Knochen, sonst Renderer-Oberkante)
    private Vector3 HeadPoint()
    {
        var anim = stranger.GetComponent<Animator>();
        if (anim != null && anim.isHuman)
        {
            var head = anim.GetBoneTransform(HumanBodyBones.Head);
            if (head != null) return head.position;
        }
        var r = stranger.GetComponentInChildren<Renderer>();
        if (r != null) return new Vector3(r.bounds.center.x, r.bounds.max.y - 0.15f, r.bounds.center.z);
        return stranger.transform.position + Vector3.up * 1.7f;
    }

    // =================================
    // KAMERA-WACKELN
    // Wird in LateUpdate draufgerechnet und im nächsten Update
    // wieder abgezogen -> verstellt die Kamera nicht dauerhaft.
    // =================================
    private void StartShake(float duration)
    {
        shakeLength = duration; shakeTime = 0f;
    }

    void Update()
    {
        RemoveShake();
    }

    void LateUpdate()
    {
        if (shakeTime < 0f || playerCamera == null) return;

        shakeTime += Time.deltaTime;
        float t = shakeTime / Mathf.Max(0.01f, shakeLength);
        if (t >= 1f) { shakeTime = -1f; return; }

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

        playerCamera.localPosition += appliedPos;
        playerCamera.localRotation *= appliedRot;
        shakeApplied = true;
    }

    private void RemoveShake()
    {
        if (!shakeApplied || playerCamera == null) return;
        playerCamera.localPosition -= appliedPos;
        playerCamera.localRotation *= Quaternion.Inverse(appliedRot);
        shakeApplied = false;
    }
}
