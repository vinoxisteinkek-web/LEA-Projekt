using UnityEngine;
using System.Collections;

/// <summary>
/// Trigger fuer einen Szenenwechsel: Betritt der Spieler den Bereich, wird der
/// Bildschirm langsam schwarz und danach <see cref="nextScene"/> ueber den
/// <see cref="SceneLoader"/> geladen. Das Einblenden in der neuen Szene
/// uebernimmt der SceneLoader.
/// </summary>
public class SceneTransitionScript : MonoBehaviour
{
    public CanvasGroup blackScreen;

    public float fadeDuration = 2f;

    [Tooltip("Diese Szene wird nach dem Abblenden geladen")]
    public string nextScene = SceneNames.Supermarket;

    private bool isTransitioning = false;

    private void Start()
    {
        if (blackScreen == null)
        {
            Debug.LogWarning("[SceneTransition] Kein blackScreen zugewiesen – Wechsel ohne Abblenden.", this);
            return;
        }

        // Am Anfang soll der Bildschirm durchsichtig sein
        blackScreen.alpha = 0f;
        blackScreen.gameObject.SetActive(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isTransitioning)
            return;

        if (other.CompareTag("Player"))
        {
            isTransitioning = true;

            StartCoroutine(ChangeScene());
        }
    }

    private IEnumerator ChangeScene()
    {
        // Langsam schwarz werden
        if (blackScreen != null)
            yield return StartCoroutine(FadeToBlack());

        // Naechste Szene laden (der SceneLoader blendet dort wieder ein)
        SceneLoader.Load(nextScene);
    }

    private IEnumerator FadeToBlack()
    {
        float time = 0f;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;

            blackScreen.alpha = Mathf.Lerp(
                0f,
                1f,
                time / fadeDuration
            );

            yield return null;
        }

        blackScreen.alpha = 1f;
    }
}
