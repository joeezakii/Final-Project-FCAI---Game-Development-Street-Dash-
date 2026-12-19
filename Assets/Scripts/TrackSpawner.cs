using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Randomly spawns and recycles endless track segments ahead of the player
/// using object pooling for smooth WebGL performance.
/// </summary>
public class TrackSpawner : MonoBehaviour
{
    private struct ActiveSegment
    {
        public GameObject Instance;
        public int PrefabIndex;
        public float EndZ;
    }

    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private GameObject[] trackSegmentPrefabs;
    [SerializeField] private GameObject startingSegmentPrefab;

    [Header("Spawner Settings")]
    [SerializeField] private float segmentLength = 30f;
    [SerializeField] private int segmentsAhead = 5;
    [SerializeField] private float recycleBehindDistance = 20f;
    [SerializeField] private int initialPoolPerPrefab = 2;

    private readonly Dictionary<int, Queue<GameObject>> segmentPool = new Dictionary<int, Queue<GameObject>>();
    private readonly Queue<ActiveSegment> activeSegments = new Queue<ActiveSegment>();

    private float nextSpawnZ;
    private int lastPrefabIndex = -1;
    private bool isInitialized;

    private void Start()
    {
        if (!ValidateSetup())
        {
            return;
        }

        WarmPool();
        SpawnInitialTrack();
        isInitialized = true;
    }

    private void Update()
    {
        if (!isInitialized || playerTransform == null)
        {
            return;
        }

        while (activeSegments.Count > 0)
        {
            ActiveSegment oldest = activeSegments.Peek();
            if (playerTransform.position.z - oldest.EndZ < recycleBehindDistance)
            {
                break;
            }

            RecycleOldestSegment();
            SpawnNextRandomSegment();
        }
    }

    private bool ValidateSetup()
    {
        if (playerTransform == null)
        {
            Debug.LogWarning("[TrackSpawner] Player Transform is not assigned.", this);
            return false;
        }

        if (trackSegmentPrefabs == null || trackSegmentPrefabs.Length == 0)
        {
            Debug.LogWarning("[TrackSpawner] Track Segment Prefabs array is empty.", this);
            return false;
        }

        for (int i = 0; i < trackSegmentPrefabs.Length; i++)
        {
            if (trackSegmentPrefabs[i] == null)
            {
                Debug.LogWarning($"[TrackSpawner] Track Segment Prefab at index {i} is null.", this);
                return false;
            }
        }

        return true;
    }

    private void WarmPool()
    {
        segmentPool.Clear();

        for (int i = 0; i < trackSegmentPrefabs.Length; i++)
        {
            Queue<GameObject> queue = new Queue<GameObject>();
            for (int count = 0; count < initialPoolPerPrefab; count++)
            {
                GameObject instance = Instantiate(trackSegmentPrefabs[i], transform);
                instance.SetActive(false);
                queue.Enqueue(instance);
            }

            segmentPool[i] = queue;
        }
    }

    private void SpawnInitialTrack()
    {
        nextSpawnZ = 0f;

        if (startingSegmentPrefab != null)
        {
            GameObject startInstance = Instantiate(
                startingSegmentPrefab,
                new Vector3(0f, 0f, nextSpawnZ),
                Quaternion.identity,
                transform
            );

            nextSpawnZ += segmentLength;
            activeSegments.Enqueue(new ActiveSegment
            {
                Instance = startInstance,
                PrefabIndex = -1,
                EndZ = nextSpawnZ
            });
        }

        while (activeSegments.Count < segmentsAhead)
        {
            SpawnNextRandomSegment();
        }
    }

    private void SpawnNextRandomSegment()
    {
        int prefabIndex = ChooseNextPrefabIndex();
        GameObject segment = GetFromPool(prefabIndex);

        segment.transform.SetPositionAndRotation(new Vector3(0f, 0f, nextSpawnZ), Quaternion.identity);
        segment.SetActive(true);

        nextSpawnZ += segmentLength;
        activeSegments.Enqueue(new ActiveSegment
        {
            Instance = segment,
            PrefabIndex = prefabIndex,
            EndZ = nextSpawnZ
        });

        lastPrefabIndex = prefabIndex;
    }

    private int ChooseNextPrefabIndex()
    {
        if (trackSegmentPrefabs.Length == 1)
        {
            return 0;
        }

        int index = Random.Range(0, trackSegmentPrefabs.Length);
        if (index == lastPrefabIndex)
        {
            index = (index + 1) % trackSegmentPrefabs.Length;
        }

        return index;
    }

    private GameObject GetFromPool(int prefabIndex)
    {
        if (segmentPool.TryGetValue(prefabIndex, out Queue<GameObject> queue) && queue.Count > 0)
        {
            return queue.Dequeue();
        }

        return Instantiate(trackSegmentPrefabs[prefabIndex], transform);
    }

    private void RecycleOldestSegment()
    {
        ActiveSegment oldest = activeSegments.Dequeue();
        if (oldest.Instance == null)
        {
            return;
        }

        oldest.Instance.SetActive(false);

        if (oldest.PrefabIndex >= 0 && segmentPool.TryGetValue(oldest.PrefabIndex, out Queue<GameObject> queue))
        {
            queue.Enqueue(oldest.Instance);
        }
    }
}
