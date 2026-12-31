
using UnityEngine;

public class ObjectHighlightEffect : MonoBehaviour
{
    [Header("Hover Settings")]
    public float hoverHeight = 0.06f;
    public float hoverSpeed = 2f;

    [Header("Glow Settings")]
    public Color glowColor = new Color(1f, 0.8f, 0.15f);
    public float glowIntensity = 1.5f;

    private Renderer[] renderers;
    private Material[][] originalMaterials;
    private Material[][] highlightMaterials;

    private Vector3 initialLocalPosition;

    private bool isHighlighted;
    private bool isPlaybackActive;

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;

        renderers = GetComponentsInChildren<Renderer>(true);

        originalMaterials = new Material[renderers.Length][];
        highlightMaterials = new Material[renderers.Length][];

        for (int i = 0; i < renderers.Length; i++)
        {
            originalMaterials[i] = renderers[i].sharedMaterials;

            highlightMaterials[i] =
                new Material[originalMaterials[i].Length];

            for (int j = 0; j < originalMaterials[i].Length; j++)
            {
                Material original = originalMaterials[i][j];

                if (original == null)
                    continue;

                Material instance = new Material(original);

                if (instance.HasProperty("_EmissionColor"))
                {
                    instance.EnableKeyword("_EMISSION");
                    instance.SetColor(
                        "_EmissionColor",
                        glowColor * glowIntensity
                    );
                }

                highlightMaterials[i][j] = instance;
            }
        }
    }

    public void SetHighlight(bool enabled)
    {
        if (isHighlighted == enabled)
            return;

        isHighlighted = enabled;

        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sharedMaterials = enabled
                ? highlightMaterials[i]
                : originalMaterials[i];
        }

        if (!enabled)
        {
            transform.localPosition = initialLocalPosition;
        }
    }

    public void SetPlaybackActive(bool active)
    {
        isPlaybackActive = active;

        if (!active)
        {
            transform.localPosition = initialLocalPosition;
        }
    }

    private void Update()
    {
        if (!isHighlighted || !isPlaybackActive)
            return;

        float hoverOffset =
            Mathf.Sin(Time.time * hoverSpeed) * hoverHeight;

        transform.localPosition =
            initialLocalPosition + Vector3.up * hoverOffset;
    }

    private void OnDisable()
    {
        SetHighlight(false);
        SetPlaybackActive(false);
    }

    private void OnDestroy()
    {
        if (highlightMaterials == null)
            return;

        foreach (Material[] materials in highlightMaterials)
        {
            foreach (Material material in materials)
            {
                if (material != null)
                    Destroy(material);
            }
        }
    }
}

