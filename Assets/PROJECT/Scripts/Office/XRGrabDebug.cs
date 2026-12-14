using UnityEngine;

/// <summary>
/// Diagnosi de la prova greybox del jugador.
/// Connecta Select Entered a LogGrab i Select Exited a LogRelease
/// des dels esdeveniments de l'XR Grab Interactable a l'Inspector.
/// </summary>
[DisallowMultipleComponent]
public sealed class XRGrabDebug : MonoBehaviour
{
    public void LogGrab()
    {
        Debug.Log($"[XR] Agafat: {gameObject.name}", this);
    }

    public void LogRelease()
    {
        Debug.Log($"[XR] Deixat anar: {gameObject.name}", this);
    }
}
