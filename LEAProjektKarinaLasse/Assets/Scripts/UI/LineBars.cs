using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================
// FEARS-TO-FATHOM-LOOK
// Legt hinter jede Textzeile einen eigenen dunklen Balken.
// Funktioniert mit dem Schreibmaschinen-Effekt (maxVisibleCharacters):
// die Balken wachsen mit den sichtbaren Buchstaben mit.
// Optional: kleines "■ ..." unter dem Text (Dialogzeile).
// Die Balken liegen in einem eigenen Objekt direkt VOR dem Text
// (gleiche Position/Groesse), damit sie hinter der Schrift gezeichnet werden.
// =====================================================
[RequireComponent(typeof(TMP_Text))]
[DisallowMultipleComponent]
public class LineBars : MonoBehaviour
{
    [Header("Balken")]
    public Color barColor = new Color(0f, 0f, 0f, 0.78f);
    [Tooltip("Abstand Schrift -> Balkenrand (x = links/rechts, y = oben/unten)")]
    public Vector2 padding = new Vector2(12f, 5f);

    [Header("■ ... unter dem Text")]
    public bool showIndicator = false;
    public float indicatorSize = 14f;
    public float indicatorGap = 10f;
    public Color indicatorColor = Color.white;

    /// <summary>Unterkante des untersten Balkens (lokale Koordinaten des Textes).</summary>
    public float LastBottom { get; private set; }
    public bool HasContent { get; private set; }
    /// <summary>Blendet "■ ..." aus (z. B. solange eine Antwortauswahl offen ist).</summary>
    public bool IndicatorSuppressed { get; set; }

    private TMP_Text text;
    private RectTransform container;
    private readonly List<Image> bars = new List<Image>();
    private RectTransform indicator;
    private Image indicatorSquare;
    private readonly Image[] dots = new Image[3];

    private bool dirty = true;
    private int lastMaxVisible = -1;
    private string lastText;
    private Vector2 lastSize;
    private float lastFontSize;
    private bool typing;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
        EnsureContainer();
    }

    void OnEnable()
    {
        EnsureContainer();
        container.gameObject.SetActive(true);
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
        dirty = true;
    }

    void OnDisable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        if (container != null) container.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (container != null) Destroy(container.gameObject);
    }

    private void OnTextChanged(Object o)
    {
        if (o == text) dirty = true;
    }

    // ---------------------------------------------------
    private void EnsureContainer()
    {
        if (container != null || text == null) return;
        var go = new GameObject(name + " (Balken)", typeof(RectTransform));
        go.hideFlags = HideFlags.DontSave;
        go.layer = gameObject.layer;
        container = (RectTransform)go.transform;
        SyncContainer();

        if (showIndicator)
        {
            var ig = new GameObject("Indicator", typeof(RectTransform));
            ig.layer = gameObject.layer;
            indicator = (RectTransform)ig.transform;
            indicator.SetParent(container, false);
            SetupRect(indicator, container.pivot, Vector2.zero);
            // Punkt-Groesse: Kinder sitzen damit genau an der Indikator-Position
            indicator.sizeDelta = Vector2.zero;
            var bg = NewImage("Bg", indicator, barColor);
            float s = indicatorSize;
            float dot = Mathf.Max(2f, Mathf.Round(s * 0.25f));
            float w = s + 6f + 3f * (dot * 2f) + 8f;
            Place(bg.rectTransform, -6f, -6f, w + 6f, s + 12f);
            indicatorSquare = NewImage("Square", indicator, indicatorColor);
            Place(indicatorSquare.rectTransform, 0f, 0f, s, s);
            for (int i = 0; i < 3; i++)
            {
                dots[i] = NewImage("Dot" + i, indicator, new Color(indicatorColor.r, indicatorColor.g, indicatorColor.b, 0.75f));
                Place(dots[i].rectTransform, s + 6f + i * dot * 2f, 0f, dot, dot);
            }
            indicator.gameObject.SetActive(false);
        }
    }

    private void SyncContainer()
    {
        var rt = text.rectTransform;
        if (container.parent != rt.parent) container.SetParent(rt.parent, false);
        int ti = rt.GetSiblingIndex();
        int ci = container.GetSiblingIndex();
        if (ci != ti - 1) container.SetSiblingIndex(ci < ti ? ti - 1 : ti);
        if (container.anchorMin != rt.anchorMin) container.anchorMin = rt.anchorMin;
        if (container.anchorMax != rt.anchorMax) container.anchorMax = rt.anchorMax;
        if (container.pivot != rt.pivot)
        {
            container.pivot = rt.pivot;
            // Balken und "■ ..." haengen am Pivot des Textes. Aendert sich der Pivot
            // (z. B. im Ending, wo der Text in die Bildmitte gesetzt wird), muessen
            // sie neu verankert werden - sonst sitzen sie um die halbe Texthoehe versetzt.
            foreach (var b in bars)
                if (b != null) SetupRect(b.rectTransform, container.pivot, Vector2.zero);
            if (indicator != null) SetupRect(indicator, container.pivot, Vector2.zero);
            dirty = true;
        }
        if (container.anchoredPosition != rt.anchoredPosition) container.anchoredPosition = rt.anchoredPosition;
        if (container.sizeDelta != rt.sizeDelta) container.sizeDelta = rt.sizeDelta;
        if (container.localScale != rt.localScale) container.localScale = rt.localScale;
        if (container.localRotation != rt.localRotation) container.localRotation = rt.localRotation;
    }

    void LateUpdate()
    {
        if (text == null || container == null) return;
        SyncContainer();

        var size = text.rectTransform.rect.size;
        if (text.maxVisibleCharacters != lastMaxVisible || !ReferenceEquals(text.text, lastText) && text.text != lastText
            || size != lastSize || !Mathf.Approximately(text.fontSize, lastFontSize))
            dirty = true;

        if (dirty)
        {
            dirty = false;
            lastMaxVisible = text.maxVisibleCharacters;
            lastText = text.text;
            lastSize = size;
            lastFontSize = text.fontSize;
            Rebuild();
        }
        AnimateIndicator();
    }

    private void Rebuild()
    {
        text.ForceMeshUpdate();
        var ti = text.textInfo;
        int maxVis = text.maxVisibleCharacters;
        int used = 0;
        float minLeft = float.MaxValue, lowest = float.MaxValue;
        bool any = false;

        for (int l = 0; l < ti.lineCount; l++)
        {
            var li = ti.lineInfo[l];
            int first = -1, last = -1;
            for (int c = li.firstCharacterIndex; c <= li.lastCharacterIndex && c < ti.characterCount; c++)
            {
                if (c >= maxVis) break;
                if (!ti.characterInfo[c].isVisible) continue;
                if (first < 0) first = c;
                last = c;
            }
            if (first < 0) continue;

            float left = ti.characterInfo[first].origin;
            float right = ti.characterInfo[last].xAdvance;
            float x = Mathf.Round(left - padding.x);
            float y = Mathf.Round(li.descender - padding.y);
            float w = Mathf.Round(right - left + padding.x * 2f);
            float h = Mathf.Round(li.ascender - li.descender + padding.y * 2f);

            var bar = GetBar(used++);
            Place(bar.rectTransform, x, y, w, h);
            if (bar.color != barColor) bar.color = barColor;

            minLeft = Mathf.Min(minLeft, x);
            lowest = Mathf.Min(lowest, y);
            any = true;
        }
        for (int i = used; i < bars.Count; i++)
            if (bars[i].gameObject.activeSelf) bars[i].gameObject.SetActive(false);

        HasContent = any;
        LastBottom = any ? lowest : 0f;
        typing = any && maxVis < ti.characterCount;

        if (indicator != null)
        {
            bool show = any && !IndicatorSuppressed;
            if (indicator.gameObject.activeSelf != show) indicator.gameObject.SetActive(show);
            if (show) indicator.anchoredPosition = new Vector2(minLeft + 6f, lowest - indicatorGap - indicatorSize - 6f);
        }
    }

    private void AnimateIndicator()
    {
        if (indicator == null) return;
        bool show = HasContent && !IndicatorSuppressed;
        if (indicator.gameObject.activeSelf != show) indicator.gameObject.SetActive(show);
        if (!show) return;

        float t = Time.unscaledTime;
        if (typing)
        {
            // waehrend getippt wird: Punkte laufen
            int n = (int)(t * 4f) % 4;
            for (int i = 0; i < 3; i++) dots[i].enabled = i < n;
            indicatorSquare.enabled = true;
        }
        else
        {
            // fertig: Punkte stehen, Quadrat blinkt langsam
            for (int i = 0; i < 3; i++) dots[i].enabled = true;
            indicatorSquare.enabled = Mathf.Repeat(t, 1.1f) < 0.75f;
        }
    }

    // ---------------------------------------------------
    private Image GetBar(int i)
    {
        while (bars.Count <= i)
        {
            var img = NewImage("Bar" + bars.Count, container, barColor);
            img.transform.SetSiblingIndex(bars.Count);
            bars.Add(img);
        }
        var b = bars[i];
        if (!b.gameObject.activeSelf) b.gameObject.SetActive(true);
        return b;
    }

    private Image NewImage(string n, Transform parent, Color c)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(Image));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        SetupRect(img.rectTransform, container.pivot, Vector2.zero);
        return img;
    }

    private static void SetupRect(RectTransform r, Vector2 anchor, Vector2 pivot)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot;
    }

    private static void Place(RectTransform r, float x, float y, float w, float h)
    {
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(w, h);
    }
}
