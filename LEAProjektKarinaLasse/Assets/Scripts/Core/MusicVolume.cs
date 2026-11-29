using UnityEngine;

// =====================================================
// MUSIK-LAUTSTÄRKE
// Auf ein Objekt mit AudioSource legen (z. B. Titelmusik).
// Die Lautstärke folgt dem Musik-Slider in den Einstellungen.
// =====================================================
[RequireComponent(typeof(AudioSource))]
public class MusicVolume : MonoBehaviour
{
    [Tooltip("Lautstärke dieses Tracks bei Musik-Slider = 100 %")]
    [Range(0f, 1f)] public float baseVolume = 1f;

    private AudioSource source;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        Apply();
    }

    void OnEnable()
    {
        GameSettings.OnSettingsChanged += Apply;
        Apply();
    }

    void OnDisable()
    {
        GameSettings.OnSettingsChanged -= Apply;
    }

    private void Apply()
    {
        if (source != null)
            source.volume = baseVolume * GameSettings.MusicVolume;
    }
}
