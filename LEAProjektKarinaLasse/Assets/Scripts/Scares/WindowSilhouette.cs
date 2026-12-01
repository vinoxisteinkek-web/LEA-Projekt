using System.Collections;
using UnityEngine;

// =====================================================
// KILLER-SILHOUETTE HINTER EINEM FENSTER (kleiner Jumpscare)
//  1. Arm() schaltet sie scharf (z. B. per UnityEvent,
//     an der Tankstelle: GasStationPayFlow -> onRefueled).
//  2. Steht der Spieler danach im Sichtbereich (viewZone) und schaut
//     ungefähr zum lookTarget, läuft die Figur den Weg (path) ab.
//  3. Am Halte-Punkt (stareAtIndex) bleibt sie stehen und dreht sich
//     zum Spieler. Schaut man weg oder ist die Zeit um, geht sie weiter.
//  4. Am Ende des Wegs (außer Sicht) ist sie weg. Kommt der Spieler
//     näher, geht sie schneller weg. Läuft nur einmal.
// Die Figur am besten mit schwarzem Unlit-Material (= Silhouette).
// Wiederverwendbar für alle Fenster-Sichtungen (Story 1 und 2).
// =====================================================
public class WindowSilhouette : MonoBehaviour
{
    [Header("Figur")]
    [Tooltip("Killer-Figur (Kind-Objekt). Ist bis zum Auftritt ausgeblendet.")]
    public GameObject figure;
    [Tooltip("Animator der Figur (leer = wird in der Figur gesucht)")]
    public Animator animator;
    public string walkState = "Walk";
    public string idleState = "Idle";
    [Tooltip("Laufweg: erster Punkt = Start (am besten verdeckt), letzter Punkt = außer Sicht")]
    public Transform[] path;
    [Tooltip("An diesem Wegpunkt bleibt er stehen und schaut zum Spieler (-1 = letzter Punkt)")]
    public int stareAtIndex = -1;
    [Tooltip("Gehtempo (m/s) – langsam wirkt unheimlicher")]
    public float walkSpeed = 1.0f;
    [Tooltip("Abspieltempo der Geh-Animation (passend zum Gehtempo)")]
    public float walkAnimSpeed = 0.62f;
    [Tooltip("Drehgeschwindigkeit (Grad pro Sekunde)")]
    public float turnSpeed = 240f;

    [Header("Auslösen")]
    [Tooltip("Gleich beim Start scharf (nur zum Testen)")]
    public bool armOnStart = false;
    [Tooltip("Hierhin muss der Spieler ungefähr schauen (leer = erster Wegpunkt)")]
    public Transform lookTarget;
    [Tooltip("So weit (Grad) darf der Blick danebenliegen")]
    public float maxViewAngle = 14f;
    [Tooltip("Optional: Nur wenn die Spieler-Kamera in diesem Kasten steht (leer = überall)")]
    public Transform viewZone;
    public Vector3 viewZoneSize = new Vector3(3f, 4f, 15f);
    [Tooltip("Der Spieler muss mindestens so weit vom lookTarget weg sein (m)")]
    public float minDistance = 9f;
    [Tooltip("So lange (s) wartet sie nach Arm() auf einen Blick, danach verfällt sie (0 = unbegrenzt)")]
    public float armedTimeout = 45f;

    [Header("Stehen bleiben")]
    [Tooltip("So lange bleibt er mindestens stehen und schaut zum Spieler")]
    public float stareTime = 1.2f;
    [Tooltip("Spätestens dann geht er weiter, auch wenn man noch hinschaut")]
    public float maxStareTime = 2.5f;

    [Header("Spieler kommt näher")]
    [Tooltip("Ab dieser Entfernung (m) geht er schneller weg")]
    public float hurryDistance = 11f;
    public float hurrySpeed = 1.8f;
    [Tooltip("Ab dieser Entfernung (m) ist er sofort weg")]
    public float vanishDistance = 5f;

    [Header("Sound (optional, leise)")]
    public AudioSource audioSource;
    [Tooltip("Läuft, wenn er stehen bleibt und sich zum Spieler dreht (leer = still)")]
    public AudioClip stareSound;
    [Range(0f, 1f)] public float stareVolume = 0.3f;

    public bool IsArmed => armed;
    public bool HasPlayed => played;

    private bool armed, played, walking;
    private float armedTime;
    private Renderer[] renderers;
    private readonly Plane[] planes = new Plane[6];

    void Awake()
    {
        if (figure != null)
        {
            if (animator == null) animator = figure.GetComponentInChildren<Animator>(true);
            renderers = figure.GetComponentsInChildren<Renderer>(true);
            figure.SetActive(false);
        }
        if (animator != null) animator.applyRootMotion = false;
    }

    void Start()
    {
        if (armOnStart) Arm();
    }

    // Scharf schalten (z. B. per UnityEvent)
    public void Arm()
    {
        if (played || figure == null || path == null || path.Length == 0 || path[0] == null) return;
        armed = true;
        armedTime = Time.time;
    }

    public void Disarm() => armed = false;

    void Update()
    {
        if (!armed || played) return;
        if (armedTimeout > 0f && Time.time - armedTime > armedTimeout) { armed = false; return; }

        var cam = Camera.main;
        if (cam == null) return;
        if (!InViewZone(cam.transform.position)) return;
        Vector3 target = lookTarget != null ? lookTarget.position : path[0].position + Vector3.up * 1.2f;
        Vector3 toTarget = target - cam.transform.position;
        if (toTarget.magnitude < minDistance) return;
        if (Vector3.Angle(cam.transform.forward, toTarget) > maxViewAngle) return;

        armed = false;
        played = true;
        StartCoroutine(Play());
    }

    private IEnumerator Play()
    {
        int stopAt = (stareAtIndex < 0 || stareAtIndex >= path.Length) ? path.Length - 1 : stareAtIndex;

        figure.transform.position = path[0].position;
        if (path.Length > 1 && path[1] != null)
            figure.transform.rotation = FlatLook(path[1].position - path[0].position, figure.transform.rotation);
        figure.SetActive(true);
        if (animator != null)
        {
            animator.speed = walkAnimSpeed;
            animator.Play(walkState, 0, Random.value);
        }
        walking = true;

        bool hurry = false;
        for (int i = 1; i < path.Length; i++)
        {
            if (path[i] == null) continue;

            // 1) zum nächsten Wegpunkt gehen
            Vector3 goal = path[i].position;
            while ((Flat(goal) - Flat(figure.transform.position)).sqrMagnitude > 0.0004f)
            {
                float d = PlayerDistance();
                if (d < vanishDistance) { Vanish(); yield break; }
                if (!hurry && d < hurryDistance) { hurry = true; SetWalking(hurry); }
                Vector3 pos = figure.transform.position;
                figure.transform.position = Vector3.MoveTowards(pos, goal, (hurry ? hurrySpeed : walkSpeed) * Time.deltaTime);
                Quaternion want = FlatLook(goal - pos, figure.transform.rotation);
                figure.transform.rotation = Quaternion.RotateTowards(figure.transform.rotation, want, turnSpeed * Time.deltaTime);
                yield return null;
            }

            // 2) am Halte-Punkt stehen bleiben und zum Spieler schauen
            bool last = i == path.Length - 1;
            if (i == stopAt && !hurry)
            {
                SetIdle();
                if (audioSource != null && stareSound != null) audioSource.PlayOneShot(stareSound, stareVolume);
                float t = 0f;
                while (true)
                {
                    var cam = Camera.main;
                    if (cam != null)
                    {
                        Quaternion want = FlatLook(cam.transform.position - figure.transform.position, figure.transform.rotation);
                        figure.transform.rotation = Quaternion.RotateTowards(figure.transform.rotation, want, turnSpeed * 0.6f * Time.deltaTime);
                    }
                    float d = PlayerDistance();
                    if (d < vanishDistance) { Vanish(); yield break; }
                    if (d < hurryDistance) { hurry = true; break; }
                    if (t >= maxStareTime) break;
                    if (t >= stareTime && !SeenBy(cam)) break;
                    t += Time.deltaTime;
                    yield return null;
                }
                if (last) { Vanish(); yield break; }
                SetWalking(hurry);
            }
        }

        // 3) Ende des Wegs (außer Sicht): weg
        Vanish();
    }

    private void SetWalking(bool hurry)
    {
        if (animator == null) return;
        animator.speed = hurry ? walkAnimSpeed * hurrySpeed / Mathf.Max(0.01f, walkSpeed) : walkAnimSpeed;
        if (!walking) animator.CrossFadeInFixedTime(walkState, 0.25f);
        walking = true;
    }

    private void SetIdle()
    {
        if (animator == null) return;
        animator.speed = 1f;
        animator.CrossFadeInFixedTime(idleState, 0.35f);
        walking = false;
    }

    private void Vanish()
    {
        if (figure != null) figure.SetActive(false);
    }

    private float PlayerDistance()
    {
        var cam = Camera.main;
        return cam != null ? Vector3.Distance(cam.transform.position, figure.transform.position) : float.MaxValue;
    }

    private bool InViewZone(Vector3 p)
    {
        if (viewZone == null) return true;
        Vector3 local = viewZone.InverseTransformPoint(p);
        Vector3 h = viewZoneSize * 0.5f;
        return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z;
    }

    // Ist die Figur gerade im Bild?
    private bool SeenBy(Camera cam)
    {
        if (cam == null || renderers == null) return false;
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        foreach (var r in renderers)
            if (r != null && r.enabled && GeometryUtility.TestPlanesAABB(planes, r.bounds)) return true;
        return false;
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    private static Quaternion FlatLook(Vector3 dir, Quaternion fallback)
    {
        dir.y = 0f;
        return dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir) : fallback;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (path != null)
        {
            Gizmos.color = Color.red;
            for (int i = 0; i < path.Length; i++)
            {
                if (path[i] == null) continue;
                Gizmos.DrawWireSphere(path[i].position + Vector3.up * 0.9f, i == stareAtIndex ? 0.4f : 0.25f);
                if (i > 0 && path[i - 1] != null)
                    Gizmos.DrawLine(path[i - 1].position + Vector3.up * 0.9f, path[i].position + Vector3.up * 0.9f);
            }
        }
        if (lookTarget != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(lookTarget.position, Vector3.one * 0.4f);
        }
        if (viewZone != null)
        {
            Gizmos.color = new Color(0f, 1f, 1f, 0.6f);
            Gizmos.matrix = viewZone.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, viewZoneSize);
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
#endif
}
