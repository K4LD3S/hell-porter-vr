using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Emet cada entrada de la timeline una vegada per nit.
/// Si s'activa tard, executa les entrades pendents que ja han arribat a l'hora.
/// </summary>
[DisallowMultipleComponent]
public sealed class EventScheduler : MonoBehaviour
{
    [SerializeField]
    [Tooltip("El mateix GameClock que utilitzen ClockDisplay i NightDebugTools.")]
    GameClock clock;

    [SerializeField]
    NightTimeline timeline;

    public event Action<string> OnEventTriggered;

    readonly List<NightTimeline.Entry> scheduled = new List<NightTimeline.Entry>();
    GameClock connectedClock;
    int nextEvent;
    int resetVersion;

    void Awake()
    {
        if (clock == null || timeline == null)
        {
            Debug.LogError("[EVENT SCHEDULER] Assigna Clock i Timeline abans de prémer Play.", this);
            enabled = false;
            return;
        }

        connectedClock = clock;

        // Mantenim el reinici connectat encara que es desactivi aquest component.
        // El processament sí que comprova isActiveAndEnabled.
        connectedClock.OnNightReset += PrepareNight;
        connectedClock.OnHourChanged += HandleHourChanged;
        PrepareNight();
    }

    void OnDestroy()
    {
        if (connectedClock == null)
            return;

        connectedClock.OnNightReset -= PrepareNight;
        connectedClock.OnHourChanged -= HandleHourChanged;
    }

    void LateUpdate()
    {
        // Cobreix hores amb minuts, com les 02:30, després de l'Update del rellotge.
        ProcessDueEvents();
    }

    void HandleHourChanged(int hour)
    {
        // També processa les 06:00 abans que GameClock emeti OnNightEnd.
        ProcessDueEvents();
    }

    void PrepareNight()
    {
        resetVersion++;
        nextEvent = 0;
        scheduled.Clear();

        if (timeline == null || connectedClock == null)
            return;

        // OrderBy conserva l'ordre de la llista quan dues hores coincideixen.
        // Entry és un struct: aquesta llista conté còpies de les dades de l'asset.
        foreach (var entry in timeline.Events.OrderBy(e => e.TotalMinutes))
        {
            if (string.IsNullOrWhiteSpace(entry.eventId) ||
                entry.hour < 0 || entry.hour > 23 ||
                entry.minute < 0 || entry.minute > 59)
            {
                Debug.LogWarning("[EVENT SCHEDULER] Entrada ignorada: revisa Hour, Minute i Event Id.", this);
                continue;
            }

            if (entry.TimeInHours < connectedClock.startHour ||
                entry.TimeInHours > connectedClock.endHour)
            {
                Debug.LogWarning($"[EVENT SCHEDULER] Entrada fora de l'horari de la nit: {entry.eventId}.", this);
                continue;
            }

            scheduled.Add(entry);
        }

        // El reinici només prepara les dades. Les accions s'emeten en processar l'hora.
    }

    void ProcessDueEvents()
    {
        if (!isActiveAndEnabled || connectedClock == null)
            return;

        int version = resetVersion;
        float currentHour = connectedClock.CurrentHour;

        // Processa totes les entrades vençudes, encara que el rellotge avanci molt.
        while (nextEvent < scheduled.Count &&
               scheduled[nextEvent].TimeInHours <= currentHour)
        {
            var entry = scheduled[nextEvent];
            nextEvent++; // Abans del callback, per no repetir aquesta entrada.
            OnEventTriggered?.Invoke(entry.eventId);

            // Un receptor pot reiniciar la nit o desactivar el scheduler.
            if (version != resetVersion || !isActiveAndEnabled)
                return;
        }
    }
}
