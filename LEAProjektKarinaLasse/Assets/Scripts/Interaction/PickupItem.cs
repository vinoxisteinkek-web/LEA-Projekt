using UnityEngine;

public class PickupItem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform holdPoint;
    [SerializeField] private Vector3 dropPoint;

    [Header("Pickup Settings")]
    [SerializeField] private float pickupRange = 3f;
    [Tooltip("Reichweite für Türen, Lichtschalter, Radio, Aufgabenliste (ab der Kamera, in Metern)")]
    [SerializeField] private float interactRange = 2.0f;

    [Header("Sweep Settings")]
    [SerializeField] private float sweepCooldown = 0.5f;

    [Header("Sweep Sounds")]
    [SerializeField] private AudioSource sweepAudioSource;
    [SerializeField] private AudioClip broomSweepSound;
    [SerializeField] private AudioClip mopSweepSound;

    [Header("Besen / Mop in der Hand")]
    [Tooltip("Richtung, in die die Borsten aus Sicht der Kamera zeigen (x rechts, y oben, z vorne)")]
    [SerializeField] private Vector3 toolBristleDirection = new Vector3(-0.25f, -0.35f, 0.9f);
    [Tooltip("Wo das Borsten-Ende im Bild sitzt (relativ zur Kamera)")]
    [SerializeField] private Vector3 toolBristleEnd = new Vector3(0.05f, -0.75f, 1.7f);

    [Header("Door Settings")]
    [SerializeField] private float lockedDoorRange = 1.5f;

    private GameObject heldItem;

    private float nextSweepTime = 0f;


    void Update()
    {
        if (InputBindings.GetDown(GameAction.Interact))
        {
            if (heldItem == null)
            {
                TryPickup();
                InteractWithLockedDoor();
                InteractWithLightSwitch();
                InteractWithTaskList();
                InteractWithRadio();
                InteractWithAfterMarketEnding();
                InteractWithDoor();
            }
            else
            {
                ThrowTrashAway();
                // Türen gehen auch mit Besen/Mop/Müll in der Hand auf
                InteractWithDoor();
            }
        }


        // Q = Ablegen
        if (InputBindings.GetDown(GameAction.Drop))
        {
            if (heldItem != null)
            {
                DropItem();
            }
        }


        // Wischen
        if (InputBindings.GetDown(GameAction.Use))
        {
            if (Time.time < nextSweepTime)
                return;

            bool swept = false;

            if (heldItem != null)
            {
                if (heldItem.name == "brooms")
                {
                    swept = SweepDirt();
                }
                else if (heldItem.name == "Mop")
                {
                    swept = SweepPuddle();
                }
            }

            if (swept)
            {
                nextSweepTime = Time.time + sweepCooldown;
            }
        }
    }


    // ==================================================
    // PICKUP
    // ==================================================

    void TryPickup()
    {
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit hit;

        if (Physics.SphereCast(
            ray,
            0.25f,
            out hit,
            pickupRange,
            ~0,
            QueryTriggerInteraction.Collide))
        {
            if (!hit.collider.CompareTag("Pickup"))
            {
                return;
            }

            heldItem = hit.collider.gameObject;

            heldItem.transform.SetParent(holdPoint);

            heldItem.transform.localPosition = Vector3.zero;
            heldItem.transform.localRotation = Quaternion.identity;

            // Besen und Mop so halten, dass die Borsten vorne unten im Bild sind
            if (heldItem.name == "brooms" || heldItem.name == "Mop")
            {
                PoseTool(heldItem.transform);
            }

            Rigidbody rb = heldItem.GetComponent<Rigidbody>();

            if (rb != null)
            {
                rb.isKinematic = true;
            }

            Collider col = heldItem.GetComponent<Collider>();

            if (col != null)
            {
                col.enabled = false;
            }
        }
    }


    // Borsten (lokal -Z) zeigen nach vorne unten, Stiel geht zur Hand rechts unten.
    // Das Werkzeug haengt an der Kamera, damit es beim Hoch-/Runterschauen mitgeht.
    void PoseTool(Transform tool)
    {
        Transform cam = playerCamera.transform;
        tool.SetParent(cam, true);

        MeshFilter mf = tool.GetComponent<MeshFilter>();
        float half = mf != null && mf.sharedMesh != null
            ? mf.sharedMesh.bounds.extents.z * tool.lossyScale.z
            : 1f;

        Vector3 dir = cam.TransformDirection(toolBristleDirection.normalized);
        tool.rotation = Quaternion.LookRotation(-dir, cam.up);
        tool.position = cam.TransformPoint(toolBristleEnd) - dir * half;
    }


    // ==================================================
    // DROP
    // ==================================================

    void DropItem()
    {
        heldItem.transform.SetParent(null);

        Vector3 dropPosition =
            transform.position + transform.forward * 1.5f;

        dropPosition.y = 6;

        heldItem.transform.position = dropPosition;

        heldItem.transform.rotation =
            Quaternion.Euler(-90f, 0f, 0f);

        Rigidbody rb = heldItem.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = false;
        }

        Collider col = heldItem.GetComponent<Collider>();

        if (col != null)
        {
            col.enabled = true;
        }

        heldItem = null;
    }


    // ==================================================
    // MÜLL
    // ==================================================

    void ThrowTrashAway()
    {
        if (heldItem == null || heldItem.name != "trash")
        {
            return;
        }

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit hit;

        if (Physics.Raycast(
            ray,
            out hit,
            pickupRange,
            ~0,
            QueryTriggerInteraction.Collide))
        {
            if (hit.collider.CompareTag("dumpster"))
            {
                heldItem.SetActive(false);

                PlayerController player =
                    GetComponentInParent<PlayerController>();

                if (player != null)
                {
                    if(StoryManagerStore.Instance != null)
                    {
                        StoryManagerStore.Instance
                            .ThrowAwayTrash();
                    }
                    player.trashCount++;

                    Debug.Log(
                        "Müll entsorgt! Count: " +
                        player.trashCount
                    );

                    if (player.trashCount == 2)
                    {
                        if (StoryManagerStore.Instance != null)
                        {
                            if(StoryManagerStore.Instance.forestEventPlayed == false)
                            {
                                StoryManagerStore.Instance
                                    .SecondTrashBagThrownAway();
                            }
                        }
                    }
                }
                else
                {
                    Debug.LogError(
                        "PickupItem: PlayerController konnte nicht gefunden werden!"
                    );
                }

                TaskUI taskUI =
                    FindFirstObjectByType<TaskUI>();

                if (taskUI != null)
                {
                    taskUI.UpdateTasks();
                }

                heldItem = null;
            }
        }
    }


    // ==================================================
    // BESEN
    // ==================================================

    bool SweepDirt()
    {
        if (heldItem == null)
            return false;

        if (heldItem.name != "brooms")
            return false;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit hit;

        if (Physics.SphereCast(
            ray,
            0.25f,
            out hit,
            pickupRange,
            ~0,
            QueryTriggerInteraction.Collide))
        {
            if (hit.collider.CompareTag("Dirt"))
            {
                DirtPile dirtPile =
                    hit.collider.GetComponentInParent<DirtPile>();

                if (dirtPile != null)
                {
                    dirtPile.Sweep();

                    // Besen-Sound
                    if (sweepAudioSource != null &&
                        broomSweepSound != null)
                    {
                        sweepAudioSource.PlayOneShot(
                            broomSweepSound
                        );
                    }

                    return true;
                }
            }
        }

        return false;
    }


    // ==================================================
    // MOP
    // ==================================================

    bool SweepPuddle()
    {
        if (heldItem == null)
            return false;

        if (heldItem.name != "Mop")
            return false;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit hit;

        if (Physics.SphereCast(
            ray,
            0.25f,
            out hit,
            pickupRange,
            ~0,
            QueryTriggerInteraction.Collide))
        {
            if (hit.collider.CompareTag("puddle"))
            {
                Puddles puddle =
                    hit.collider.GetComponentInParent<Puddles>();

                if (puddle != null)
                {
                    puddle.Sweep();

                    // Mop-Sound
                    if (sweepAudioSource != null &&
                        mopSweepSound != null)
                    {
                        sweepAudioSource.PlayOneShot(
                            mopSweepSound
                        );
                    }

                    return true;
                }
            }
        }

        return false;
    }


    // ==================================================
    // LOCKED DOOR
    // ==================================================

    void InteractWithLockedDoor()
    {
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit hit;

        if (Physics.SphereCast(
            ray,
            0.25f,
            out hit,
            lockedDoorRange,
            ~0,
            QueryTriggerInteraction.Collide))
        {
            if (hit.collider.CompareTag("LockedDoor"))
            {
                LockedDoor door =
                    hit.collider.GetComponentInParent<LockedDoor>();

                if (door != null)
                {
                    door.Interact();
                }
            }
        }
    }


    // ==================================================
    // LICHTSCHALTER
    // ==================================================

    void InteractWithLightSwitch()
    {
        // Treffer suchen, der nicht von Trigger-Zonen (z. B. Raum-Audio) verdeckt wird
        if (FindLookTarget(c => c.CompareTag("LightSwitch"), out RaycastHit hit))
        {
            LightSwitch lightSwitch =
                hit.collider.GetComponentInParent<LightSwitch>();

            if (lightSwitch != null)
            {
                lightSwitch.Interact();
            }
        }
    }


    // ==================================================
    // ZIEL IM BLICK FINDEN
    // Alte Variante (einzelner SphereCast) blieb an unsichtbaren
    // Trigger-Zonen und Nachbar-Wänden hängen. Hier zählen alle
    // Treffer; nur ein fester Collider DIREKT in Blickrichtung,
    // der näher ist, verdeckt das Ziel.
    // ==================================================
    private bool FindLookTarget(System.Func<Collider, bool> isTarget, out RaycastHit result)
    {
        result = default;
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        var pc = GetComponentInParent<PlayerController>();
        Transform self = pc != null ? pc.transform : transform.root;

        // Was blockiert die Sicht genau in der Mitte?
        float blockDistance = interactRange;
        foreach (var h in Physics.RaycastAll(ray, interactRange, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(self) || isTarget(h.collider)) continue;
            if (h.distance < blockDistance) blockDistance = h.distance;
        }

        // Ziele mit etwas Spielraum um das Fadenkreuz
        float best = float.MaxValue;
        bool found = false;
        foreach (var h in Physics.SphereCastAll(ray, 0.2f, interactRange, ~0, QueryTriggerInteraction.Collide))
        {
            if (h.collider.transform.IsChildOf(self) || !isTarget(h.collider)) continue;
            if (h.distance > blockDistance + 0.15f) continue;
            if (h.distance < best) { best = h.distance; result = h; found = true; }
        }
        return found;
    }


    // ==================================================
    // TASKLISTE
    // ==================================================

    void InteractWithTaskList()
    {
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit hit;

        if (Physics.SphereCast(
            ray,
            0.25f,
            out hit,
            interactRange,
            ~0,
            QueryTriggerInteraction.Collide))
        {
            if (hit.collider.CompareTag("TaskList"))
            {
                TaskList taskList =
                    hit.collider.GetComponentInParent<TaskList>();

                if (taskList != null)
                {
                    taskList.Interact();
                }
            }
        }
    }


    // ==================================================
    // RADIO
    // ==================================================

    void InteractWithRadio()
    {
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit hit;

        if (Physics.SphereCast(
            ray,
            0.25f,
            out hit,
            interactRange,
            ~0,
            QueryTriggerInteraction.Collide))
        {
            if (hit.collider.CompareTag("Radio"))
            {
                Radio radio =
                    hit.collider.GetComponentInParent<Radio>();

                if (radio != null)
                {
                    radio.Interact();
                }
            }
        }
    }
    void InteractWithAfterMarketEnding()
    {
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        RaycastHit hit;

        if (Physics.SphereCast(
            ray,
            0.25f,
            out hit,
            interactRange,
            ~0,
            QueryTriggerInteraction.Collide))
        {
            AfterMarketEndingInteraction ending =
                hit.collider.GetComponentInParent<AfterMarketEndingInteraction>();

            if (ending != null)
            {
                ending.Interact();
            }
        }
    }

    void InteractWithDoor()
    {
        if (FindLookTarget(IsDoor, out RaycastHit hit))
        {
            DoorInteraction door =
                hit.collider.GetComponentInParent<DoorInteraction>();

            if (door != null)
                door.Interact();
        }
    }

    private static bool IsDoor(Collider c)
    {
        if (c.GetComponentInParent<DoorInteraction>() == null)
            return false;

        return c.CompareTag("DoorTrigger") || c.transform.root.CompareTag("DoorTrigger");
    }
}