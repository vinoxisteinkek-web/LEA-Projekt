using UnityEngine;

// =====================================================
// NPC LÄUFT WEGPUNKTE AB (z. B. Einkäufer im Supermarkt)
// An jedem Wegpunkt kurz stehen bleiben und in dessen
// Blickrichtung (blaue Achse) schauen, dann weiter.
// Bleibt stehen, wenn der Spieler im Weg steht oder der
// NPC gerade redet (NpcTalk). Animator-Parameter 'Speed'
// wie bei Cassy/Jacob (0 = Idle, ~1.66 = Gehen).
// =====================================================
public class NpcWander : MonoBehaviour
{
    public Transform[] waypoints;
    [Tooltip("an = hin und zurück, aus = im Kreis")]
    public bool pingPong = false;
    public float walkSpeed = 1.3f;
    public float turnSpeed = 300f;
    public Vector2 pauseRange = new Vector2(2.5f, 7f);

    [Header("Animation")]
    public Animator animator;
    public string speedParam = "Speed";
    public float walkAnimValue = 1.66f;
    public float animBlendTime = 0.2f;

    [Header("Spieler")]
    public float personalSpace = 1.1f;

    private NpcTalk talk;
    private Transform player;
    private int idx;
    private int dir = 1;
    private float pauseT;
    private float animSpeed;

    void Start()
    {
        talk = GetComponent<NpcTalk>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        var pc = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (pc != null) player = pc.transform;
        pauseT = Random.Range(0f, pauseRange.y);
    }

    void Update()
    {
        if (waypoints == null || waypoints.Length == 0 || (talk != null && talk.IsTalking)) { SetAnim(0f); return; }

        Transform wp = waypoints[idx];
        if (pauseT > 0f)
        {
            pauseT -= Time.deltaTime;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, wp.eulerAngles.y, 0f), turnSpeed * 0.5f * Time.deltaTime);
            if (pauseT <= 0f) Advance();
            SetAnim(0f);
            return;
        }

        Vector3 to = wp.position - transform.position; to.y = 0f;
        if (to.magnitude < 0.08f) { pauseT = Random.Range(pauseRange.x, pauseRange.y); SetAnim(0f); return; }
        Vector3 d = to.normalized;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), turnSpeed * Time.deltaTime);

        // Spieler steht im Weg -> warten
        if (player != null && player.gameObject.activeInHierarchy)
        {
            Vector3 pp = player.position - transform.position; pp.y = 0f;
            if (pp.magnitude < personalSpace && Vector3.Dot(pp.normalized, d) > 0.3f) { SetAnim(0f); return; }
        }
        // erst losgehen, wenn ungefähr in Laufrichtung gedreht
        if (Vector3.Angle(transform.forward, d) > 60f) { SetAnim(0f); return; }

        transform.position += d * Mathf.Min(walkSpeed * Time.deltaTime, to.magnitude);
        SetAnim(walkAnimValue);
    }

    private void Advance()
    {
        if (waypoints.Length < 2) return;
        if (!pingPong) { idx = (idx + 1) % waypoints.Length; return; }
        if (idx + dir >= waypoints.Length || idx + dir < 0) dir = -dir;
        idx += dir;
    }

    private void SetAnim(float v)
    {
        float rate = animBlendTime > 0f ? walkAnimValue / animBlendTime : 999f;
        animSpeed = Mathf.MoveTowards(animSpeed, v, rate * Time.deltaTime);
        if (animator != null) animator.SetFloat(speedParam, animSpeed);
    }

    void OnDrawGizmosSelected()
    {
        if (waypoints == null) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            Gizmos.DrawWireSphere(waypoints[i].position, 0.2f);
            var n = waypoints[(i + 1) % waypoints.Length];
            if (n != null && (!pingPong || i < waypoints.Length - 1)) Gizmos.DrawLine(waypoints[i].position, n.position);
        }
    }
}
