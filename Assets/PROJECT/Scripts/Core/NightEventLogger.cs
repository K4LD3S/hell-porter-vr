using UnityEngine;

/// <summary>
/// Receptor de prova. Afegir al mateix objecte que EventScheduler.
/// Escolta l'esdeveniment C# i mostra l'identificador a la Console.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(EventScheduler))]
public sealed class NightEventLogger : MonoBehaviour
{
    EventScheduler scheduler;

    void OnEnable()
    {
        scheduler = GetComponent<EventScheduler>();
        scheduler.OnEventTriggered += LogEvent;
    }

    void OnDisable()
    {
        if (scheduler != null)
            scheduler.OnEventTriggered -= LogEvent;
    }

    void LogEvent(string eventId)
    {
        Debug.Log($"[ESDEVENIMENT] {eventId}", this);
    }
}
