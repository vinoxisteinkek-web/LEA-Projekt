using Unity.VisualScripting;
using UnityEngine;

public class LightSwitch : MonoBehaviour
{
    [Header("Lights")]
    [SerializeField] private GameObject[] lights;

    [Header("Sound")]
    [SerializeField] private AudioSource lightSwitchAudioSource;
    [SerializeField] private AudioClip lightOnSound;

    public static bool lightsTurnedOff = false;

    private bool lightsOn = false;

    /// <summary>Ist das Licht dieses Schalters gerade an? (z. B. für IndoorZone / Taschenlampe)</summary>
    public bool LightsOn => lightsOn;


    private void Awake()
    {
        // Neuer Durchlauf: Licht ist wieder schaltbar. Sonst bliebe lightsTurnedOff
        // nach einmal Story 1 bis zum Neustart des Spiels true und das Licht
        // im Supermarkt ließe sich nicht mehr einschalten.
        lightsTurnedOff = false;
    }


    public void Interact()
    {
        // ==========================================
        // LICHT IST AUS → EINSCHALTEN
        // ==========================================

        if (!lightsOn)
        {
            if (!lightsTurnedOff)
            {

                lightsOn = true;
                SetLights(true);

                // Lichtschalter-Sound
                if (lightSwitchAudioSource != null &&
                    lightOnSound != null)
                {
                    lightSwitchAudioSource.PlayOneShot(
                        lightOnSound
                    );
                }

                if (StoryManagerStore.Instance != null)
                {
                    StoryManagerStore.Instance.LightTurnedOn();
                }
            }

            return;
        }


        // ==========================================
        // LICHT IST AN → AUSSCHALTEN
        // ==========================================

        if (StoryManagerStore.Instance != null)
        {
            if (!StoryManagerStore.Instance.CanTurnLightOff())
            {
                return;
            }
        }


        lightsOn = false;

        SetLights(false);


        if (StoryManagerStore.Instance != null)
        {
            StoryManagerStore.Instance.LightTurnedOff();
        }
    }


    private void SetLights(bool state)
    {
        foreach (GameObject lightObject in lights)
        {
            if (lightObject != null)
            {
                lightObject.SetActive(state);
            }
        }
    }
}