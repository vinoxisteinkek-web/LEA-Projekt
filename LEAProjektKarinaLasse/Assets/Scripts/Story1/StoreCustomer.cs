using System;
using System.Collections;
using UnityEngine;

// =====================================================
// KUNDE IM SUPERMARKT (Story 1)
// Kommt vom Parkplatz rein, bleibt an Regalen kurz stehen,
// stellt sich an die Kasse und legt seine Ware auf die Theke.
// Dann kann der Spieler ihn mit [E] ansprechen (NpcTalk).
// Nach dem Gespräch nimmt er die Ware und geht wieder raus.
// Wird auch für den Toiletten-Jumpscare zum Rauslaufen benutzt.
// =====================================================
[RequireComponent(typeof(NpcTalk))]
public class StoreCustomer : MonoBehaviour
{
    [Header("Wege")]
    [Tooltip("Weg vom Parkplatz zur Kasse. Der erste Punkt ist der Startpunkt. Der letzte Punkt ist der Platz an der Kasse.")]
    public Transform[] pathIn;
    [Tooltip("Pause je Punkt in Sekunden (0 = durchlaufen). Bei einer Pause schaut der Kunde in die Richtung des Punktes (blaue Achse), z. B. ins Regal.")]
    public float[] pauseAt;
    [Tooltip("Weg nach draußen. Am letzten Punkt verschwindet der NPC.")]
    public Transform[] pathOut;

    [Header("Einkauf")]
    [Tooltip("Liegt auf der Theke, sobald der Kunde an der Kasse steht")]
    public GameObject[] counterItems;
    [Tooltip("Sekunden zwischen dem Hinlegen der einzelnen Waren")]
    public float itemPlaceDelay = 0.45f;

    [Header("Eingangstür (Schiebetür mit Bewegungsmelder)")]
    public DoorController entranceDoor;
    public Transform entrancePoint;
    public float doorRange = 3.5f;

    [Header("Laufen")]
    public float walkSpeed = 1.7f;
    [Tooltip("Wert für den Speed-Parameter im Animator beim Gehen")]
    public float walkAnimValue = 1.68f;
    public float turnSpeed = 300f;
    [Tooltip("Wartet, wenn der Spieler so nah im Weg steht (0 = drängt sich einfach vorbei)")]
    public float personalSpace = 1.0f;

    public bool IsDone { get; private set; }
    public bool AtCounter { get; private set; }
    public event Action OnDone;

    private Animator anim;
    private NpcTalk talk;
    private Transform player;
    private Collider[] ownColliders;
    private static readonly int SpeedId = Animator.StringToHash("Speed");

    void Awake()
    {
        anim = GetComponent<Animator>();
        talk = GetComponent<NpcTalk>();
        ownColliders = GetComponentsInChildren<Collider>(true);
    }

    // Kunde kommt in den Laden
    public void Begin()
    {
        FindPlayer();
        gameObject.SetActive(true);
        IsDone = false;
        foreach (var i in counterItems) if (i != null) i.SetActive(false);
        if (talk != null) talk.allowPlayerInteract = false;

        if (pathIn != null && pathIn.Length > 0)
        {
            transform.position = pathIn[0].position;
            if (pathIn.Length > 1)
            {
                Vector3 d = pathIn[1].position - pathIn[0].position; d.y = 0f;
                if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
            }
        }
        StartCoroutine(Shopping());
    }

    // NPC steht schon irgendwo und geht nur noch raus (Jumpscare)
    public void LeaveNow()
    {
        FindPlayer();

        // Drängt sich vorbei: Spieler wird nicht mitgeschoben
        if (personalSpace <= 0f && player != null)
            foreach (var own in ownColliders)
                foreach (var pc in player.GetComponentsInChildren<Collider>())
                    if (own != null && pc != null) Physics.IgnoreCollision(own, pc, true);
        StopAllCoroutines();
        StartCoroutine(Leave());
    }

    private void FindPlayer()
    {
        if (player != null) return;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) player = pc.transform;
    }

    private IEnumerator Shopping()
    {
        for (int i = 1; i < pathIn.Length; i++)
        {
            yield return WalkTo(pathIn[i].position);
            float pause = pauseAt != null && i < pauseAt.Length ? pauseAt[i] : 0f;
            if (pause > 0f)
            {
                yield return TurnTo(pathIn[i].forward);
                yield return new WaitForSeconds(pause);
            }
        }

        // an der Kasse
        if (pathIn.Length > 0) yield return TurnTo(pathIn[pathIn.Length - 1].forward);
        // Ware nacheinander auf die Theke legen
        foreach (var it in counterItems)
        {
            if (it == null) continue;
            yield return new WaitForSeconds(itemPlaceDelay);
            it.SetActive(true);
        }
        AtCounter = true;

        if (talk != null)
        {
            talk.allowPlayerInteract = true;
            while (!talk.HasTalked || talk.IsTalking) yield return null;
            talk.allowPlayerInteract = false;
        }

        yield return new WaitForSeconds(0.8f);
        foreach (var it in counterItems) if (it != null) it.SetActive(false);
        AtCounter = false;

        yield return Leave();
    }

    private IEnumerator Leave()
    {
        if (talk != null) talk.allowPlayerInteract = false;
        if (pathOut != null)
            foreach (var p in pathOut) if (p != null) yield return WalkTo(p.position);
        SetAnim(0f);
        IsDone = true;
        OnDone?.Invoke();
        gameObject.SetActive(false);
    }

    public IEnumerator WalkTo(Vector3 target)
    {
        while (true)
        {
            Vector3 pos = transform.position;
            Vector3 d = target - pos; d.y = 0f;
            if (d.magnitude < 0.08f) break;

            if (entranceDoor != null && entrancePoint != null &&
                Vector3.Distance(pos, entrancePoint.position) < doorRange)
                entranceDoor.OnMotionDetected();

            Vector3 dir = d.normalized;

            if (player != null && personalSpace > 0f)
            {
                Vector3 toPlayer = player.position - pos; toPlayer.y = 0f;
                if (toPlayer.magnitude < personalSpace && Vector3.Dot(toPlayer.normalized, dir) > 0.4f)
                {
                    SetAnim(0f);
                    yield return null;
                    continue;
                }
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
            float step = Mathf.Min(walkSpeed * Time.deltaTime, d.magnitude);
            Vector3 np = pos + dir * step;
            np.y = GroundY(np, pos.y);
            transform.position = np;
            SetAnim(walkAnimValue);
            yield return null;
        }
        SetAnim(0f);
    }

    public IEnumerator TurnTo(Vector3 forward)
    {
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) yield break;
        Quaternion look = Quaternion.LookRotation(forward);
        SetAnim(0f);
        while (Quaternion.Angle(transform.rotation, look) > 2f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
            yield return null;
        }
    }

    private float GroundY(Vector3 p, float fallback)
    {
        float best = float.MaxValue, y = fallback;
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 1.2f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (IsOwn(h.collider)) continue;
            if (player != null && h.collider.transform.IsChildOf(player)) continue;
            if (h.distance < best) { best = h.distance; y = h.point.y; }
        }
        return y;
    }

    private bool IsOwn(Collider c)
    {
        foreach (var o in ownColliders) if (o == c) return true;
        return false;
    }

    private void SetAnim(float v)
    {
        if (anim != null && anim.runtimeAnimatorController != null) anim.SetFloat(SpeedId, v);
    }

    void OnDrawGizmosSelected()
    {
        DrawPath(pathIn, Color.green);
        DrawPath(pathOut, Color.red);
    }

    private static void DrawPath(Transform[] p, Color c)
    {
        if (p == null) return;
        Gizmos.color = c;
        for (int i = 0; i < p.Length; i++)
        {
            if (p[i] == null) continue;
            Gizmos.DrawWireSphere(p[i].position, 0.2f);
            Gizmos.DrawLine(p[i].position, p[i].position + p[i].forward * 0.5f);
            if (i > 0 && p[i - 1] != null) Gizmos.DrawLine(p[i - 1].position, p[i].position);
        }
    }
}
