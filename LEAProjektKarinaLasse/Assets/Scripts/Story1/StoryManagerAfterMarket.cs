using UnityEngine.SceneManagement;
using UnityEngine;
using TMPro;
using System.Collections;

public class StoryManagerAfterMarket : MonoBehaviour
{
    public static StoryManagerAfterMarket Instance;

    // ==================================================
    // SOUNDS
    // ==================================================

    [Header("Sounds")]
    [SerializeField] private AudioSource storyAudioSource;
    [SerializeField] private AudioClip someoneIsInHouseSound;


    // ==================================================
    // TELEFON (klingelt am naechsten Morgen, in beiden Endings)
    // ==================================================

    [Header("Telefon (klingelt am naechsten Morgen)")]
    [SerializeField] private AudioSource phoneEndingAudioSource;
    [SerializeField] private AudioClip phoneEndingSound;


    // ==================================================
    // ENDING 1 - BED
    // ==================================================

    [Header("Ending 1 - Bed")]
    [SerializeField] private AudioSource bedEndingAudioSource;
    [SerializeField] private AudioClip bedEndingSound;


    // ==================================================
    // ENDING 2 - KILLER DOOR
    // ==================================================

    [Header("Ending 2 - Killer Door")]
    [SerializeField] private AudioSource killerDoorEndingAudioSource;
    [SerializeField] private AudioClip killerDoorEndingSound;

    // Tür geht auf + Stalker greift nach dem Spieler (optional)
    [SerializeField] private KillerDoorStalkerSequence killerDoorSequence;


    // ==================================================
    // DIALOGUE
    // ==================================================

    [Header("Dialogue")]
    [SerializeField] private TextMeshProUGUI dialogueText;

    [SerializeField] private float textSpeed = 0.05f;

    [SerializeField] private float dialogueEndDelay = 1.5f;

    private RectTransform dialogueRect;
    private Vector2 normalDialoguePosition;


    // ==================================================
    // PLAYER VOICE
    // ==================================================

    [Header("Player Voice")]
    [SerializeField] private AudioSource playerVoiceAudioSource;
    [SerializeField] private AudioClip playerTalking;


    // ==================================================
    // POLICE VOICE
    // ==================================================

    [Header("Police Voice")]
    [SerializeField] private AudioSource policeVoiceAudioSource;
    [SerializeField] private AudioClip policeTalking;


    // ==================================================
    // AMBIENT
    // ==================================================

    [Header("Ambient")]
    [SerializeField] private AudioSource ambientHumAudioSource;
    [SerializeField] private AudioSource cicadaAudioSource;

    [SerializeField] private float ambientVolume = 0.03f;


    // ==================================================
    // ENDING SCREEN
    // ==================================================

    [Header("Ending Screen")]
    [SerializeField] private GameObject endingScreen;


    // ==================================================
    // STATUS
    // ==================================================

    private bool enteredHouse = false;
    private bool endingTriggered = false;


    // ==================================================
    // START
    // ==================================================

    private void Awake()
    {
        Instance = this;

        if (storyAudioSource != null)
        {
            storyAudioSource.Stop();
        }

        if (phoneEndingAudioSource != null)
        {
            phoneEndingAudioSource.Stop();
        }

        if (bedEndingAudioSource != null)
        {
            bedEndingAudioSource.Stop();
        }

        if (killerDoorEndingAudioSource != null)
        {
            killerDoorEndingAudioSource.Stop();
        }

        if (playerVoiceAudioSource != null)
        {
            playerVoiceAudioSource.Stop();
        }

        if (dialogueText != null)
        {
            dialogueRect = dialogueText.GetComponent<RectTransform>();
            normalDialoguePosition = dialogueRect.anchoredPosition;

            dialogueText.gameObject.SetActive(false);
        }

        if (ambientHumAudioSource != null)
        {
            ambientHumAudioSource.loop = true;
            ambientHumAudioSource.volume = 0f;
        }

        if (cicadaAudioSource != null)
        {
            cicadaAudioSource.loop = true;
            cicadaAudioSource.volume = 0f;
        }

        if (endingScreen != null)
        {
            endingScreen.SetActive(false);
        }
    }


    private void Start()
    {
        StartAmbientSounds();
    }


    // ==================================================
    // AMBIENT SOUNDS
    // ==================================================

    private void StartAmbientSounds()
    {
        if (ambientHumAudioSource != null)
        {
            ambientHumAudioSource.loop = true;
            ambientHumAudioSource.volume = ambientVolume;

            if (!ambientHumAudioSource.isPlaying)
            {
                ambientHumAudioSource.Play();
            }
        }

        if (cicadaAudioSource != null)
        {
            cicadaAudioSource.loop = true;
            cicadaAudioSource.volume = ambientVolume;

            if (!cicadaAudioSource.isPlaying)
            {
                cicadaAudioSource.Play();
            }
        }
    }


    private void StopAmbientSounds()
    {
        if (ambientHumAudioSource != null)
        {
            ambientHumAudioSource.Stop();
            ambientHumAudioSource.volume = 0f;
        }

        if (cicadaAudioSource != null)
        {
            cicadaAudioSource.Stop();
            cicadaAudioSource.volume = 0f;
        }
    }


    // ==================================================
    // EINGANGST�R
    // ==================================================

    public void EnterHouse()
    {
        if (enteredHouse)
            return;

        enteredHouse = true;

        Debug.Log("Spieler ist ins Haus gegangen.");

        StopAmbientSounds();

        PlaySound(
            storyAudioSource,
            someoneIsInHouseSound
        );

        StartCoroutine(EnternedHouse());
    }


    private IEnumerator EnternedHouse()
    {
        yield return new WaitForSeconds(2f);

        yield return StartCoroutine(
            PlayerSay(
                "s1.home.finally_home"
            )
        );

        yield return new WaitForSeconds(1f);

        yield return StartCoroutine(
            PlayerSay(
                "s1.home.change_clothes"
            )
        );

        yield return new WaitForSeconds(1f);

        yield return StartCoroutine(
            PlayerSay(
                "s1.home.something_wrong"
            )
        );
    }


    // ==================================================
    // TELEFON: Police-Ending (frueher Ending 1) wurde entfernt.
    // Das Telefon im Haus ist nur noch Deko.
    // ==================================================


    // ==================================================
    // BED
    // ==================================================

    public void InteractWithBed()
    {
        if (endingTriggered)
            return;

        endingTriggered = true;

        StopAmbientSounds();

        Debug.Log("ENDING 1 - BED");

        StartCoroutine(BedEnding());
    }


    private IEnumerator BedEnding()
    {
        ShowEndingScreen();
        SetEndingDialoguePosition();

        PlaySound(
            bedEndingAudioSource,
            bedEndingSound
        );

        yield return new WaitForSeconds(
            GetSoundLength(bedEndingSound)
        );

        yield return StartCoroutine(
            PlayerSay(
                "s1.home.next_morning"
            )
        );

        yield return new WaitForSeconds(1f);

        PlaySound(
            phoneEndingAudioSource,
            phoneEndingSound
        );

        yield return new WaitForSeconds(1f);

        yield return StartCoroutine(
            PoliceSay(
                "s1.home.police_1a"
            )
        );

        yield return StartCoroutine(
            PoliceSay(
                "s1.home.police_1b"
            )
        );

        yield return StartCoroutine(
            PoliceSay(
                "s1.home.police_1c"
            )
        );

        yield return StartCoroutine(
            PlayerSay(
                "s1.home.ending_1"
            )
        );

        yield return new WaitForSeconds(2f);

        restartGame();

    }
    // ==================================================
    // KILLER DOOR
    // ==================================================

    public void InteractWithKillerDoor()
    {
        if (endingTriggered)
            return;

        endingTriggered = true;

        StopAmbientSounds();

        Debug.Log("ENDING 2 - KILLER DOOR");

        StartCoroutine(KillerDoorEndingWithStalker());
    }


    private IEnumerator KillerDoorEndingWithStalker()
    {
        // Erst: Schranktür geht auf und der Stalker greift nach dem Spieler
        if (killerDoorSequence != null)
        {
            yield return StartCoroutine(killerDoorSequence.Play());
        }

        // Danach: normales Ending (schwarzer Bildschirm, Schrei, Texte)
        yield return StartCoroutine(KillerDoorEnding());
    }


    private IEnumerator KillerDoorEnding()
    {
        ShowEndingScreen();
        SetEndingDialoguePosition();

        PlaySound(
            killerDoorEndingAudioSource,
            killerDoorEndingSound
        );

        yield return new WaitForSeconds(
            GetSoundLength(killerDoorEndingSound)
        );

        yield return StartCoroutine(
            PlayerSay(
                "s1.home.next_morning"
            )
        );
         
        yield return new WaitForSeconds(1f);

        PlaySound(
            phoneEndingAudioSource,
            phoneEndingSound
        );
         yield return new WaitForSeconds(1f);

        yield return StartCoroutine(
            PoliceSay(
                "s1.home.police_2a"
            )
        );

        yield return new WaitForSeconds(1f);

        yield return StartCoroutine(
            PoliceSay(
                "s1.home.police_2b"
            )
        );

        yield return new WaitForSeconds(1f);

        yield return StartCoroutine(
            PoliceSay(
                "s1.home.police_2c"
            )
        );

        yield return new WaitForSeconds(1f);

        yield return StartCoroutine(
            PoliceSay(
                "s1.home.police_2d"
            )
        );

        yield return new WaitForSeconds(1f);

        yield return StartCoroutine(
            PlayerSay(
                "s1.home.ending_2"
            )
        );

        yield return new WaitForSeconds(2f);


        restartGame();
    }


    // ==================================================
    // PLAYER SAY
    // ==================================================

    // message = Schluessel aus der Texttabelle
    private IEnumerator PlayerSay(string message)
    {
        message = Loc.Get(message);
        if (dialogueText != null)
        {
            dialogueText.text = "";
            dialogueText.color = new Color32(255, 176, 0, 255);
            dialogueText.gameObject.SetActive(true);
        }

        StartPlayerVoice();

        for (int i = 0; i < message.Length; i++)
        {
            if (dialogueText != null)
            {
                dialogueText.text += message[i];
            }

            yield return new WaitForSeconds(textSpeed);
        }

        StopPlayerVoice();

        yield return new WaitForSeconds(
            dialogueEndDelay
        );

        if (dialogueText != null)
        {
            dialogueText.gameObject.SetActive(false);
        }
    }


    // ==================================================
    // POLICE SAY
    // ==================================================

    // message = Schluessel aus der Texttabelle
    private IEnumerator PoliceSay(string message)
    {
        message = Loc.Get(message);
        if (dialogueText != null)
        {
            dialogueText.text = "";
            dialogueText.color = Color.white;
            dialogueText.gameObject.SetActive(true);
        }

        StartPoliceVoice();

        for (int i = 0; i < message.Length; i++)
        {
            if (dialogueText != null)
            {
                dialogueText.text += message[i];
            }

            yield return new WaitForSeconds(textSpeed);
        }

        StopPoliceVoice();

        yield return new WaitForSeconds(
            dialogueEndDelay
        );

        if (dialogueText != null)
        {
            dialogueText.gameObject.SetActive(false);
        }
    }


    // ==================================================
    // PLAYER VOICE
    // ==================================================

    private void StartPlayerVoice()
    {
        if (playerVoiceAudioSource == null)
            return;

        if (playerTalking == null)
            return;

        playerVoiceAudioSource.clip = playerTalking;
        playerVoiceAudioSource.loop = true;
        playerVoiceAudioSource.Play();
    }


    private void StopPlayerVoice()
    {
        if (playerVoiceAudioSource != null)
        {
            playerVoiceAudioSource.Stop();
        }
    }

    // ==================================================
    // POLICE VOICE
    // ==================================================

    private void StartPoliceVoice()
    {
        if (policeVoiceAudioSource == null)
            return;

        if (policeTalking == null)
            return;

        policeVoiceAudioSource.clip = policeTalking;
        policeVoiceAudioSource.loop = true;
        policeVoiceAudioSource.Play();
    }


    private void StopPoliceVoice()
    {
        if (policeVoiceAudioSource != null)
        {
            policeVoiceAudioSource.Stop();
        }
    }


    // ==================================================
    // SOUND
    // ==================================================

    private void PlaySound(
        AudioSource source,
        AudioClip clip
    )
    {
        if (source == null)
            return;

        if (clip == null)
            return;

        source.PlayOneShot(clip);
    }


    private float GetSoundLength(AudioClip clip)
    {
        if (clip == null)
            return 0f;

        return clip.length;
    }


    // ==================================================
    // ENDING SCREEN
    // ==================================================

private void ShowEndingScreen()
    {
        if (endingScreen == null)
        {
            Debug.LogWarning("StoryManagerAfterMarket: Kein Ending Screen zugewiesen!");
            return;
        }

        endingScreen.SetActive(true);

        // Sicherstellen, dass der schwarze Screen IMMER den ganzen Bildschirm abdeckt
        // (unabhaengig von Aufloesung / Fenstergroesse)
        foreach (RectTransform rt in endingScreen.GetComponentsInChildren<RectTransform>(true))
        {
            if (rt.GetComponent<UnityEngine.UI.Image>() == null)
                continue;

            rt.gameObject.SetActive(true);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        // Ueber dem restlichen UI anzeigen, aber unter dem Dialogtext
        Canvas endCanvas = endingScreen.GetComponent<Canvas>();
        if (endCanvas != null)
        {
            endCanvas.overrideSorting = true;
            endCanvas.sortingOrder = 9;
        }
    }

    // ==================================================
    // ENDING DIALOGUE POSITION
    // ==================================================

    private void SetEndingDialoguePosition()
        {
            if (dialogueText == null)
                return;

            if (dialogueRect == null)
                dialogueRect = dialogueText.GetComponent<RectTransform>();

            // Text in die Mitte des Parent-Objektes setzen
            dialogueRect.anchorMin = new Vector2(0.5f, 0.5f);
            dialogueRect.anchorMax = new Vector2(0.5f, 0.5f);

            dialogueRect.pivot = new Vector2(0.5f, 0.5f);

            dialogueRect.anchoredPosition = Vector2.zero;

            // Verhindert, dass alte Offsets die Position beeinflussen
            dialogueRect.offsetMin = new Vector2(
                -dialogueRect.sizeDelta.x / 2f,
                -dialogueRect.sizeDelta.y / 2f
            );

            dialogueRect.offsetMax = new Vector2(
                dialogueRect.sizeDelta.x / 2f,
                dialogueRect.sizeDelta.y / 2f
            );

            // Abspann: Text mittig im Bild statt linksbündig wie im normalen Dialog
            dialogueText.alignment = TMPro.TextAlignmentOptions.Center;
        }




    // ==================================================
    // STATUS
    // ==================================================

    public bool HasEnteredHouse()
    {
        return enteredHouse;
    }


    public bool HasEndingTriggered()
    {
        return endingTriggered;
    }

    public void restartGame()

    {
        // Story 1 ist durchgespielt -> Story 2 im Hauptmenue freischalten
        StoryProgress.CompleteStory1();

        Cursor.lockState = CursorLockMode.None;
        // Weiter mit Story 2 (Tankstelle)
        SceneLoader.Load(SceneNames.Story2House); // Story 2 beginnt in Jacobs Haus

    }
}

