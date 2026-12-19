using System;
using UnityEngine;

/// <summary>
/// Moves Cow and Chicken enemies along the track toward the player, cleans them up
/// once behind the player, and spawns hit-burst VFX, SFX, and kill-point hooks
/// when destroyed by a player projectile.
/// </summary>
public class EnemyBehavior : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float destroyBehindPlayerDistance = 15f;
    [SerializeField] private float fallbackDestroyZ = -20f;
    [SerializeField] private Transform playerTransform;

    [Header("Hit & Death Effects")]
    [SerializeField] private ParticleSystem hitBurstParticlePrefab;
    [SerializeField] private Vector3 hitEffectOffset = new Vector3(0f, 1f, 0f);
    [SerializeField] private AudioClip hitDeathClip;
    [SerializeField] [Range(0f, 1f)] private float hitDeathVolume = 1f;

    [Header("Scoring")]
    [SerializeField] private int killPoints = 50;

    private bool isDefeated;

    /// <summary>
    /// Invoked whenever an enemy is destroyed by a projectile.
    /// GameManager in Chunk 3 subscribes to this event to add bonus kill points.
    /// </summary>
    public static event Action<int> OnEnemyDefeated;

    public int KillPoints => killPoints;

    private void Start()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }
    }

    private void Update()
    {
        transform.Translate(Vector3.back * (moveSpeed * Time.deltaTime), Space.World);

        if (playerTransform != null)
        {
            if (transform.position.z < playerTransform.position.z - destroyBehindPlayerDistance)
            {
                Destroy(gameObject);
            }
        }
        else if (transform.position.z < fallbackDestroyZ)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Called by Projectile when this enemy is hit. Spawns hit VFX/SFX,
    /// triggers bonus kill points, and destroys the enemy.
    /// </summary>
    public void OnHitByProjectile()
    {
        if (isDefeated)
        {
            return;
        }

        isDefeated = true;

        if (hitBurstParticlePrefab != null)
        {
            ParticleSystem burst = Instantiate(
                hitBurstParticlePrefab,
                transform.position + hitEffectOffset,
                Quaternion.identity
            );
            burst.Play();

            float destroyDelay = Mathf.Max(2f, burst.main.duration + burst.main.startLifetime.constantMax);
            Destroy(burst.gameObject, destroyDelay);
        }

        if (hitDeathClip != null)
        {
            AudioSource.PlayClipAtPoint(hitDeathClip, transform.position, hitDeathVolume);
        }

        AwardKillPoints(killPoints);
        Destroy(gameObject);
    }

    /// <summary>
    /// Placeholder score hook that forwards points to GameManager in Chunk 3.
    /// </summary>
    public virtual void AwardKillPoints(int points)
    {
        Debug.Log($"[EnemyBehavior] Enemy defeated! +{points} points.");
        OnEnemyDefeated?.Invoke(points);
    }
}
