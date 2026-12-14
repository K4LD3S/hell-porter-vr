using UnityEngine;

/// <summary>
/// Eines de prova del rellotge. Afegir al mateix objecte que GameClock.
/// Executar les ordres des del menú del component durant el mode Play.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(GameClock))]
public sealed class NightDebugTools : MonoBehaviour
{
    GameClock clock;

    void OnEnable()
    {
        clock = GetComponent<GameClock>();
        clock.OnHourChanged += LogHour;
        clock.OnNightEnd += LogEnd;
        clock.OnNightReset += LogReset;
    }

    void OnDisable()
    {
        if (clock == null)
            return;

        clock.OnHourChanged -= LogHour;
        clock.OnNightEnd -= LogEnd;
        clock.OnNightReset -= LogReset;
    }

    [ContextMenu("Debug/Velocitat x1")]
    void SpeedNormal()
    {
        ChangeSpeed(1f);
    }

    [ContextMenu("Debug/Velocitat x5")]
    void SpeedFast()
    {
        ChangeSpeed(5f);
    }

    [ContextMenu("Debug/Velocitat x20")]
    void SpeedVeryFast()
    {
        ChangeSpeed(20f);
    }

    [ContextMenu("Debug/Pausar rellotge")]
    void PauseClock()
    {
        if (!TryGetPlayingClock())
            return;

        clock.Pause();
        Debug.Log("[NIT] Rellotge pausat.", this);
    }

    [ContextMenu("Debug/Reprendre rellotge")]
    void ResumeClock()
    {
        if (!TryGetPlayingClock())
            return;

        clock.Resume();
        Debug.Log("[NIT] Rellotge reprès.", this);
    }

    [ContextMenu("Debug/Reiniciar rellotge")]
    void ResetClock()
    {
        if (TryGetPlayingClock())
            clock.ResetNight();
    }

    void ChangeSpeed(float speed)
    {
        if (!TryGetPlayingClock())
            return;

        clock.SetSpeed(speed);
        Debug.Log($"[NIT] Velocitat del rellotge: x{speed:0.##}.", this);
    }

    bool TryGetPlayingClock()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[NIT] Entra al mode Play per fer aquesta prova.", this);
            return false;
        }

        if (clock == null)
            clock = GetComponent<GameClock>();

        return clock != null;
    }

    void LogHour(int hour)
    {
        Debug.Log($"[NIT] Hora: {hour:00}:00", this);
    }

    void LogEnd()
    {
        Debug.Log("[NIT] Final de la nit.", this);
    }

    void LogReset()
    {
        Debug.Log($"[NIT] Rellotge reiniciat. Velocitat: x{clock.clockSpeed:0.##}.", this);
    }
}
