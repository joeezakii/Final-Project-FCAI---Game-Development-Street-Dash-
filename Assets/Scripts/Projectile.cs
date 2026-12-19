using UnityEngine;

/// <summary>
/// Moves fired Bottle or Pizza projectiles forward along +Z and destroys
/// Enemy-tagged targets on impact.
/// </summary>
public class Projectile : MonoBehaviour
{
    [Header("Movement & Lifetime")]
    [SerializeField] private float speed = 35f;
    [SerializeField] private float maxLifetime = 3f;
    [SerializeField] private float spinSpeed = 360f;

    [Header("Collision")]
    [SerializeField] private string enemyTag = "Enemy";

    private bool hasHit;

    private void Start()
    {
        Destroy(gameObject, maxLifetime);
    }

    private void Update()
    {
        transform.Translate(Vector3.forward * (speed * Time.deltaTime), Space.World);

        if (spinSpeed != 0f)
        {
            transform.Rotate(Vector3.right * (spinSpeed * Time.deltaTime), Space.Self);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleHit(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision.collider);
    }

    private void HandleHit(Collider other)
    {
        if (hasHit || other == null || !other.CompareTag(enemyTag))
        {
            return;
        }

        hasHit = true;

        EnemyBehavior enemy = other.GetComponentInParent<EnemyBehavior>();
        if (enemy != null)
        {
            enemy.OnHitByProjectile();
        }
        else
        {
            Destroy(other.gameObject);
        }

        Destroy(gameObject);
    }
}
