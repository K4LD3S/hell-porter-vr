using System;
using System.Collections;
using UnityEngine;

public enum EnemyState
{
    Idle,
    OnCamera,
    Peeking,
    AtDoor,
    Jumpscare
}

public class EnemyAI : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private Collider hitbox;

    [Header("Rage")]
    [SerializeField, Range(0, 100)] private float initialRage = 0f;
    [SerializeField] private float ragePerSecond = 0.12f;
    [SerializeField] private float batteryRageBonus = 0.28f;

    [Header("Camera Duration")]
    [SerializeField] private float cameraSlow = 12f;
    [SerializeField] private float cameraFast = 4f;

    [Header("Peeking Duration")]
    [SerializeField] private float peekSlow = 9f;
    [SerializeField] private float peekFast = 3f;

    [Header("At Door Duration")]
    [SerializeField] private float doorSlow = 5f;
    [SerializeField] private float doorFast = 2.5f;

    [Header("Throwable Objects")]
    [SerializeField] private float minHitSpeed = 1.5f;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource enemyAudio3D;
    [SerializeField] private AudioSource jumpscareAudio2D;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip onCameraSound;
    [SerializeField] private AudioClip peekingSound;
    [SerializeField] private AudioClip atDoorSound;
    [SerializeField] private AudioClip retreatSound;
    [SerializeField] private AudioClip jumpscareSound;

    [Header("Audio Settings")]
    [SerializeField] private bool loopPeekingSound = true;
    [SerializeField] private bool loopAtDoorSound = false;
    [SerializeField, Range(0f, 1f)] private float retreatVolume = 0.6f;

    [Header("Debug")]
    [SerializeField] private EnemyState state;
    [SerializeField, Range(0, 100)] private float rage;

    private EnemyOffice office;
    private EnemySide side;
    private Coroutine attackRoutine;
    private bool approachReserved;
    private bool blackoutLocked;

    private Transform originalParent;
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    public EnemyState State => state;
    public float Rage => rage;
    public bool IsBlackoutLocked => blackoutLocked;

    public event Action<EnemyAI> OnRetreated;
    public event Action<EnemyAI> OnCaught;

    private void Awake()
    {
        originalParent = transform.parent;
        originalLocalPosition = transform.localPosition;
        originalLocalRotation = transform.localRotation;

        if (hitbox == null)
            hitbox = GetComponent<Collider>();

        ResetEnemy();
    }

    private void PlayEnemySound(AudioClip clip, bool loop)
    {
        if (enemyAudio3D == null)
            return;

        enemyAudio3D.Stop();
        enemyAudio3D.loop = loop;
        enemyAudio3D.clip = clip;