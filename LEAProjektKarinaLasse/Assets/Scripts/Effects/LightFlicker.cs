using UnityEngine;

// =====================================================
// LEICHTES FLACKERN FÜR LAMPEN (z. B. alte Glühbirne)
// Lässt die Lichtstärke etwas schwanken (Rauschen + seltene kurze
// Aussetzer) und das Leuchten des Lampen-Materials im gleichen Takt.
// Im Inspector mit 'flicker' an/aus schaltbar.
// =====================================================
[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    [Tooltip("Flackern an/aus")]
    public bool flicker = true;
    [Tooltip("Wie stark die Helligkeit schwankt (0 = gar nicht, 0,3 = deutlich)")]
    [Range(0f, 1f)] public float strength = 0.15f;
    [Tooltip("Wie schnell es flackert")]
    public float speed = 6f;
    [Tooltip("Wie oft pro Sekunde ein kurzer Aussetzer passieren kann")]
    public float dropoutsPerSecond = 0.15f;
    [Tooltip("Optional: das Leuchten dieses Renderers flackert mit (HDRP-Emission)")]
    public Renderer emissiveRenderer;

    private static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");
    private Light lamp;
    private float baseIntensity, seed, dropoutTimer;
    private Color baseEmissive;
    private bool hasEmissive;
    private MaterialPropertyBlock block;

    void Awake()
    {
        lamp = GetComponent<Light>();
        baseIntensity = lamp.intensity;
        seed = Random.value * 100f;
        if (emissiveRenderer != null && emissiveRenderer.sharedMaterial != null && emissiveRenderer.sharedMaterial.HasProperty(EmissiveColorId))
        {
            baseEmissive = emissiveRenderer.sharedMaterial.GetColor(EmissiveColorId);
            block = new MaterialPropertyBlock();
            hasEmissive = true;
        }
    }

    void Update()
    {
        float k = 1f;
        if (flicker)
        {
            k = 1f + (Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f) * strength;
            if (dropoutTimer > 0f) { dropoutTimer -= Time.deltaTime; k *= 0.35f; }
            else if (Random.value < dropoutsPerSecond * Time.deltaTime) dropoutTimer = Random.Range(0.04f, 0.12f);
        }
        lamp.intensity = baseIntensity * k;
        if (hasEmissive)
        {
            emissiveRenderer.GetPropertyBlock(block);
            block.SetColor(EmissiveColorId, baseEmissive * k);
            emissiveRenderer.SetPropertyBlock(block);
        }
    }

    void OnDisable()
    {
        if (lamp != null) lamp.intensity = baseIntensity;
        if (hasEmissive && emissiveRenderer != null) emissiveRenderer.SetPropertyBlock(null);
    }
}
