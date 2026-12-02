using TMPro;
using UnityEngine;

// =====================================================
// EINGANGSTÜR DES SUPERMARKTS (Story 1)
// [E] Open the store  -> Kunden kommen
// [E] Lock the door   -> nur von draußen, am Ende der Schicht
// Das Objekt zeigt mit seiner blauen Achse (forward) nach draußen.
// =====================================================
public class StoreFrontDoor : WorldInteractable
{
    public StoryManagerStore store;

    [Header("Neon-Schild (leuchtet OPEN oder CLOSED)")]
    public Renderer[] openNeon;
    public Renderer[] closedNeon;
    [Tooltip("Material, wenn die Leuchtröhre an ist")]
    public Material neonOnMaterial;
    [Tooltip("Material, wenn die Leuchtröhre aus ist")]
    public Material neonOffMaterial;
    [Tooltip("Optionales Licht, das die Farbe des Schilds in den Raum wirft")]
    public Light neonGlow;

    [Header("Alter Text (optional)")]
    public TextMeshPro[] signTexts;
    public string openText = "OPEN";
    public string closedText = "CLOSED";
    public Color openColor = new Color(0.35f, 1f, 0.45f);
    public Color closedColor = new Color(1f, 0.25f, 0.2f);

    [Header("Abschließen")]
    [Tooltip("Bewegungsmelder der Schiebetür – wird beim Abschließen abgeschaltet")]
    public GameObject motionSensor;
    [Tooltip("So weit muss der Spieler draußen stehen, um abschließen zu können")]
    public float minOutsideDistance = 0.4f;
    public AudioSource audioSource;
    public AudioClip openSound;
    public AudioClip lockSound;

    void Reset() { promptText = "prompt.open_store"; }

    void Start() { SetSign(false); }

    public override bool CanInteract(GameObject p)
    {
        if (store == null) return false;
        if (store.CanOpenStore) return true;
        return store.CanLockStore && IsOutside(p.transform.position);
    }

    public override string GetPrompt()
    {
        return Loc.Get(store != null && store.CanLockStore ? "prompt.lock_door" : "prompt.open_store");
    }

    public override void Interact(GameObject p)
    {
        if (store == null) return;

        if (store.CanOpenStore)
        {
            store.OpenStore();
            SetSign(true);
            Play(openSound);
            return;
        }

        if (store.CanLockStore && IsOutside(p.transform.position))
        {
            if (motionSensor != null) motionSensor.SetActive(false);
            SetSign(false);
            Play(lockSound);
            store.LockStore();
        }
    }

    private bool IsOutside(Vector3 pos)
    {
        return Vector3.Dot(pos - transform.position, transform.forward) > minOutsideDistance;
    }

    public void SetSign(bool open)
    {
        SetNeon(openNeon, open);
        SetNeon(closedNeon, !open);
        if (neonGlow != null) neonGlow.color = open ? openColor : closedColor;

        if (signTexts == null) return;
        foreach (var t in signTexts)
        {
            if (t == null) continue;
            t.text = open ? openText : closedText;
            t.color = open ? openColor : closedColor;
        }
    }

    private void SetNeon(Renderer[] parts, bool on)
    {
        if (parts == null) return;
        Material m = on ? neonOnMaterial : neonOffMaterial;
        if (m == null) return;
        foreach (var r in parts) if (r != null) r.sharedMaterial = m;
    }

    private void Play(AudioClip c)
    {
        if (audioSource != null && c != null) audioSource.PlayOneShot(c);
    }
}
