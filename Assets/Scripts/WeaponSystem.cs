using System;
using UnityEngine;

/// <summary>
/// Supported weapon power-up types in Street Dash.
/// </summary>
public enum WeaponType
{
    None,
    Bottle,
    Pizza
}

/// <summary>
/// Handles collecting Bottle/Pizza weapon pickups with instant equip and activation,
/// showing the held weapon visual prop, throwing projectiles along the current lane
/// with Left Click, and exposing weapon state for the HUD.
/// </summary>
public class WeaponSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Transform firePoint;

    [Header("Projectile Prefabs")]
    [SerializeField] private GameObject bottleProjectilePrefab;
    [SerializeField] private GameObject pizzaProjectilePrefab;

    [Header("Held Weapon Visuals")]
    [SerializeField] private GameObject heldBottleVisual;
    [SerializeField] private GameObject heldPizzaVisual;

    [Header("Firing Settings")]
    [SerializeField] private float spawnHeightOffset = 1.0f;
    [SerializeField] private float spawnForwardOffset = 1.5f;
    [SerializeField] private float fireCooldown = 0.25f;

    [Header("Audio")]
    [SerializeField] private AudioSource sfxAudioSource;
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private AudioClip activateClip;
    [SerializeField] private AudioClip fireClip;

    [Header("Particles")]
    [SerializeField] private ParticleSystem activateGlowParticles;

    private float nextFireTime;

    public WeaponType HeldWeapon { get; private set; } = WeaponType.None;
    public bool IsWeaponActive { get; private set; }
    public string CurrentWeaponName => HeldWeapon == WeaponType.None ? "None" : HeldWeapon.ToString();

    public event Action<WeaponType, bool> OnWeaponStateChanged;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (sfxAudioSource == null)
        {
            sfxAudioSource = GetComponent<AudioSource>();
        }

        UpdateHeldWeaponVisuals();
    }

    private void Update()
    {
        if (playerController != null && playerController.IsGameOver)
        {
            return;
        }

        // Left Click immediately throws a projectile forward along the current lane.
        if (Input.GetMouseButtonDown(0))
        {
            TryFireProjectile();
        }
    }

    /// <summary>
    /// Instantly equips and activates a Bottle or Pizza weapon, replacing any currently held weapon.
    /// </summary>
    public void CollectPowerUp(WeaponType type)
    {
        if (type == WeaponType.None)
        {
            return;
        }

        HeldWeapon = type;
        IsWeaponActive = true;

        UpdateHeldWeaponVisuals();
        PlayClip(pickupClip);
        PlayParticles(activateGlowParticles);
        OnWeaponStateChanged?.Invoke(HeldWeapon, IsWeaponActive);
    }

    /// <summary>
    /// Equips and activates a Bottle or Pizza weapon from a track pickup and destroys the pickup object.
    /// </summary>
    public void CollectPowerUp(GameObject pickupObject)
    {
        if (pickupObject == null)
        {
            return;
        }

        WeaponType collectedType = ResolveWeaponType(pickupObject);
        if (collectedType == WeaponType.None)
        {
            collectedType = WeaponType.Bottle;
        }

        CollectPowerUp(collectedType);

        Destroy(pickupObject);
    }

    /// <summary>
    /// Clears the held weapon, hides held visuals, and notifies HUD listeners.
    /// </summary>
    public void ClearWeapon()
    {
        HeldWeapon = WeaponType.None;
        IsWeaponActive = false;

        UpdateHeldWeaponVisuals();
        OnWeaponStateChanged?.Invoke(HeldWeapon, IsWeaponActive);
    }

    /// <summary>
    /// Formatted weapon status string for the HUD in Chunk 3.
    /// </summary>
    public string GetWeaponHUDText()
    {
        if (HeldWeapon == WeaponType.None)
        {
            return "None";
        }

        return IsWeaponActive ? $"{HeldWeapon} (Active)" : $"{HeldWeapon} (Ready)";
    }

    private WeaponType ResolveWeaponType(GameObject pickupObject)
    {
        WeaponPickup pickup = pickupObject.GetComponent<WeaponPickup>();
        if (pickup == null)
        {
            pickup = pickupObject.GetComponentInParent<WeaponPickup>();
        }

        if (pickup != null)
        {
            return pickup.WeaponType;
        }

        string lowerName = pickupObject.name.ToLowerInvariant();
        if (lowerName.Contains("pizza"))
        {
            return WeaponType.Pizza;
        }

        if (lowerName.Contains("bottle") || lowerName.Contains("wine"))
        {
            return WeaponType.Bottle;
        }

        return WeaponType.Bottle;
    }

    private void UpdateHeldWeaponVisuals()
    {
        if (heldBottleVisual != null)
        {
            heldBottleVisual.SetActive(IsWeaponActive && HeldWeapon == WeaponType.Bottle);
        }

        if (heldPizzaVisual != null)
        {
            heldPizzaVisual.SetActive(IsWeaponActive && HeldWeapon == WeaponType.Pizza);
        }
    }

    private void TryFireProjectile()
    {
        if (!IsWeaponActive || HeldWeapon == WeaponType.None)
        {
            return;
        }

        if (Time.time < nextFireTime)
        {
            return;
        }

        GameObject projectilePrefab = GetProjectilePrefab(HeldWeapon);
        if (projectilePrefab == null)
        {
            Debug.LogWarning($"[WeaponSystem] No projectile prefab assigned for {HeldWeapon}.", this);
            return;
        }

        Vector3 spawnPosition = GetLaneSpawnPosition();
        Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);

        nextFireTime = Time.time + fireCooldown;
        PlayClip(fireClip);
    }

    private GameObject GetProjectilePrefab(WeaponType weaponType)
    {
        switch (weaponType)
        {
            case WeaponType.Bottle:
                return bottleProjectilePrefab;
            case WeaponType.Pizza:
                return pizzaProjectilePrefab;
            default:
                return null;
        }
    }

    private Vector3 GetLaneSpawnPosition()
    {
        float laneX = playerController != null ? playerController.CurrentLaneX : transform.position.x;

        if (firePoint != null)
        {
            return new Vector3(laneX, firePoint.position.y, firePoint.position.z);
        }

        return new Vector3(
            laneX,
            transform.position.y + spawnHeightOffset,
            transform.position.z + spawnForwardOffset
        );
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
}
