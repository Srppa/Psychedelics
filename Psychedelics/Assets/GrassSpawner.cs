using UnityEngine;

public class GrassSpawner : MonoBehaviour
{
    [Header("Grass Settings")]
    public GameObject[] grassPrefabs;      // Drag your grass prefabs here
    public int grassCount = 500;
    public float spawnRadius = 50f;

    [Header("Terrain Bounds")]
    public LayerMask terrainLayer;         // Set to your terrain/ground layer

    [Header("Randomization")]
    public float minScale = 0.8f;
    public float maxScale = 1.3f;
    public bool randomRotation = true;
    public bool alignToNormal = false;     // Tilt grass to match slope

    void Start()
    {
        SpawnGrass();
    }

    void SpawnGrass()
    {
        int spawned = 0;
        int attempts = 0;
        int maxAttempts = grassCount * 10;

        while (spawned < grassCount && attempts < maxAttempts)
        {
            attempts++;

            // Pick a random XZ position within radius
            Vector2 randomXZ = Random.insideUnitCircle * spawnRadius;
            Vector3 rayOrigin = new Vector3(
                transform.position.x + randomXZ.x,
                transform.position.y + 100f,   // Start ray high above
                transform.position.z + randomXZ.y
            );

            // Cast ray downward to find ground
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 500f, terrainLayer))
            {

                // Choose random prefab
                GameObject prefab = grassPrefabs[Random.Range(0, grassPrefabs.Length)];

                // Spawn at hit point
                Quaternion rotation;
                if (alignToNormal)
                    rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
                else
                    rotation = Quaternion.identity;

                if (randomRotation)
                    rotation *= Quaternion.Euler(0, Random.Range(0f, 360f), 0);

                GameObject grass = Instantiate(prefab, hit.point, rotation);

                // Random scale
                float scale = Random.Range(minScale, maxScale);
                grass.transform.localScale = Vector3.one * scale;

                // Optional: parent to keep hierarchy clean
                grass.transform.parent = transform;

                spawned++;
            }
        }

    }
}