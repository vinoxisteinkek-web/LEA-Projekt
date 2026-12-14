using System;
using UnityEngine;

/// <summary>
/// Zentrale, szenenübergreifende Einstellungen.
/// Werte liegen statisch im Speicher (bleiben beim Szenenwechsel erhalten)
/// und werden zusätzlich in PlayerPrefs abgelegt (bleiben nach Spielneustart erhalten).
/// Auf die Festplatte geschrieben wird erst mit <see cref="Save"/>: beim Loslassen
/// eines Sliders, beim Schließen des Menüs und automatisch beim Beenden des Spiels –
/// nicht bei jeder einzelnen Slider-Bewegung.
/// </summary>
public static class GameSettings
{
    private const string SensitivityKey = "Settings_MouseSensitivity";
    private const string VolumeKey = "Settings_MasterVolume";
    private const string MusicVolumeKey = "Settings_MusicVolume";

    /// <summary>Standardwert der Mausempfindlichkeit (Slider 50–400).</summary>
    public const float DefaultSensitivity = 200f;

    /// <summary>Standardwert der Gesamtlautstärke (0–1).</summary>
    public const float DefaultVolume = 1f;

    /// <summary>Standardwert der Musiklautstärke (0–1).</summary>
    public const float DefaultMusicVolume = 0.3f;

    private static float sensitivity = DefaultSensitivity;
    private static float volume = DefaultVolume;
    private static float musicVolume = DefaultMusicVolume;

    /// <summary>Wird ausgelöst, wenn sich eine Einstellung ändert.</summary>
    public static event Action OnSettingsChanged;

    /// <summary>Mausempfindlichkeit. Ändern informiert alle CameraController.</summary>
    public static float Sensitivity
    {
        get => sensitivity;
        set
        {
            sensitivity = value;
            PlayerPrefs.SetFloat(SensitivityKey, value);
            OnSettingsChanged?.Invoke();
        }
    }

    /// <summary>Gesamtlautstärke 0–1 (AudioListener.volume).</summary>
    public static float Volume
    {
        get => volume;
        set
        {
            volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(VolumeKey, volume);
            OnSettingsChanged?.Invoke();
        }
    }

    /// <summary>Nur Musik (z. B. Titelmusik), 0–1. Wird zusätzlich von Volume (Master) beeinflusst.</summary>
    public static float MusicVolume
    {
        get => musicVolume;
        set
        {
            musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
            OnSettingsChanged?.Invoke();
        }
    }

    /// <summary>Schreibt die Einstellungen auf die Festplatte.</summary>
    public static void Save()
    {
        PlayerPrefs.Save();
    }

    // Läuft automatisch einmal beim Spielstart, bevor die erste Szene geladen wird.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        sensitivity = PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity);
        volume = PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume);
        AudioListener.volume = volume;
    }

    /// <summary>Setzt alle Einstellungen auf die Standardwerte zurück und speichert.</summary>
    public static void ResetToDefaults()
    {
        Sensitivity = DefaultSensitivity;
        Volume = DefaultVolume;
        MusicVolume = DefaultMusicVolume;
        Save();
    }
}
