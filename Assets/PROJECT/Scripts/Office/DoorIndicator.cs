using UnityEngine;

public class DoorIndicator : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color openColor = Color.green;
    [SerializeField] private Color closedColor = Color.red;
    [SerializeField] private float emissionIntensity = 2.5f;

    private Material runtimeMaterial;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();

        if (targetRenderer != null)
        {
            // Crea una còpia del material per aquest objecte
            runtimeMaterial = targetRenderer.material;
        }
    }

    public void SetDoorState(bool isClosed)
    {
        if (runtimeMaterial == null)
            return;

        Color c = isClosed ? closedColor : openColor;

        // Color base
        if (runtimeMaterial.HasProperty("_BaseColor"))
            runtimeMaterial.SetColor("_BaseColor", c);

        // Emissió
        if (runtimeMaterial.HasProperty("_EmissionColor"))
        {
            runtimeMaterial.EnableKeyword("_EMISSION");
            runtimeMaterial.SetColor("_EmissionColor", c * emissionIntensity);
        }
    }
}