using UnityEngine;
using UnityEngine.UI;

// =====================================================
// HINTERGRUND IM HAUPTMENÜ
// Zeigt ein Standbild (z. B. Cassys Haus) mit langsamer
// Kamerafahrt (leichtes Zoomen + Schwenken).
// Show() blendet weich auf ein anderes Bild über,
// z. B. wenn man in "Choose Story" über eine Story fährt.
// =====================================================
public class MenuBackground : MonoBehaviour
{
    [Header("Zwei RawImages übereinander (für die Überblendung)")]
    public RawImage layerA;
    public RawImage layerB;

    [Tooltip("Dunkles Bild darüber – macht den Hintergrund z. B. beim gesperrten '?' dunkler")]
    public Image dimOverlay;

    [Header("Start-Bild")]
    public Texture startImage;

    [Header("Kamerafahrt")]
    [Tooltip("Sekunden für einmal hin (danach langsam zurück)")]
    public float driftDuration = 30f;
    [Tooltip("So weit wird höchstens hineingezoomt (1.08 = 8 %)")]
    public float maxZoom = 1.08f;
    [Tooltip("So weit schwenkt das Bild seitlich (Anteil der Bildbreite)")]
    public float panAmount = 0.02f;

    [Header("Überblendung")]
    public float fadeDuration = 0.6f;

    private RawImage front, back;
    private float fade = 1f;
    private float targetDim, currentDim;

    void Awake()
    {
        front = layerA;
        back = layerB;

        if (front != null)
        {
            front.texture = startImage;
            SetAlpha(front, 1f);
        }
        if (back != null)
        {
            SetAlpha(back, 0f);
        }
    }

    // Weich auf ein anderes Bild überblenden
    public void Show(Texture image, float dim = 0f)
    {
        targetDim = Mathf.Clamp01(dim);
        if (image == null || front == null || back == null) return;
        if (front.texture == image) return;

        // Wichtig bei schnellem Wechsel (Ueberblendung noch nicht fertig):
        // Das Bild, das gerade mehr zu sehen ist, bleibt VOLL deckend darunter.
        // Vorher waren dann beide Ebenen halb durchsichtig und die
        // Kamera-Hintergrundfarbe (blau) schien durch.
        if (fade >= 0.5f)
        {
            // vorderes Bild ist das sichtbarere -> wird zum hinteren
            RawImage old = front;
            front = back;
            back = old;
        }
        // sonst bleibt das hintere Bild hinten, das vordere wird neu belegt
        SetAlpha(back, 1f);

        front.texture = image;
        front.transform.SetAsLastSibling();
        if (dimOverlay != null) dimOverlay.transform.SetAsLastSibling();
        SetAlpha(front, 0f);
        fade = 0f;
    }

    void Update()
    {
        // Überblenden
        if (fade < 1f && front != null)
        {
            fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeDuration));
            SetAlpha(front, fade);
            if (fade >= 1f && back != null) SetAlpha(back, 0f);
        }

        // Abdunkeln
        currentDim = Mathf.MoveTowards(currentDim, targetDim, Time.unscaledDeltaTime * 2f);
        if (dimOverlay != null)
        {
            Color c = dimOverlay.color;
            c.a = currentDim;
            dimOverlay.color = c;
        }

        // Langsame Kamerafahrt (hin und zurück, weich)
        float t = Mathf.PingPong(Time.unscaledTime / Mathf.Max(1f, driftDuration), 1f);
        t = Mathf.SmoothStep(0f, 1f, t);
        float zoom = Mathf.Lerp(1.02f, maxZoom, t);
        float pan = Mathf.Lerp(-panAmount, panAmount, t);
        ApplyDrift(layerA, zoom, pan);
        ApplyDrift(layerB, zoom, pan);
    }

    private static void ApplyDrift(RawImage img, float zoom, float pan)
    {
        if (img == null) return;
        // uvRect: kleiner = hineingezoomt, verschoben = Schwenk
        float size = 1f / zoom;
        float x = Mathf.Clamp((1f - size) * 0.5f + pan * size, 0f, 1f - size);
        float y = (1f - size) * 0.5f;
        img.uvRect = new Rect(x, y, size, size);
    }

    private static void SetAlpha(Graphic g, float a)
    {
        Color c = g.color;
        c.a = a;
        g.color = c;
    }
}
