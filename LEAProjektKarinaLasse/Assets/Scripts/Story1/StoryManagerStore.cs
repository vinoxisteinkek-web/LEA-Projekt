using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StoryManagerStore : MonoBehaviour
{
    [Tooltip("Wird ausgelöst, wenn das Radio am Ende (alle Aufgaben erledigt) ausgeschaltet wird")]
    public UnityEngine.Events.UnityEvent onRadioTurnedOff = new UnityEngine.Events.UnityEvent();

    public static StoryManagerStore Instance;

    [Header("Radio Music")]
    [SerializeField] private AudioSource radioAudioSource;
    [SerializeField] private float radioVolume = 1f;

    private bool radioTurnedOff = false;


    [Header("Player Voice")]
    [SerializeField] private AudioSource playerVoiceAudioSource;
    [SerializeField] private AudioClip playerTalking;


    [Header("Radio Voice")]
    [SerializeField] private AudioSource radioVoiceAudioSource;
    [SerializeField] private AudioClip radioManTalking;

    [Header("Radio-Nachrichten: Spieler festhalten")]
    [Tooltip("Hierhin schaut der Spieler während der Nachrichten (leer = das Radio in der Szene)")]
    [SerializeField] private Transform radioLookTarget;
    [SerializeField] private float radioLookTurnTime = 0.8f;
    [Tooltip("Pause zwischen den einzelnen Sätzen der Radio-Durchsage")]
    [SerializeField] private float newsLineGap = 0.4f;
    [Tooltip("So lange bleibt ein Satz der Durchsage nach dem Tippen stehen")]
    [SerializeField] private float newsLineHold = 1.2f;
    private PlayerLock radioLock;


    [Header("Ambient")]
    [SerializeField] private AudioSource ambientHumAudioSource;
    [SerializeField] private AudioSource cicadaAudioSource;

    [SerializeField] private float outsideAmbientVolume = 0.03f;
    [SerializeField] private float shopAmbientVolume = 0.01f;


    [Header("Forest Event")]
    [SerializeField] private AudioSource forestEventAudioSource;
    public bool forestEventPlayed = false;

    [Header("Dumpster")]
    [SerializeField] private AudioSource dumpsterAudioSource;



    [Header("Return Home")]
    [SerializeField] private AudioSource returnHomeAudioSource;
    [SerializeField] private GameObject homeTrigger;

    // Schwarzer Bildschirm für Szenenwechsel
    [SerializeField] private CanvasGroup blackScreenCanvas;
    [SerializeField] private float fadeDuration = 2f;


    [Header("Laden öffnen / Kunden")]
    [Tooltip("Kommen nacheinander, nachdem der Laden geöffnet wurde")]
    [SerializeField] private StoreCustomer[] customers;
    [SerializeField] private float firstCustomerDelay = 4f;
    [SerializeField] private float betweenCustomersDelay = 5f;
    [SerializeField] private float afterCustomersDelay = 3f;

    [Header("Timeskip")]
    [SerializeField] private TextMeshProUGUI timeskipText;
    [SerializeField] private string timeskipLine = "A few hours later...";
    [SerializeField] private float timeskipTypeSpeed = 0.08f;
    [SerializeField] private float timeskipHold = 2f;
    [Tooltip("Dreck, Pfützen und Müll – erscheinen erst nach dem Timeskip")]
    [SerializeField] private GameObject[] cleaningObjects;
    [SerializeField] private ToiletJumpscare toiletJumpscare;

    [Header("Nach Hause fahren")]
    [SerializeField] private CarTravel homeCar;

    private bool radioTaskDone = false;
    private bool openStoreTaskActive = false;
    private bool storeOpened = false;
    private bool lockTaskActive = false;
    private int customersServed = 0;

    public bool CanOpenStore => openStoreTaskActive && !storeOpened;
    public bool CanLockStore => lockTaskActive;

    [Header("Dialogue")]
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private float textSpeed = 0.05f;
    [SerializeField] private float dialogueEndDelay = 1.5f;


    [Header("Tasks")]
    [SerializeField] private TaskUI taskUI;


    private bool lightTurnedOn = false;
    private bool radioTurnedOn = false;
    private bool taskListRead = false;
    private bool newsPlayed = false;

    private bool playerInsideShop = false;
    
    private bool goHomeTaskActive = false;

    private bool reachedHomeTrigger = false;


    // ==================================================
    // START
    // ==================================================

    private void Awake()
    {
        Instance = this;


        if (homeTrigger != null)
        {
            homeTrigger.SetActive(false);
        }

        // Dreck, Pfützen und Müll erst nach dem Timeskip
        if (cleaningObjects != null)
        {
            foreach (var o in cleaningObjects)
                if (o != null) o.SetActive(false);
        }

        if (timeskipText != null)
        {
            timeskipText.gameObject.SetActive(false);
        }


        // Audio sicherheitshalber beim Start stoppen

        if (returnHomeAudioSource != null)
        {
            returnHomeAudioSource.Stop();
        }


        if (forestEventAudioSource != null)
        {
            forestEventAudioSource.Stop();
        }


        if (radioAudioSource != null)
        {
            radioAudioSource.Stop();
            radioAudioSource.volume = 0f;
        }


        if (playerVoiceAudioSource != null)
        {
            playerVoiceAudioSource.Stop();
        }


        if (radioVoiceAudioSource != null)
        {
            radioVoiceAudioSource.Stop();
        }
        if(dumpsterAudioSource != null)
        {
            dumpsterAudioSource.Stop();
        }
    }


    private void Start()
    {
        UpdateAudioEnvironment();
    }


    // ==================================================
    // SHOP / GEBÄUDE
    // ==================================================

    public void EnterShop()
    {
        playerInsideShop = true;

        UpdateAudioEnvironment();

        Debug.Log("Spieler ist im Gebäude.");
    }


    public void ExitShop()
    {
        playerInsideShop = false;

        UpdateAudioEnvironment();

        Debug.Log("Spieler ist außerhalb des Gebäudes.");
    }


    // ==================================================
    // AUDIO UMGEBUNG
    // ==================================================

    private void UpdateAudioEnvironment()
    {
        // ==========================================
        // RADIO IST AN
        // ==========================================

        if (radioTurnedOn)
        {
            if (playerInsideShop)
            {
                // Im Gebäude:
                // Radio hörbar
                // Ambient aus

                if (radioAudioSource != null)
                {
                    radioAudioSource.volume = radioVolume;
                }

                SetAmbientVolume(0f);
            }
            else
            {
                // Außerhalb:
                // Radio nicht hörbar
                // Ambient wieder an

                if (radioAudioSource != null)
                {
                    radioAudioSource.volume = 0f;
                }

                SetAmbientVolume(outsideAmbientVolume);
            }

            return;
        }


        // ==========================================
        // RADIO IST AUS
        // ==========================================

        if (radioAudioSource != null)
        {
            radioAudioSource.volume = 0f;
        }


        // Im Gebäude
        if (playerInsideShop)
        {
            SetAmbientVolume(shopAmbientVolume);
        }
        // Außerhalb
        else
        {
            SetAmbientVolume(outsideAmbientVolume);
        }
    }


    private void SetAmbientVolume(float volume)
    {
        if (ambientHumAudioSource != null)
        {
            ambientHumAudioSource.volume = volume;
        }

        if (cicadaAudioSource != null)
        {
            cicadaAudioSource.volume = volume;
        }
    }


    // ==================================================
    // LICHT AN
    // ==================================================

    public void LightTurnedOn()
    {
        if (lightTurnedOn)
            return;

        lightTurnedOn = true;

        if (taskUI != null)
        {
            taskUI.CompleteLightTask();
        }
    }


    // ==================================================
    // LICHT AUS
    // ==================================================

    public bool CanTurnLightOff()
    {
        if (!taskListRead)
            return false;

        if (taskUI == null)
            return false;

        if (!taskUI.AreAllTasksComplete())
            return false;

        if (radioTurnedOn)
            return false;

        return true;
    }


    public void LightTurnedOff()
    {
        lightTurnedOn = false;
        LightSwitch.lightsTurnedOff = true;

        if (taskUI != null)
        {
            taskUI.CompleteLightOffTask();
        }

        ShowLockTask();
    }


    // ==================================================
    // TASKLIST LESEN
    // ==================================================

    public void ReadTaskList()
    {
        if (!lightTurnedOn)
            return;

        if (taskListRead)
            return;

        taskListRead = true;

        StartCoroutine(TaskListSequence());
    }


    private IEnumerator TaskListSequence()
    {
        if (taskUI != null)
        {
            taskUI.CompleteTaskListTask();
        }

        yield return StartCoroutine(
            PlayerSay(
                "Hi Cass, sorry I can't be here today. Please open up the store for me. Before you lock up tonight: clean the floor, remove the dust and take out the trash. I almost forgot, the storage lights are broken."
            )
        );

        yield return new WaitForSeconds(0.5f);

        if (radioTurnedOn)
        {
            radioTaskDone = true;
            ShowOpenStoreTask();
        }
        else if (taskUI != null)
        {
            taskUI.ShowRadioOnTask();
        }
    }


    // ==================================================
    // RADIO AN
    // ==================================================

    public void TurnOnRadio()
    {
        if (radioTurnedOn)
            return;

        radioTurnedOn = true;

        if (radioAudioSource != null)
        {
            radioAudioSource.loop = true;
            radioAudioSource.Play();
        }

        UpdateAudioEnvironment();


        // Nur beim ersten Mal (nach der Notiz) geht es mit "Laden öffnen" weiter.
        // Nach den Radio-News wird das Radio nur wieder eingeschaltet.
        if (!radioTaskDone && taskListRead)
        {
            radioTaskDone = true;

            if (taskUI != null)
            {
                taskUI.CompleteRadioOnTask();
            }

            ShowOpenStoreTask();
        }
    }


    // ==================================================
    // RADIO AUS - MANUELL
    // ==================================================

    public void StopRadio()
    {
        if (radioAudioSource != null)
        {
            radioAudioSource.Stop();
        }

        radioTurnedOn = false;

        UpdateAudioEnvironment();


        if (taskUI != null)
        {
            if (taskUI.AreAllTasksComplete())
            {
                taskUI.CompleteRadioOffTask();
                onRadioTurnedOff.Invoke();   // z. B. Killer-Jumpscare am Fenster
            }
        }
    }


    public bool RadioIsOn()
    {
        return radioTurnedOn;
    }


    public bool CanTurnRadioOff()
    {
        if (taskUI == null)
            return false;

        if (!taskUI.AreAllTasksComplete())
            return false;

        if(taskUI.AreAllTasksComplete())
        {
            radioTurnedOff = true;
            return true;
        }
        return true;

    }


    // ==================================================
    // RADIO FÜR NEWS STOPPEN
    // ==================================================

    private void StopRadioForNews()
    {
        if (radioAudioSource != null)
        {
            radioAudioSource.Stop();
        }

        // Radio gilt danach als ausgeschaltet,
        // aber die Radio-Off-Aufgabe wird NICHT automatisch abgeschlossen.

        radioTurnedOn = false;

        UpdateAudioEnvironment();
    }


    // ==================================================
    // ERSTE PÜTZE
    // ==================================================

    public void FirstPuddleCleaned()
    {
        if (!taskListRead)
            return;

        if (newsPlayed)
            return;

        newsPlayed = true;

        StartCoroutine(NewsSequence());
    }


    private IEnumerator NewsSequence()
    {
        // Radio-Musik stoppen
        // NICHT StopRadio(), da sonst die Radio-Off-Aufgabe
        // automatisch erledigt werden würde.

        StopRadioForNews();

        // Spieler bleibt stehen und schaut zum Radio, solange die Nachrichten laufen
        radioLock = new PlayerLock();
        radioLock.Lock();
        Vector3 radioPoint = GetRadioLookPoint();
        yield return StartCoroutine(radioLock.TurnTowards(radioPoint, radioLookTurnTime));

        yield return new WaitForSeconds(0.5f);


        // RADIO - WEISS
        yield return StartCoroutine(
            RadioSay(
                "We are interrupting the music real quick, for some very important information. There is a killer roaming around the Whitlock area."
            )
        );


        yield return new WaitForSeconds(newsLineGap);


        // SPIELER - ORANGE


        string playerLine1 = "Dang, my area? No way, who is it? I hope his name isnt Michael!";


        yield return StartCoroutine(PlayerSay(playerLine1, NewsHold(playerLine1)));


        yield return new WaitForSeconds(newsLineGap);


        // RADIO - WEISS
        yield return StartCoroutine(
            RadioSay(
                "Please stay home and lock all doors and windows. If you notice any strange activities report them to the Police."
            )
        );


        yield return new WaitForSeconds(newsLineGap);


        // RADIO - WEISS
        yield return StartCoroutine(
            RadioSay(
                "We will now continue with the music. Stay safe and have a nice day."
            )
        );

        // Nachrichten vorbei -> Spieler darf sich wieder bewegen
        if (radioLock != null) { radioLock.Unlock(); radioLock = null; }


        yield return new WaitForSeconds(newsLineGap);


        // SPIELER - ORANGE


        string playerLine2 = "Dang, that was scary. I better finish my tasks and go home.";


        yield return StartCoroutine(PlayerSay(playerLine2, NewsHold(playerLine2)));


        yield return new WaitForSeconds(newsLineGap);

        // Radio wieder einschalten
        TurnOnRadio();
    }


    private float NewsHold(string message)
    {
        return newsLineHold + message.Length * 0.012f;
    }

    private Vector3 GetRadioLookPoint()
    {
        Transform t = radioLookTarget;
        if (t == null)
        {
            var radio = FindFirstObjectByType<Radio>();
            if (radio != null) t = radio.transform;
        }
        if (t == null) return transform.position;

        var r = t.GetComponentInChildren<Renderer>();
        return r != null ? r.bounds.center : t.position;
    }

    void OnDisable()
    {
        if (radioLock != null) { radioLock.Unlock(); radioLock = null; }
    }


    // ==================================================
    // PLAYER SPRICHT
    // ==================================================

    private IEnumerator PlayerSay(string message, float hold = -1f)
    {
        if (dialogueText != null)
        {
            // Orange direkt setzen
            // Der Color-Tag wird NICHT Zeichen für Zeichen geschrieben.
            dialogueText.text = "<color=orange>";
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

        // Color-Tag erst am Ende schließen
        if (dialogueText != null)
        {
            dialogueText.text += "</color>";
        }

        StopPlayerVoice();

        yield return new WaitForSeconds(hold >= 0f ? hold : dialogueEndDelay + (message.Length * 0.025f));

        if (dialogueText != null)
        {
            dialogueText.gameObject.SetActive(false);
        }
    }


    // ==================================================
    // RADIO SPRICHT
    // ==================================================

    private IEnumerator RadioSay(string message)
    {
        if (dialogueText != null)
        {
            // Weiß direkt setzen
            // Der Color-Tag wird NICHT Zeichen für Zeichen geschrieben.
            dialogueText.text = "<color=white>";
            dialogueText.gameObject.SetActive(true);
        }

        StartRadioVoice();

        for (int i = 0; i < message.Length; i++)
        {
            if (dialogueText != null)
            {
                dialogueText.text += message[i];
            }

            yield return new WaitForSeconds(textSpeed);
        }

        // Color-Tag erst am Ende schließen
        if (dialogueText != null)
        {
            dialogueText.text += "</color>";
        }

        StopRadioVoice();

        yield return new WaitForSeconds(newsLineHold + (message.Length * 0.012f));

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
    // RADIO VOICE
    // ==================================================

    private void StartRadioVoice()
    {
        if (radioVoiceAudioSource == null)
            return;

        if (radioManTalking == null)
            return;

        radioVoiceAudioSource.clip = radioManTalking;
        radioVoiceAudioSource.loop = true;
        radioVoiceAudioSource.Play();
    }


    private void StopRadioVoice()
    {
        if (radioVoiceAudioSource != null)
        {
            radioVoiceAudioSource.Stop();
        }
    }


    // ==================================================
    // 2. MÜLLBEUTEL
    // ==================================================
    public void ThrowAwayTrash()
    {
        if(dumpsterAudioSource != null)
        { 
            dumpsterAudioSource.Play();
        }
    }


    public void SecondTrashBagThrownAway()
    { 
        forestEventPlayed = true;

        if (forestEventAudioSource != null)
        {
            forestEventAudioSource.Play();
        }

        StartCoroutine(ForestEvent());
    }

    public IEnumerator ForestEvent()
    {
        yield return new WaitForSeconds(4f);
        yield return StartCoroutine(
            PlayerSay(
                "what was that ?!"
            )
        );
        yield return new WaitForSeconds(2f);
        yield return StartCoroutine(
            PlayerSay(
                "I'm probably just imagining things."
            )
        );
    }


    // ==================================================
    // LADEN ÖFFNEN -> KUNDEN -> TIMESKIP
    // ==================================================

    private void ShowOpenStoreTask()
    {
        if (storeOpened) return;
        openStoreTaskActive = true;
        if (taskUI != null) taskUI.ShowExtraTask("Open the store");
    }

    public void OpenStore()
    {
        if (!CanOpenStore) return;
        storeOpened = true;
        openStoreTaskActive = false;
        StartCoroutine(CustomerSequence());
    }

    private IEnumerator CustomerSequence()
    {
        int total = customers != null ? customers.Length : 0;
        customersServed = 0;
        if (taskUI != null) taskUI.ShowExtraTask("Serve the customer");

        yield return new WaitForSeconds(firstCustomerDelay);

        for (int i = 0; i < total; i++)
        {
            var c = customers[i];
            if (c == null) continue;
            c.Begin();
            while (!c.IsDone) yield return null;
            customersServed++;
            if (i < total - 1) yield return new WaitForSeconds(betweenCustomersDelay);
        }

        yield return new WaitForSeconds(afterCustomersDelay);
        yield return StartCoroutine(TimeskipSequence());
    }

    private IEnumerator TimeskipSequence()
    {
        if (taskUI != null) taskUI.HideExtraTask();

        // Schwarz werden
        if (blackScreenCanvas != null)
        {
            blackScreenCanvas.gameObject.SetActive(true);
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                blackScreenCanvas.alpha = Mathf.Clamp01(t / fadeDuration);
                yield return null;
            }
            blackScreenCanvas.alpha = 1f;
        }

        // "A few hours later..." tippen
        if (timeskipText != null)
        {
            timeskipText.text = timeskipLine;
            timeskipText.maxVisibleCharacters = 0;
            timeskipText.gameObject.SetActive(true);
            for (int i = 1; i <= timeskipLine.Length; i++)
            {
                timeskipText.maxVisibleCharacters = i;
                yield return new WaitForSeconds(timeskipTypeSpeed);
            }
        }

        // Während es schwarz ist: Dreck, Pfützen, Müll tauchen auf
        if (cleaningObjects != null)
            foreach (var o in cleaningObjects) if (o != null) o.SetActive(true);
        if (toiletJumpscare != null) toiletJumpscare.Arm();

        yield return new WaitForSeconds(timeskipHold);

        if (timeskipText != null) timeskipText.gameObject.SetActive(false);

        if (blackScreenCanvas != null)
        {
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                blackScreenCanvas.alpha = 1f - Mathf.Clamp01(t / fadeDuration);
                yield return null;
            }
            blackScreenCanvas.alpha = 0f;
        }

        if (taskUI != null) taskUI.ShowMainTasks();

        yield return StartCoroutine(PlayerSay("Finally, closing time soon. Let's get this place cleaned up."));
    }


    // ==================================================
    // ABSCHLIESSEN
    // ==================================================

    private void ShowLockTask()
    {
        lockTaskActive = true;
        if (taskUI != null) taskUI.ShowExtraTask("Lock the front door (from outside)");
    }

    public void LockStore()
    {
        if (!lockTaskActive) return;
        lockTaskActive = false;
        if (taskUI != null) taskUI.HideExtraTask();
        StartGoHomeTask();
    }


    // ==================================================
    // GO HOME
    // ==================================================

    private void CheckIfGoHome()
    {
        if (goHomeTaskActive)
            return;

        if (taskUI == null)
            return;

        if (!taskUI.AreAllTasksComplete())
            return;

        StartGoHomeTask();
    }


    private void StartGoHomeTask()
    {
        goHomeTaskActive = true;

        if (taskUI != null)
        {
            taskUI.ShowGoHomeTask();
        }

        if (homeCar != null)
        {
            homeCar.SetUsable(true);
        }

        if (homeTrigger != null)
        {
            homeTrigger.SetActive(true);

            Debug.Log(
                "Home trigger activated. " +
                reachedHomeTrigger
            );
        }
    }


    // ==================================================
    // HOME TRIGGER
    // ==================================================

    public void ReachedHomeTrigger()
    {
        if (!goHomeTaskActive)
            return;

        goHomeTaskActive = false;

        if (taskUI != null)
        {
            taskUI.CompleteGoHomeTask();
        }

        if (!reachedHomeTrigger)
        {
            reachedHomeTrigger = true;

            // Sound beim Nach-Hause-Gehen
            if (returnHomeAudioSource != null)
            {
                returnHomeAudioSource.Play();
            }

            Debug.Log("Spieler geht nach Hause.");

            StartCoroutine(ReturnHome());
        }
    }


    // ==================================================
    // SCHWARZ FADEN UND NACH HAUSE
    // ==================================================

    private IEnumerator ReturnHome()
    {
        // Falls noch ein Player-Sprechsound läuft:
        StopPlayerVoice();

        // Falls noch eine Radio-Stimme läuft:
        StopRadioVoice();

        // Dialog ausblenden
        if (dialogueText != null)
        {
            dialogueText.gameObject.SetActive(false);
        }


        // Bildschirm langsam schwarz machen
        if (blackScreenCanvas != null)
        {
            blackScreenCanvas.gameObject.SetActive(true);

            blackScreenCanvas.alpha = 0f;

            float time = 0f;

            while (time < fadeDuration)
            {
                time += Time.deltaTime;

                blackScreenCanvas.alpha =
                    Mathf.Clamp01(time / fadeDuration);

                yield return null;
            }

            // Komplett schwarz
            blackScreenCanvas.alpha = 1f;
        }


        // Kurz warten, während der Bildschirm schwarz ist
        yield return new WaitForSeconds(0.5f);


        // Zurück zum Haus
        SceneLoader.Load("HouseSceneAfterMarket");
    }
}