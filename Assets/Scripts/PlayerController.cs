using System;
using UnityEngine;

/// <summary>
/// Controls the 3D endless runner player ("Street Dash"):
/// automatic forward running with accelerating speed, smooth 3-lane switching,
/// jumping, safe obstacle top-landing, and Game Over collision handling.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Forward Movement")]
    [SerializeField] private float startSpeed = 10f;
    [SerializeField] private float maxSpeed = 28f;
    [SerializeField] private float speedIncreaseRate = 0.35f;

    [Header("Lane Switching")]
    [SerializeField] private float laneDistance = 3f;
    [SerializeField] private float laneSwitchSpeed = 12f;

    [Header("Jumping & Gravity")]
    [SerializeField] private float jumpForce = 11f;
    [SerializeField] private float gravity = -28f;

    [Header("Collisions & Tags")]
    [SerializeField] private string obstacleTag = "Obstacle";
    [SerializeField] private string enemyTag = "Enemy";
    [SerializeField] private string powerUpTag = "PowerUp";
    [SerializeField] private float topLandingNormalThreshold = 0.6f;

    [Header("Weapons")]
    [SerializeField] private WeaponSystem weaponSystem;

    [Header("Audio")]
    [SerializeField] private AudioSource sfxAudioSource;
    [SerializeField] private AudioClip footstepClip;
    [SerializeField] private float footstepInterval = 0.35f;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip crashClip;

    [Header("Particles")]
    [SerializeField] private ParticleSystem dirtParticle;
    [SerializeField] private ParticleSystem explosionParticle;

    private CharacterController controller;
    private Animator animator;
    private float currentSpeed;
    private int currentLane; // -1 = Left, 0 = Center, 1 = Right
    private float verticalVelocity;
    private float footstepTimer;
    private bool wasGrounded;
    private float baseMaxSpeed;
    private float baseSpeedIncreaseRate;

    public bool IsGameOver { get; private set; }
    public float CurrentSpeed => currentSpeed;
    public int CurrentLane => currentLane;
    public float LaneDistance => laneDistance;
    public float CurrentLaneX => currentLane * laneDistance;

    public event Action OnGameOver;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (sfxAudioSource == null)
        {
            sfxAudioSource = GetComponent<AudioSource>();
        }

        if (weaponSystem == null)
        {
            weaponSystem = GetComponent<WeaponSystem>();
        }

        CacheAnimatorAndDisableRootMotion();

        baseMaxSpeed = maxSpeed;
        baseSpeedIncreaseRate = speedIncreaseRate;
        currentSpeed = startSpeed;
        currentLane = 0;
        wasGrounded = controller.isGrounded;
    }

    private void Start()
    {
        CacheAnimatorAndDisableRootMotion();
    }

    private void OnEnable()
    {
        if (IsGameOver)
        {
            return;
        }

        CacheAnimatorAndDisableRootMotion();

        if (animator != null)
        {
            animator.SetFloat("Speed_f", 1.0f);
            animator.SetBool("Static_b", false);
        }

        if (dirtParticle != null && !dirtParticle.isPlaying)
        {
            dirtParticle.Play();
        }
    }

    private void OnDisable()
    {
        if (!IsGameOver)
        {
            StopParticles(dirtParticle);
            if (animator != null)
            {
                animator.SetFloat("Speed_f", 0f);
            }
        }
    }

    private void CacheAnimatorAndDisableRootMotion()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;
        }
    }

    /// <summary>
    /// Applies difficulty-based scaling to progressive acceleration and top speed.
    /// </summary>
    public void SetDifficultyScaling(float speedRateMultiplier, float maxSpeedMultiplier)
    {
        speedIncreaseRate = baseSpeedIncreaseRate * Mathf.Max(0.1f, speedRateMultiplier);
        maxSpeed = Mathf.Max(startSpeed, baseMaxSpeed * Mathf.Max(0.1f, maxSpeedMultiplier));
    }

    private void Update()
    {
        if (IsGameOver)
        {
            return;
        }

        HandleLaneInput();
        HandleJumpInput();
        MovePlayer();
        UpdateGroundedAndFootsteps();
    }

    private void HandleLaneInput()
    {
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
        {
            currentLane = Mathf.Max(-1, currentLane - 1);
        }
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            currentLane = Mathf.Min(1, currentLane + 1);
        }
    }

    private void HandleJumpInput()
    {
        if (controller.isGrounded)
        {
            if (verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                verticalVelocity = jumpForce;
                PlayClip(jumpClip);
                if (animator != null)
                {
                    animator.SetTrigger("Jump_trig");
                }
                StopParticles(dirtParticle);
            }
        }
    }

    private void MovePlayer()
    {
        currentSpeed = Mathf.Min(maxSpeed, currentSpeed + speedIncreaseRate * Time.deltaTime);
        verticalVelocity += gravity * Time.deltaTime;

        float targetX = currentLane * laneDistance;
        float smoothedX = Mathf.Lerp(
            transform.position.x,
            targetX,
            1f - Mathf.Exp(-laneSwitchSpeed * Time.deltaTime)
        );
        float deltaX = smoothedX - transform.position.x;

        Vector3 motion = new Vector3(
            deltaX,
            verticalVelocity * Time.deltaTime,
            currentSpeed * Time.deltaTime
        );

        controller.Move(motion);
    }

    private void UpdateGroundedAndFootsteps()
    {
        bool isGrounded = controller.isGrounded;

        if (!wasGrounded && isGrounded)
        {
            PlayParticles(dirtParticle);
            footstepTimer = 0f;
        }

        if (isGrounded)
        {
            footstepTimer += Time.deltaTime;
            if (footstepTimer >= footstepInterval)
            {
                footstepTimer = 0f;
                PlayClip(footstepClip);
            }
        }
        else
        {
            footstepTimer = 0f;
        }

        wasGrounded = isGrounded;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (IsGameOver)
        {
            return;
        }

        if (hit.gameObject.CompareTag(enemyTag))
        {
            TriggerGameOver();
            return;
        }

        if (hit.gameObject.CompareTag(obstacleTag))
        {
            if (hit.normal.y >= topLandingNormalThreshold)
            {
                return;
            }

            TriggerGameOver();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsGameOver)
        {
            return;
        }

        if (other.CompareTag(powerUpTag))
        {
            if (weaponSystem != null)
            {
                weaponSystem.CollectPowerUp(other.gameObject);
            }

            return;
        }

        if (other.CompareTag(enemyTag))
        {
            TriggerGameOver();
        }
    }

    private void TriggerGameOver()
    {
        if (IsGameOver)
        {
            return;
        }

        IsGameOver = true;
        if (animator != null)
        {
            animator.SetBool("Death_b", true);
            animator.SetInteger("DeathType_int", 1);
        }
        StopParticles(dirtParticle);
        PlayClip(crashClip);
        PlayParticles(explosionParticle);
        Debug.Log("Game Over!");
        OnGameOver?.Invoke();
    }

    private void PlayClip(AudioClip clip)
    {
        if (sfxAudioSource != null && clip != null)
        {
            sfxAudioSource.PlayOneShot(clip);
        }
    }

    private void PlayParticles(ParticleSystem particles)
    {
        if (particles != null)
        {
            particles.Play();
        }
    }

    private void StopParticles(ParticleSystem particles)
    {
        if (particles != null)
        {
            particles.Stop();
        }
    }
}
