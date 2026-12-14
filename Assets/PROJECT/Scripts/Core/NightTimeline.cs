using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dades d'una nit. Cada entrada associa una hora amb un identificador d'acció.
/// L'estat d'execució es guarda a EventScheduler, no en aquest asset.
/// </summary>
[CreateAssetMenu(fileName = "NightTimeline", menuName = "Hell-Porter-VR/Night Timeline")]
public sealed class NightTimeline : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        [Range(0, 23)]
        public int hour;

        [Range(0, 59)]
        public int minute;

        [Tooltip("Identificador que rebran els sistemes del joc. Exemple: prova_0100.")]
        public string eventId;

        public int TotalMinutes => hour * 60 + minute;
        public float TimeInHours => TotalMinutes / 60f;
    }

    [SerializeField]
    List<Entry> events = new List<Entry>();

    public IReadOnlyList<Entry> Events => events;
}
