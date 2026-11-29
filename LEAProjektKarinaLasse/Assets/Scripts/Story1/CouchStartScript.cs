using UnityEngine;
using System.Collections;
using TMPro;

public class CouchStartScript : MonoBehaviour
{
    public PlayerController playerController;
    public CameraController cameraController;
    public PlayerInteractionScript playerInteraction;

    public Transform standingPosition;

    // E-Text zum Aufstehen
    public GameObject interactText;
    public TextMeshProUGUI interactTextUI;

    public StoryMessageScript storyMessage;

    // Aufgabenfenster oben links
    public HouseTaskUI taskUI;

    // Auto vor dem Haus: erst nach dem Umziehen einsteigbar
    public CarTravel workCar;

    private void SetTask(string task)
    {
        if (taskUI != null)
            taskUI.ShowTask(task);
    }


    // Essen
    public GameObject pizza;
    public GameObject cereal;

    // Trigger
    public GameObject wardrobeTrigger;
    public GameObject dryerTrigger;

    // Schwarzer Bildschirm
    public GameObject blackScreen;
    public CanvasGroup blackScreenCanvas;

    private Rigidbody rb;

    private bool canStand = false;
    private bool canEat = false;
    private bool foodEaten = false;


    // =====================================
    // SOUNDS
    // =====================================

    // Sound beim Essen
    public AudioSource eatSound;

    // Sound f�r klemmende T�r
    public AudioSource doorJammedSound;

    // Sound beim Umziehen
    public AudioSource changeClothesSound;


    // =====================================
    // START
    // =====================================

    private void Start()
    {
        if (rb == null)
            rb = playerController.GetComponent<Rigidbody>();


        // =====================================
        // SPIELER SITZT AM ANFANG
        // =====================================

        playerController.enabled = false;
        cameraController.enabled = false;

        rb.isKinematic = true;
        rb.useGravity = false;


        // =====================================
        // E-TEXT VERSTECKEN
        // =====================================

        interactText.SetActive(false);

        interactTextUI.text = "E - To stand up";


        // =====================================
        // TRIGGER DEAKTIVIEREN
        // =====================================

        wardrobeTrigger.SetActive(false);
        dryerTrigger.SetActive(false);


        // =====================================
        // SCHWARZER BILDSCHIRM
        // =====================================

        blackScreen.SetActive(true);
        blackScreenCanvas.alpha = 1f;


        // =====================================
        // VORGESCHICHTE STARTEN
        // =====================================

        StartCoroutine(WakeUp());
    }


    // =====================================
    // AUFWACHEN / VORGESCHICHTE
    // =====================================

    private IEnumerator WakeUp()
    {
        // Bildschirm komplett schwarz
        blackScreen.SetActive(true);
        blackScreenCanvas.alpha = 1f;


        // =====================================
        // VORGESCHICHTE
        // =====================================

        string introText =
     "My name is Cassy. This story happened to me five years ago. " +
     "I had just turned eighteen and was working at a supermarket at the time. " +
     "But one evening, something happened that still haunts me to this day.";

        storyMessage.ShowIntroMessage(introText);


        // =====================================
        // WARTEN, BIS DIE VORGESCHICHTE FERTIG IST
        // =====================================

        // Zeit f�r das Tippen + kurze Pause danach
        yield return new WaitForSeconds(15f);


        // =====================================
        // TEXT AUSBLENDEN
        // =====================================

        storyMessage.HideMessage();


        // Kleine Pause
        yield return new WaitForSeconds(0.5f);


        // =====================================
        // SCHWARZ AUSFADEN
        // =====================================

        float fadeDuration = 3f;
        float time = 0f;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;

            float alpha = 1f - (time / fadeDuration);

            blackScreenCanvas.alpha = alpha;

            yield return null;
        }


        // =====================================
        // BILDSCHIRM KOMPLETT SICHTBAR
        // =====================================

        blackScreenCanvas.alpha = 0f;
        blackScreen.SetActive(false);


        // =====================================
        // ERSTER SATZ NACH DEM AUFWACHEN
        // =====================================

        storyMessage.ShowMessage(
            "Oh no... i have to go to work!"
        );


        // Text 4 Sekunden anzeigen
        yield return new WaitForSeconds(4f);


        storyMessage.HideMessage();


        // =====================================
        // E ZUM AUFSTEHEN
        // =====================================

        canStand = true;

        SetTask("Stand up from the couch");


        interactTextUI.text = "E - To stand up";
        interactTextUI.gameObject.SetActive(true);
    }


    // =====================================
    // AUFSTEHEN
    // =====================================

    public void StandUp()
    {
        if (!canStand)
            return;

        canStand = false;

        // Aufgabe erledigt -> Fenster kurz ausblenden bis zur naechsten
        if (taskUI != null)
            taskUI.HideTask();



        // E-Text ausblenden
        interactText.SetActive(false);


        // Spieler auf stehende Position setzen (nur Y-Rotation uebernehmen)
        Vector3 standPos = standingPosition.position;
        Quaternion standRot = Quaternion.Euler(0f, standingPosition.eulerAngles.y, 0f);

        playerController.transform.SetPositionAndRotation(standPos, standRot);

        // WICHTIG: Auch den Rigidbody direkt versetzen!
        // Sonst steckt der Physik-Koerper noch an der Sitzposition (im Boden)
        // und wird beim Aktivieren der Physik nach oben durch die Decke geschleudert.
        rb.position = standPos;
        rb.rotation = standRot;
        Physics.SyncTransforms();


        // Physik wieder aktivieren
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;


        // Spielersteuerung aktivieren
        playerController.enabled = true;
        cameraController.enabled = true;


        // Essen-Text starten
        StartCoroutine(FoodMessage());
    }


    // =====================================
    // ESSEN
    // =====================================

    private IEnumerator FoodMessage()
    {
        yield return new WaitForSeconds(4f);

        storyMessage.ShowMessage(
            "But first i gotta eat something."
        );

        yield return new WaitForSeconds(3f);

        storyMessage.ShowMessage(
            "Hmmm... Pizza or cereal?"
        );

        canEat = true;

        SetTask("Eat something (Pizza or Cereal)");

    }


    // =====================================
    // PIZZA ESSEN
    // =====================================

    public void EatPizza()
    {
        if (!canEat || foodEaten)
            return;

        foodEaten = true;
        canEat = false;


        // E-Text entfernen
        playerInteraction.ClearInteraction();


        // Pizza verschwinden lassen
        pizza.SetActive(false);


        // Essen Sound
        if (eatSound != null)
        {
            eatSound.Play();
        }


        // Pizza Collider deaktivieren
        Collider pizzaCollider = pizza.GetComponent<Collider>();

        if (pizzaCollider != null)
        {
            pizzaCollider.enabled = false;
        }


        // Cereal ebenfalls deaktivieren
        Collider cerealCollider = cereal.GetComponent<Collider>();

        if (cerealCollider != null)
        {
            cerealCollider.enabled = false;
        }


        storyMessage.ShowMessage(
            "Pizza... yummy"
        );


        StartCoroutine(AfterEating());
    }


    // =====================================
    // CEREAL ESSEN
    // =====================================

    public void EatCereal()
    {
        if (!canEat || foodEaten)
            return;

        foodEaten = true;
        canEat = false;


        // E-Text entfernen
        playerInteraction.ClearInteraction();


        // Cereal verschwinden lassen
        cereal.SetActive(false);


        // Essen Sound
        if (eatSound != null)
        {
            eatSound.Play();
        }


        // Cereal Collider deaktivieren
        Collider cerealCollider = cereal.GetComponent<Collider>();

        if (cerealCollider != null)
        {
            cerealCollider.enabled = false;
        }


        // Pizza ebenfalls deaktivieren
        Collider pizzaCollider = pizza.GetComponent<Collider>();

        if (pizzaCollider != null)
        {
            pizzaCollider.enabled = false;
        }


        storyMessage.ShowMessage(
            "Cereal... yummy."
        );


        StartCoroutine(AfterEating());
    }


    // =====================================
    // NACH DEM ESSEN
    // =====================================

    private IEnumerator AfterEating()
    {
        yield return new WaitForSeconds(3f);


        storyMessage.ShowMessage(
            "Okay... now i have to change into my uniform."
        );


        // Kleiderschrank aktivieren
        wardrobeTrigger.SetActive(true);

        SetTask("Get your uniform from the wardrobe");

    }


    // =====================================
    // KLEIDERSCHRANK
    // =====================================

    public void OpenWardrobe()
    {
        // E-Text entfernen
        playerInteraction.ClearInteraction();


        // Kleiderschrank deaktivieren
        wardrobeTrigger.SetActive(false);


        // =====================================
        // SOUND: T�R KLEMMT
        // =====================================

        if (doorJammedSound != null)
        {
            doorJammedSound.Play();
        }


        storyMessage.ShowMessage(
            "Oh no. The door is stuck"
        );


        StartCoroutine(WardrobeMessage());
    }


    private IEnumerator WardrobeMessage()
    {
        yield return new WaitForSeconds(3f);


        storyMessage.ShowMessage(
            "Fortunately i got another pair in the dryer downstairs."
        );


        yield return new WaitForSeconds(2f);


        // Trockner aktivieren
        dryerTrigger.SetActive(true);

        SetTask("Get the uniform from the dryer downstairs");

    }


    // =====================================
    // TROCKNER
    // =====================================

    public void UseDryer()
    {
        // E-Text entfernen
        playerInteraction.ClearInteraction();


        // Trockner deaktivieren
        dryerTrigger.SetActive(false);


        // =====================================
        // SOUND: UMZIEHEN
        // =====================================

        if (changeClothesSound != null)
        {
            changeClothesSound.Play();
        }


        StartCoroutine(ChangeClothes());
    }


    // =====================================
    // UMZIEHEN
    // =====================================

    private IEnumerator ChangeClothes()
    {
        // Bildschirm schwarz
        blackScreen.SetActive(true);
        blackScreenCanvas.alpha = 1f;


        // 2 Sekunden schwarz
        yield return new WaitForSeconds(2f);


        // Bildschirm wieder sichtbar
        blackScreenCanvas.alpha = 0f;
        blackScreen.SetActive(false);


        storyMessage.ShowMessage(
            "Okay... now time to go to work."
        );

        SetTask("Drive to work");

        if (workCar != null)
        {
            workCar.SetUsable(true);
        }



        yield return new WaitForSeconds(5f);


        // Text verschwinden lassen
        storyMessage.HideMessage();
    }
}