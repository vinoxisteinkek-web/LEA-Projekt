using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// =====================================================
// STORY 2 - ANFANG: JACOBS HAUS
//  1. Einführungstext auf Schwarz
//  2. Jacob ist auf der Couch eingeschlafen, das Handy vibriert
//  3. [E] Handy nehmen -> Chat mit Emilia ("Are you already on the way?")
//     -> antworten -> sie antwortet -> Handy weglegen
//  4. Autoschlüssel + Jacke holen
//  5. Raus zum Auto -> [E] Einsteigen -> Tankstellen-Szene (Fahrt)
// =====================================================
public class Story2HouseIntro : MonoBehaviour
{
    [System.Serializable]
    public class ChatLine
    {
        public enum Who { Timestamp, Emilia, Jacob }
        public Who who;
        [LocKey] public string text;
        public ChatLine(Who w, string t) { who = w; text = t; }
    }

    [Header("Objekte")]
    public GameObject player;
    public CarController car;
    public HouseStoryItem phone;
    public HouseStoryItem keys;
    public HouseStoryItem jacket;
    public HouseStoryItem carDoor;
    [Tooltip("Leuchtender Bildschirm des Handys (an, solange es vibriert)")]
    public Renderer phoneScreen;
    public PhoneChatUI chat;

    [Header("UI")]
    public TextMeshProUGUI introText;
    public TextMeshProUGUI dialogueText;
    public TextMeshProUGUI promptText;
    public CanvasGroup blackScreen;

    [Header("Sound")]
    public AudioSource playerVoiceAudioSource;
    public AudioClip playerTalking;
    public AudioSource phoneAudio;          // 3D am Handy
    public AudioClip vibrateSound;
    public AudioClip pickupSound;           // optional (Schlüssel/Jacke)
    public AudioClip jacketSound;           // optional: Reißverschluss beim Anziehen der Jacke
    public AudioClip carDoorSound;          // optional
    public AudioClip engineStartSound;      // optional

    [Header("Einführung")]
    [Tooltip("Rückblick-Text auf Schwarz am Anfang. Aus: passt nicht, wenn die Figur am Ende stirbt.")]
    public bool playIntroStory = false;
    [LocKey] public string introStory = "s2.intro";
    public float introTypeSpeed = 0.035f;
    public float introHoldAfterTyping = 3.5f;

    [Header("Chat mit Emilia")]
    public string contactName = "Emilia";
    public List<ChatLine> chatHistory = new List<ChatLine>
    {
        new ChatLine(ChatLine.Who.Timestamp, "s2.chat.yesterday"),
        new ChatLine(ChatLine.Who.Emilia, "s2.chat.e1"),
        new ChatLine(ChatLine.Who.Jacob, "s2.chat.j1"),
        new ChatLine(ChatLine.Who.Emilia, "s2.chat.e2"),
        new ChatLine(ChatLine.Who.Jacob, "s2.chat.j2"),
        new ChatLine(ChatLine.Who.Emilia, "s2.chat.e3"),
        new ChatLine(ChatLine.Who.Jacob, "s2.chat.j3"),
        new ChatLine(ChatLine.Who.Timestamp, "s2.chat.today1"),
        new ChatLine(ChatLine.Who.Jacob, "s2.chat.j4"),
        new ChatLine(ChatLine.Who.Emilia, "s2.chat.e4"),
        new ChatLine(ChatLine.Who.Emilia, "s2.chat.e5"),
        new ChatLine(ChatLine.Who.Timestamp, "s2.chat.today2"),
        new ChatLine(ChatLine.Who.Emilia, "s2.chat.e6"),
    };
    [LocKey] public string reply = "s2.chat.reply";
    [Tooltip("Weitere SMS, die Jacob direkt danach tippt und sendet (jeweils [E] Senden)")]
    [LocKey] public string[] extraReplies = { "s2.chat.reply_route" };
    [LocKey] public string[] emiliaAnswers = { "s2.chat.answer1", "s2.chat.answer2", "s2.chat.answer3" };

    [Header("Texte (Jacob)")]
    [LocKey] public string[] linesWakeUp = { "s2.house.wake_up" };
    [LocKey] public string[] linesAfterPhone = { "s2.house.late", "s2.house.keys_jacket" };
    [LocKey] public string[] linesKeys = { "s2.house.got_keys" };
    [LocKey] public string[] linesJacket = { "s2.house.freezing" };
    [LocKey] public string[] linesReady = { "s2.house.lets_go" };

    [Header("Aufgaben")]
    [LocKey] public string taskPhone = "task.s2.check_phone";
    [LocKey] public string taskItems = "task.s2.keys_jacket";
    [LocKey] public string taskCar = "task.s2.go_to_car";

    [Header("Danach")]
    public string nextScene = SceneNames.GasStation;
    public float textSpeed = 0.03f;
    public float dialogueEndDelay = 0.8f;
    [Tooltip("Zusätzliche Lesezeit pro Buchstabe")]
    public float readTimePerChar = 0.02f;

    private enum Phase { Intro, Phone, Items, Car, Done }
    private Phase phase = Phase.Intro;
    private int itemsTaken;
    private bool talking;
    private readonly List<Behaviour> frozen = new List<Behaviour>();

    // ------------------------------------------------------------
    void Start()
    {
        Hide(dialogueText); TaskHud.Clear(); Hide(promptText); Hide(introText);
        if (blackScreen != null) { blackScreen.gameObject.SetActive(true); blackScreen.alpha = 1f; }
        if (car != null)
        {
            car.controlsEnabled = false;
            car.engineRunning = false;
            if (car.driverCamera != null) car.driverCamera.gameObject.SetActive(false);
        }
        SetPhoneGlow(false);
        foreach (var it in new[] { phone, keys, jacket, carDoor }) if (it != null) it.story = this;
        StartCoroutine(Sequence());
    }

    public bool CanUse(HouseStoryItem item)
    {
        switch (item.kind)
        {
            case HouseStoryItem.Kind.Phone: return phase == Phase.Phone;
            case HouseStoryItem.Kind.Keys:
            case HouseStoryItem.Kind.Jacket: return phase == Phase.Items;
            case HouseStoryItem.Kind.Car: return phase == Phase.Car;
        }
        return false;
    }

    public void OnItemUsed(HouseStoryItem item)
    {
        switch (item.kind)
        {
            case HouseStoryItem.Kind.Phone:
                item.Used = true;
                StartCoroutine(PhoneRoutine());
                break;
            case HouseStoryItem.Kind.Keys:
            case HouseStoryItem.Kind.Jacket:
                item.Used = true;
                if (item.hideOnPickup) item.gameObject.SetActive(false);
                if (item.kind == HouseStoryItem.Kind.Jacket && jacketSound != null)
                    AudioSource.PlayClipAtPoint(jacketSound, SoundPosNearPlayer());
                else if (pickupSound != null && phoneAudio != null) phoneAudio.PlayOneShot(pickupSound);
                itemsTaken++;
                StartCoroutine(ItemRoutine(item));
                break;
            case HouseStoryItem.Kind.Car:
                item.Used = true;
                StartCoroutine(EnterCar());
                break;
        }
    }

    // ------------------------------------------------------------
    private IEnumerator Sequence()
    {
        Freeze(true);
        if (playIntroStory && introText != null && !string.IsNullOrEmpty(introStory))
        {
            yield return new WaitForSeconds(1f);
            yield return TypeIntro(introStory);
            yield return new WaitForSeconds(introHoldAfterTyping);
            Hide(introText);
            yield return new WaitForSeconds(0.5f);
        }

        // Handy vibriert schon beim Aufwachen
        phase = Phase.Phone;
        StartCoroutine(Vibrate());
        yield return Fade(1f, 0f, 2.5f);
        Freeze(false);
        yield return Say(linesWakeUp);
        // nur anzeigen, wenn das Handy nicht schon in der Hand ist
        if (phase == Phase.Phone && phone != null && !phone.Used && !chat.IsOpen) ShowTask(taskPhone);
    }

    private IEnumerator Vibrate()
    {
        while (phase == Phase.Phone && phone != null && !phone.Used)
        {
            SetPhoneGlow(true);
            if (phoneAudio != null && vibrateSound != null) phoneAudio.PlayOneShot(vibrateSound);
            // Handy zittert auf dem Tisch
            Vector3 p0 = phone.transform.localPosition; Quaternion r0 = phone.transform.localRotation;
            for (float t = 0f; t < 1.4f && !phone.Used; t += Time.deltaTime)
            {
                bool on = t < 0.5f || (t > 0.75f && t < 1.25f);
                phone.transform.localPosition = p0 + (on ? new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * 0.0015f : Vector3.zero);
                phone.transform.localRotation = r0 * Quaternion.Euler(0f, on ? Random.Range(-1.2f, 1.2f) : 0f, 0f);
                yield return null;
            }
            phone.transform.localPosition = p0; phone.transform.localRotation = r0;
            for (float t = 0f; t < 3.5f && !phone.Used; t += Time.deltaTime) yield return null;
        }
    }

    private IEnumerator PhoneRoutine()
    {
        Freeze(true);
        Hide(dialogueText);
        HideTask();
        SetPhoneGlow(false);
        phone.gameObject.SetActive(false);   // Jacob hat es in der Hand

        chat.Clear();
        foreach (var l in chatHistory)
        {
            if (l.who == ChatLine.Who.Timestamp) chat.AddTimestamp(Loc.Get(l.text));
            else chat.AddMessage(l.who == ChatLine.Who.Jacob, Loc.Get(l.text));
        }
        chat.SetHint("");
        chat.Show(contactName);
        yield return new WaitForSeconds(1.2f);

        // antworten
        chat.SetHint(Loc.Get("prompt.reply"));
        yield return WaitKey();
        chat.SetHint("");
        yield return chat.TypeInput(Loc.Get(reply));
        chat.SetHint(Loc.Get("prompt.send"));
        yield return WaitKey();
        chat.SetHint("");
        chat.SendInput();

        // weitere SMS hinterher (z. B. die Umleitung über Calder Falls)
        foreach (var extra in extraReplies)
        {
            if (string.IsNullOrEmpty(extra)) continue;
            yield return new WaitForSeconds(0.8f);
            yield return chat.TypeInput(Loc.Get(extra));
            chat.SetHint(Loc.Get("prompt.send"));
            yield return WaitKey();
            chat.SetHint("");
            chat.SendInput();
        }

        // Emilia antwortet
        yield return new WaitForSeconds(1.0f);
        foreach (var a in emiliaAnswers)
        {
            chat.SetTyping(true);
            yield return new WaitForSeconds(1.2f + a.Length * 0.03f);
            chat.AddMessage(false, Loc.Get(a), true);
            yield return new WaitForSeconds(0.6f);
        }
        yield return new WaitForSeconds(0.6f);
        chat.SetHint(Loc.Get("prompt.put_phone_away"));
        yield return WaitKey();
        chat.SetHint("");
        chat.Hide();
        yield return new WaitForSeconds(0.25f);
        Freeze(false);

        phase = Phase.Items;
        ShowItemsTask();
        yield return Say(linesAfterPhone);
    }

    private IEnumerator ItemRoutine(HouseStoryItem item)
    {
        if (itemsTaken < 2) ShowItemsTask();
        yield return Say(item.kind == HouseStoryItem.Kind.Keys ? linesKeys : linesJacket);
        if (itemsTaken >= 2 && phase == Phase.Items)
        {
            phase = Phase.Car;
            ShowTask(taskCar);
            yield return Say(linesReady);
        }
    }

    private void ShowItemsTask() => TaskHud.Show(taskItems, itemsTaken, 2);

    private IEnumerator EnterCar()
    {
        phase = Phase.Done;
        Freeze(true);
        HideTask();
        // Autotür geht auf (am Auto, nicht am Handy)
        if (carDoorSound != null)
        {
            Vector3 p = carDoor != null ? carDoor.transform.position : (car != null ? car.transform.position : SoundPosNearPlayer());
            AudioSource.PlayClipAtPoint(carDoorSound, p);
        }
        yield return Fade(0f, 1f, 1.2f);
        if (engineStartSound != null)
        {
            AudioSource.PlayClipAtPoint(engineStartSound, car != null ? car.transform.position : Vector3.zero);
            yield return new WaitForSeconds(1.5f);
        }
        yield return new WaitForSeconds(0.5f);
        SceneLoader.Load(nextScene);
    }

    // ------------------------------------------------------------
    // Wie E drücken (z. B. für Tests oder andere Scripts)
    public void Continue() => continueRequested = true;
    private bool continueRequested;

    private IEnumerator WaitKey()
    {
        yield return null;
        continueRequested = false;
        while (!InputBindings.GetDown(GameAction.Interact) && !continueRequested) yield return null;
        continueRequested = false;
    }

    // Position für Sounds direkt am Spieler (Kamera)
    private Vector3 SoundPosNearPlayer()
    {
        var cam = Camera.main;
        if (cam != null) return cam.transform.position;
        return player != null ? player.transform.position + Vector3.up * 1.4f : Vector3.zero;
    }

    private void SetPhoneGlow(bool on)
    {
        if (phoneScreen != null) phoneScreen.enabled = on;
    }

    private void Freeze(bool on)
    {
        if (player == null) return;
        if (on)
        {
            frozen.Clear();
            foreach (var b in player.GetComponentsInChildren<Behaviour>())
            {
                if (b == null || !b.enabled) continue;
                if (b is PlayerController || b is CameraController || b is PlayerInteractor || b is PickupItem)
                {
                    b.enabled = false;
                    frozen.Add(b);
                }
            }
            var rb = player.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic) rb.linearVelocity = Vector3.zero;
        }
        else
        {
            foreach (var b in frozen) if (b != null) b.enabled = true;
            frozen.Clear();
        }
    }

    // ---------- Text (wie Watchtower / Tankstelle) ----------
    private IEnumerator TypeIntro(string message)
    {
        message = Loc.Get(message);
        introText.text = message;
        introText.maxVisibleCharacters = 0;
        introText.gameObject.SetActive(true);
        if (playerVoiceAudioSource != null && playerTalking != null)
        {
            playerVoiceAudioSource.clip = playerTalking; playerVoiceAudioSource.loop = true; playerVoiceAudioSource.Play();
        }
        var wait = new WaitForSeconds(introTypeSpeed);
        for (int i = 1; i <= message.Length; i++) { introText.maxVisibleCharacters = i; yield return wait; }
        introText.maxVisibleCharacters = int.MaxValue;
        if (playerVoiceAudioSource != null) playerVoiceAudioSource.Stop();
    }

    public IEnumerator Say(string[] lines)
    {
        while (talking) yield return null;
        talking = true;
        foreach (var l in lines) if (!string.IsNullOrEmpty(l)) yield return SayLine(l);
        talking = false;
    }

    // message = Schluessel aus der Texttabelle
    private IEnumerator SayLine(string message)
    {
        message = Loc.Get(message);
        if (dialogueText == null) yield break;
        dialogueText.text = message;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.gameObject.SetActive(true);
        if (playerVoiceAudioSource != null && playerTalking != null)
        {
            playerVoiceAudioSource.clip = playerTalking; playerVoiceAudioSource.loop = true; playerVoiceAudioSource.Play();
        }
        var wait = new WaitForSeconds(textSpeed);
        for (int i = 1; i <= message.Length; i++) { dialogueText.maxVisibleCharacters = i; yield return wait; }
        dialogueText.maxVisibleCharacters = int.MaxValue;
        if (playerVoiceAudioSource != null) playerVoiceAudioSource.Stop();
        yield return new WaitForSeconds(dialogueEndDelay + message.Length * readTimePerChar);
        dialogueText.gameObject.SetActive(false);
    }

    // text = Schluessel aus der Texttabelle -> einheitliche Aufgaben-Anzeige
    public void ShowTask(string text) => TaskHud.Show(text);

    public void HideTask() => TaskHud.Clear();

    private static void Hide(TextMeshProUGUI t) { if (t != null) t.gameObject.SetActive(false); }

    public IEnumerator Fade(float from, float to, float duration)
    {
        if (blackScreen == null) yield break;
        blackScreen.gameObject.SetActive(true);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            blackScreen.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        blackScreen.alpha = to;
        if (to <= 0f) blackScreen.gameObject.SetActive(false);
    }
}
