using UnityEngine;
using System.Collections.Generic;

public class MeshSurfaceSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject[] prefabs;
    public int objectCount = 200;

    [Header("Target Mesh")]
    public MeshFilter targetMeshFilter;

    [Header("Clustering")]
    public int clusterCount = 20;
    public float clusterRadius = 0.5f;
    [Range(0f, 1f)]
    public float clusterStrength = 0.75f;

    [Header("Randomization")]
    public float minScale = 0.8f;
    public float maxScale = 1.4f;
    public float maxSlopeAngle = 60f;
    public bool alignToNormal = true;

    // Per-object surface address
    private int[] objTriangleIndex;
    private Vector3[] objBarycentrics;
    private float[] objYRotations;
    private float[] objScales;
    private int[] objPrefabIndex;

    // Cluster prefab assignment (same type groups together)
    private int[] clusterPrefabIndex;

    private List<GameObject> spawnedObjects = new();

    void Start()
    {
        BakeAndSpawn();
    }

    void BakeAndSpawn()
    {
        // Clear existing
        foreach (var obj in spawnedObjects)
            if (obj) Destroy(obj);
        spawnedObjects.Clear();

        Mesh mesh = targetMeshFilter.sharedMesh;
        int[] tris = mesh.triangles;
        int triCount = tris.Length / 3;

        objTriangleIndex = new int[objectCount];
        objBarycentrics = new Vector3[objectCount];
        objYRotations = new float[objectCount];
        objScales = new float[objectCount];
        objPrefabIndex = new int[objectCount];

        // Build cluster centers — each cluster gets one prefab type
        int[] clusterTris = new int[clusterCount];
        clusterPrefabIndex = new int[clusterCount];
        for (int i = 0; i < clusterCount; i++)
        {
            clusterTris[i] = Random.Range(0, triCount);
            clusterPrefabIndex[i] = Random.Range(0, prefabs.Length);
        }

        for (int i = 0; i < objectCount; i++)
        {
            // Decide triangle
            int targetTri;
            int prefabIdx;

            if (Random.value < clusterStrength)
            {
                int ci = Random.Range(0, clusterCount);
                int wander = Mathf.Max(1, Mathf.RoundToInt(clusterRadius * triCount * 0.05f));
                targetTri = Mathf.Clamp(clusterTris[ci] + Random.Range(-wander, wander), 0, triCount - 1);
                prefabIdx = clusterPrefabIndex[ci];   // same type as cluster
            }
            else
            {
                targetTri = Random.Range(0, triCount);
                prefabIdx = Random.Range(0, prefabs.Length);
            }

            objTriangleIndex[i] = targetTri;
            objPrefabIndex[i] = prefabIdx;

            // Uniform random barycentric coords
            float r1 = Mathf.Sqrt(Random.value);
            float r2 = Random.value;
            objBarycentrics[i] = new Vector3(1 - r1, r1 * (1 - r2), r1 * r2);

            // Stable per-object randoms
            objYRotations[i] = Random.Range(0f, 360f);
            objScales[i] = Random.Range(minScale, maxScale);

            // Spawn the GameObject — position will be set in Update
            GameObject go = Instantiate(prefabs[prefabIdx], Vector3.zero, Quaternion.identity, transform);
            go.name = $"{prefabs[prefabIdx].name}_{i}";
            spawnedObjects.Add(go);
        }

        Debug.Log($"Spawned {spawnedObjects.Count} objects on mesh surface.");
    }

    void Update()
    {
        Mesh mesh = targetMeshFilter.sharedMesh;
        Vector3[] verts = mesh.vertices;
        Vector3[] normals = mesh.normals;
        int[] tris = mesh.triangles;

        Transform meshTransform = targetMeshFilter.transform;

        for (int i = 0; i < spawnedObjects.Count; i++)
        {
            GameObject go = spawnedObjects[i];
            if (!go) continue;

            int tri = objTriangleIndex[i];
            int i0 = tris[tri * 3];
            int i1 = tris[tri * 3 + 1];
            int i2 = tris[tri * 3 + 2];

            Vector3 b = objBarycentrics[i];

            // Interpolate position and normal from mesh
            Vector3 localPos = verts[i0] * b.x + verts[i1] * b.y + verts[i2] * b.z;
            Vector3 localNormal = (normals[i0] * b.x + normals[i1] * b.y + normals[i2] * b.z).normalized;

            Vector3 worldPos = meshTransform.TransformPoint(localPos);
            Vector3 worldNormal = meshTransform.TransformDirection(localNormal);

            // Skip steep slopes
            if (Vector3.Angle(worldNormal, Vector3.up) > maxSlopeAngle)
            {
                go.SetActive(false);
                continue;
            }

            go.SetActive(true);

            // Apply position
            go.transform.position = worldPos;

            // Apply rotation
            Quaternion rot = alignToNormal
                ? Quaternion.FromToRotation(Vector3.up, worldNormal) * Quaternion.Euler(0, objYRotations[i], 0)
                : Quaternion.Euler(0, objYRotations[i], 0);

            go.transform.rotation = rot;
            go.transform.localScale = Vector3.one * objScales[i];
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Rebake and Respawn")]
    void Rebake() => BakeAndSpawn();

    void OnDrawGizmosSelected()
    {
        if (spawnedObjects == null) return;
        Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.2f);
        foreach (var obj in spawnedObjects)
            if (obj) Gizmos.DrawWireSphere(obj.transform.position, 0.1f);
    }
#endif
}