using UnityEngine;

/// <summary>
/// Attached to track power-up pickup prefabs (Bottle or Pizza) to identify
/// the weapon type granted to the player on collection.
/// </summary>
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private WeaponType weaponType = WeaponType.Bottle;
    [SerializeField] private float rotateSpeed = 90f;

    public WeaponType WeaponType => weaponType;

    private void Update()
    {
        if (rotateSpeed != 0f)
        {
            transform.Rotate(Vector3.up * (rotateSpeed * Time.deltaTime), Space.World);
        }
    }
}
