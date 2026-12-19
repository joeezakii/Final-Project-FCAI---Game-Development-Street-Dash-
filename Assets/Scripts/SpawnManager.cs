using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns Cow/Chicken enemies, jumpable obstacles, and Bottle/Pizza power-ups
/// ahead of the player across 3 lanes, scaling intensity by difficulty and time
/// while guaranteeing at least one open lane per wave.
/// </summary>
public class SpawnManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController playerController;

    [Header("Enemy Prefabs")]
    [SerializeField] private GameObject[] cowPrefabs;
    [SerializeField] private GameObject[] chickenPrefabs;

    [Header("Obstacle & Power-Up Prefabs")]
    [SerializeField] private GameObject[] obstaclePrefabs;
    [SerializeField] private GameObject[] powerUpPrefabs;

    [Header("Spawn Placement")]
    [SerializeField] private float spawnDistanceAhead = 60f;
    [SerializeField] private float spawnY = 0f;
    [SerializeField] private float powerUpYOffset = 0.75f;
    [SerializeField] private float fallbackLaneDistance = 3f;
    [SerializeField] private float destroyBehindDistance = 20f;

    [Header("Timing & Intensity")]
    [SerializeField] private float baseSpawnInterval = 1.6f;
    [SerializeField] private float minSpawnInterval = 0.45f;
    [SerializeField] private float intensityRampPerSecond = 0.015f;
    [SerializeField] private float fullIntensityTime = 75f;
    [SerializeField] [Range(0f, 1f)] private float powerUpSpawnChance = 0.12f;
    [SerializeField] private float minSafeLaneCarryoverGapZ = 10f;

    private readonly List<GameObject> trackedSpawns = new List<GameObject>();

    private bool isSpawning;
    private float spawnTimer;
    private float elapsedSpawningTime;
    private float intervalMultiplier = 1f;
    private float baseEnemyChance = 0.45f;
    private int lastSafeLane = 0;
    private float lastWaveZ = float.NegativeInfinity;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }
    }

    public void BeginSpawning(float difficultyIntervalMultiplier, float difficultyEnemyChance)
    {
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }

        intervalMultiplier = Mathf.Max(0.25f, difficultyIntervalMultiplier);
        baseEnemyChance = Mathf.Clamp01(difficultyEnemyChance);
        elapsedSpawningTime = 0f;
        spawnTimer = 0.5f;
        lastWaveZ = float.NegativeInfinity;
        isSpawning = true;
        enabled = true;
    }

    public void StopSpawning()
    {
        isSpawning = false;
        enabled = false;
    }

    private void Update()
    {
        CleanupBehindPlayer();

        if (!isSpawning || playerController == null || playerController.IsGameOver)
        {
            return;
        }

        elapsedSpawningTime += Time.deltaTime;
        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            SpawnWave();
            spawnTimer = GetCurrentSpawnInterval();
        }
    }

    private float GetCurrentSpawnInterval()
    {
        float scaledBase = baseSpawnInterval * intervalMultiplier;
        float reduced = scaledBase - (elapsedSpawningTime * intensityRampPerSecond);
        return Mathf.Max(minSpawnInterval, reduced);
    }

    private void SpawnWave()
    {
        float spawnZ = playerController.transform.position.z + spawnDistanceAhead;
        float laneDistance = playerController != null ? playerController.LaneDistance : fallbackLaneDistance;
        float intensity01 = fullIntensityTime > 0f ? Mathf.Clamp01(elapsedSpawningTime / fullIntensityTime) : 1f;

        // Guarantee at least one open lane; carry over the previous safe lane if waves are close in Z.
        int safeLane = (spawnZ - lastWaveZ < minSafeLaneCarryoverGapZ)
            ? lastSafeLane
            : Random.Range(-1, 2);

        List<int> candidateLanes = new List<int>(2);
        for (int lane = -1; lane <= 1; lane++)
        {
            if (lane != safeLane)
            {
                candidateLanes.Add(lane);
            }
        }

        float twoLaneChance = Mathf.Lerp(0.25f, 0.65f, intensity01);
        int lanesToBlock = Random.value < twoLaneChance ? 2 : 1;

        if (lanesToBlock == 1)
        {
            int chosenIndex = Random.Range(0, candidateLanes.Count);
            SpawnHazardInLane(candidateLanes[chosenIndex], laneDistance, spawnZ, intensity01);
        }
        else
        {
            for (int i = 0; i < candidateLanes.Count; i++)
            {
                SpawnHazardInLane(candidateLanes[i], laneDistance, spawnZ, intensity01);
            }
        }

        if (powerUpPrefabs != null && powerUpPrefabs.Length > 0 && Random.value < powerUpSpawnChance)
        {
            SpawnPowerUpInLane(safeLane, laneDistance, spawnZ);
        }

        lastSafeLane = safeLane;
        lastWaveZ = spawnZ;
    }

    private void SpawnHazardInLane(int lane, float laneDistance, float spawnZ, float intensity01)
    {
        float currentEnemyChance = Mathf.Clamp01(baseEnemyChance + intensity01 * 0.15f);
        bool hasEnemies = HasAnyPrefab(cowPrefabs) || HasAnyPrefab(chickenPrefabs);
        bool hasObstacles = HasAnyPrefab(obstaclePrefabs);

        if (!hasEnemies && !hasObstacles)
        {
            return;
        }

        bool spawnEnemy = hasEnemies && (!hasObstacles || Random.value < currentEnemyChance);
        GameObject prefab = spawnEnemy ? PickRandomEnemyPrefab() : PickRandomPrefab(obstaclePrefabs);

        if (prefab == null)
        {
            return;
        }

        Vector3 position = new Vector3(lane * laneDistance, spawnY, spawnZ);
        GameObject spawned = Instantiate(prefab, position, prefab.transform.rotation);
        trackedSpawns.Add(spawned);
    }

    private void SpawnPowerUpInLane(int lane, float laneDistance, float spawnZ)
    {
        GameObject prefab = PickRandomPrefab(powerUpPrefabs);
        if (prefab == null)
        {
            return;
        }

        Vector3 position = new Vector3(lane * laneDistance, spawnY + powerUpYOffset, spawnZ);
        GameObject spawned = Instantiate(prefab, position, prefab.transform.rotation);
        trackedSpawns.Add(spawned);
    }

    private GameObject PickRandomEnemyPrefab()
    {
        bool hasCows = HasAnyPrefab(cowPrefabs);
        bool hasChickens = HasAnyPrefab(chickenPrefabs);

        if (hasCows && hasChickens)
        {
            return Random.value < 0.5f ? PickRandomPrefab(cowPrefabs) : PickRandomPrefab(chickenPrefabs);
        }

        return hasCows ? PickRandomPrefab(cowPrefabs) : PickRandomPrefab(chickenPrefabs);
    }

    private static bool HasAnyPrefab(GameObject[] prefabs)
    {
        if (prefabs == null || prefabs.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < prefabs.Length; i++)
        {
            if (prefabs[i] != null)
            {
                return true;
            }
        }

        return false;
    }

    private static GameObject PickRandomPrefab(GameObject[] prefabs)
    {
        if (prefabs == null || prefabs.Length == 0)
        {
            return null;
        }

        int start = Random.Range(0, prefabs.Length);
        for (int offset = 0; offset < prefabs.Length; offset++)
        {
            GameObject candidate = prefabs[(start + offset) % prefabs.Length];
            if (candidate != null)
            {
                return candidate;
            }
        }

        return null;
    }

    private void CleanupBehindPlayer()
    {
        if (playerController == null)
        {
            return;
        }

        float cutoffZ = playerController.transform.position.z - destroyBehindDistance;

        for (int i = trackedSpawns.Count - 1; i >= 0; i--)
        {
            GameObject obj = trackedSpawns[i];
            if (obj == null)
            {
                trackedSpawns.RemoveAt(i);
                continue;
            }

            if (obj.transform.position.z < cutoffZ)
            {
                Destroy(obj);
                trackedSpawns.RemoveAt(i);
            }
        }
    }
}
