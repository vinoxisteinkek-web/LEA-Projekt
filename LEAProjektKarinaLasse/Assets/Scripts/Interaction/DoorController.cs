using UnityEngine;

// =====================================================
// AUTOMATISCHE SCHIEBETÜR (Bewegungsmelder)
// Der Sound-Clip enthält Öffnen UND Schließen hintereinander.
// Beim Öffnen wird nur der erste Teil gespielt, der zweite
// Teil (Schließen) erst, wenn die Tür wirklich zugeht.
// =====================================================
public class DoorController : MonoBehaviour
{
    [SerializeField] private Transform doorLeft;
    [SerializeField] private Transform doorRight;

    [SerializeField] private float openDistance = 1.5f;
    [SerializeField] private float doorSpeed = 2f;
    [SerializeField] private float sensorCloseDelay = 2f;

    [Header("Door Sound")]
    [SerializeField] private AudioSource doorAudioSource;
    [SerializeField] private AudioClip motionSensorSound;
    [Tooltip("Sekunde im Clip, an der das Öffnen aufhört und das Schließen beginnt")]
    [SerializeField] private float closeSoundStart = 1.8f;


    private bool isOpen = false;
    private float closeTimer = 0f;

    private Vector3 doorLeftClosedPos;
    private Vector3 doorRightClosedPos;


    void Start()
    {
        doorLeftClosedPos = doorLeft.localPosition;
        doorRightClosedPos = doorRight.localPosition;
    }


    void Update()
    {
        Vector3 leftTarget;
        Vector3 rightTarget;


        if (isOpen)
        {
            // Linke Tür nach links
            leftTarget = doorLeftClosedPos + Vector3.left * openDistance;

            // Rechte Tür nach rechts
            rightTarget = doorRightClosedPos + Vector3.right * openDistance;


            closeTimer -= Time.deltaTime;


            if (closeTimer <= 0f)
            {
                isOpen = false;
                PlayCloseSound();
            }
        }
        else
        {
            leftTarget = doorLeftClosedPos;
            rightTarget = doorRightClosedPos;
        }


        doorLeft.localPosition = Vector3.MoveTowards(
            doorLeft.localPosition,
            leftTarget,
            doorSpeed * Time.deltaTime
        );


        doorRight.localPosition = Vector3.MoveTowards(
            doorRight.localPosition,
            rightTarget,
            doorSpeed * Time.deltaTime
        );
    }


    public void OnMotionDetected()
    {
        // Nur Sound abspielen, wenn die Tür vorher zu war (oder gerade zugeht)
        if (!isOpen)
        {
            PlayOpenSound();
        }


        isOpen = true;
        closeTimer = sensorCloseDelay;
    }


    // =================================
    // SOUND
    // =================================
    private void PlayOpenSound()
    {
        if (doorAudioSource == null || motionSensorSound == null)
            return;

        doorAudioSource.Stop();
        doorAudioSource.clip = motionSensorSound;
        doorAudioSource.loop = false;
        doorAudioSource.time = 0f;
        doorAudioSource.Play();

        // nur den Öffnen-Teil spielen
        doorAudioSource.SetScheduledEndTime(AudioSettings.dspTime + closeSoundStart);
    }


    private void PlayCloseSound()
    {
        if (doorAudioSource == null || motionSensorSound == null)
            return;

        // Steht die Tür schon zu, gibt es nichts zu hören
        if (doorLeft.localPosition == doorLeftClosedPos && doorRight.localPosition == doorRightClosedPos)
            return;

        doorAudioSource.Stop();
        doorAudioSource.clip = motionSensorSound;
        doorAudioSource.loop = false;
        doorAudioSource.time = Mathf.Clamp(closeSoundStart, 0f, motionSensorSound.length - 0.05f);
        doorAudioSource.Play();
        // altes Ende vom Öffnen-Teil aufheben
        doorAudioSource.SetScheduledEndTime(AudioSettings.dspTime + motionSensorSound.length);
    }
}
