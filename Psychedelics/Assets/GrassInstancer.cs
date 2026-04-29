

using UnityEngine;
using System.Collections.Generic;

public class GrassInstancer : MonoBehaviour
{
    [Header("Grass")]
    public Mesh grassMesh;
    public Material grassMaterial;
    public int grassCount = 2000;

    [Header("Target Mesh")]
    public MeshFilter targetMeshFilter;     // The morphing mesh to stick to

    [Header("Clustering")]
    public int clusterCount = 20;
    public float clusterRadius = 0.5f;      // Now in UV/barycentric space
    [Range(0f, 1f)]
    public float clusterStrength = 0.75f;

    [Header("Randomization")]
    public float minScale = 0.8f;
    public float maxScale = 1.4f;
    public float maxSlopeAngle = 60f;
    public bool alignToNormal = true;       // Tilt with surface — important for morphing!

    private const int BATCH_SIZE = 1023;

    // Per grass blade: which triangle + barycentric coords (baked once)
    private int[] grassTriangleIndex;
    private Vector3[] grassBarycentrics;

    private List<Matrix4x4> matrices = new();
    private List<List<Matrix4x4>> batches = new();
    private MaterialPropertyBlock propertyBlock;

    void Start()
    {
        if (!grassMaterial.enableInstancing)
            grassMaterial.enableInstancing = true;

        BakeGrassOntoMesh();
        propertyBlock = new MaterialPropertyBlock();
    }

    // Called ONCE — stores which triangle each blade lives on
    void BakeGrassOntoMesh()
    {
        Mesh mesh = targetMeshFilter.sharedMesh;
        int[] tris = mesh.triangles;
        int triCount = tris.Length / 3;

        grassTriangleIndex = new int[grassCount];
        grassBarycentrics = new Vector3[grassCount];

        // Build cluster centers as triangle indices
        int[] clusterTris = new int[clusterCount];
        for (int i = 0; i < clusterCount; i++)
            clusterTris[i] = Random.Range(0, triCount);

        for (int i = 0; i < grassCount; i++)
        {
            int targetTri;

            if (Random.value < clusterStrength)
            {
                // Pick a cluster triangle and wander nearby triangles
                int centerTri = clusterTris[Random.Range(0, clusterCount)];
                // Wander up to N triangles away (simulate cluster radius)
                int wander = Mathf.Max(1, Mathf.RoundToInt(clusterRadius * triCount * 0.05f));
                targetTri = Mathf.Clamp(centerTri + Random.Range(-wander, wander), 0, triCount - 1);
            }
            else
            {
                targetTri = Random.Range(0, triCount);
            }

            grassTriangleIndex[i] = targetTri;

            // Random barycentric coords (uniform distribution on triangle)
            float r1 = Mathf.Sqrt(Random.value);
            float r2 = Random.value;
            float u = 1 - r1;
            float v = r1 * (1 - r2);
            float w = r1 * r2;
            grassBarycentrics[i] = new Vector3(u, v, w);
        }

        Debug.Log($"Baked {grassCount} grass blades onto {triCount} triangles.");
    }

    void Update()
    {
        RebuildMatrices();

        foreach (var batch in batches)
            Graphics.DrawMeshInstanced(grassMesh, 0, grassMaterial, batch, propertyBlock);
    }

    void RebuildMatrices()
    {
        Mesh mesh = targetMeshFilter.sharedMesh;

        Vector3[] verts = mesh.vertices;
        Vector3[] normals = mesh.normals;
        int[] tris = mesh.triangles;

        matrices.Clear();

        Transform meshTransform = targetMeshFilter.transform;

        for (int i = 0; i < grassCount; i++)
        {
            int tri = grassTriangleIndex[i];
            int i0 = tris[tri * 3];
            int i1 = tris[tri * 3 + 1];
            int i2 = tris[tri * 3 + 2];

            Vector3 b = grassBarycentrics[i];

            // Interpolate position using barycentric coords
            Vector3 localPos = verts[i0] * b.x + verts[i1] * b.y + verts[i2] * b.z;

            // Interpolate normal too — so grass tilts with the surface
            Vector3 localNormal = (normals[i0] * b.x + normals[i1] * b.y + normals[i2] * b.z).normalized;

            // Convert to world space
            Vector3 worldPos = meshTransform.TransformPoint(localPos);
            Vector3 worldNormal = meshTransform.TransformDirection(localNormal);

            // Slope filter
            if (Vector3.Angle(worldNormal, Vector3.up) > maxSlopeAngle)
                continue;

            // Rotation: align to normal + random Y spin (stored per-blade would be better,
            // but Random.Range is seeded per frame so we use index-based offset)
            float yRot = (i * 137.5f) % 360f;      // golden angle — stable without storing

            Quaternion rot = alignToNormal
                ? Quaternion.FromToRotation(Vector3.up, worldNormal) * Quaternion.Euler(0, yRot, 0)
                : Quaternion.Euler(0, yRot, 0);

            // Stable scale per blade (index-based, no per-frame allocation)
            float t = (i * 0.618033f) % 1f;
            float scale = Mathf.Lerp(minScale, maxScale, t);

            matrices.Add(Matrix4x4.TRS(worldPos, rot, Vector3.one * scale));
        }

        // Rebuild batches
        batches.Clear();
        for (int i = 0; i < matrices.Count; i += BATCH_SIZE)
        {
            int count = Mathf.Min(BATCH_SIZE, matrices.Count - i);
            batches.Add(matrices.GetRange(i, count));
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Rebake Grass")]
    void Rebake()
    {
        BakeGrassOntoMesh();
    }
#endif
}








/*using UnityEngine;
using System.Collections.Generic;

public class GrassInstancer : MonoBehaviour
{
    [Header("Grass Settings")]
    public Mesh grassMesh;                  // Your grass mesh
    public Material grassMaterial;         // Must have GPU Instancing ENABLED
    public int grassCount = 10000;
    public float spawnRadius = 50f;

    [Header("Clustering")]
    public int clusterCount = 30;
    public float clusterRadius = 6f;
    [Range(0f, 1f)]
    public float clusterStrength = 0.8f;

    [Header("Terrain")]
    public LayerMask terrainLayer;
    public float maxSlopeAngle = 30f;

    [Header("Randomization")]
    public float minScale = 0.8f;
    public float maxScale = 1.4f;

    [Header("Wind (shader-side)")]
    public float windSpeed = 1f;
    public float windStrength = 0.3f;

    // GPU Instancing batch size limit is 1023
    private const int BATCH_SIZE = 1023;

    private List<Matrix4x4> matrices = new();
    private List<List<Matrix4x4>> batches = new();
    private MaterialPropertyBlock propertyBlock;

    void Start()
    {
        // Enable instancing check
        if (!grassMaterial.enableInstancing)
        {
            Debug.LogWarning("GrassInstancer: Material does not have GPU Instancing enabled! Enabling now.");
            grassMaterial.enableInstancing = true;
        }

        CollectPositions();
        BuildBatches();
    }

    void CollectPositions()
    {
        matrices.Clear();

        // Generate cluster centers
        Vector3[] clusterCenters = new Vector3[clusterCount];
        for (int i = 0; i < clusterCount; i++)
        {
            Vector2 rnd = Random.insideUnitCircle * spawnRadius;
            clusterCenters[i] = transform.position + new Vector3(rnd.x, 0, rnd.y);
        }

        int attempts = 0;
        int maxAttempts = grassCount * 10;

        while (matrices.Count < grassCount && attempts < maxAttempts)
        {
            attempts++;

            Vector3 candidate;
            bool useCluster = Random.value < clusterStrength;

            if (useCluster)
            {
                int ci = Random.Range(0, clusterCount);
                Vector2 offset = Random.insideUnitCircle * clusterRadius;
                candidate = clusterCenters[ci] + new Vector3(offset.x, 200f, offset.y);
            }
            else
            {
                Vector2 rnd = Random.insideUnitCircle * spawnRadius;
                candidate = transform.position + new Vector3(rnd.x, 200f, rnd.y);
            }

            if (!Physics.Raycast(candidate, Vector3.down, out RaycastHit hit, 500f, terrainLayer))
                continue;

            if (Vector3.Angle(hit.normal, Vector3.up) > maxSlopeAngle)
                continue;

            // Build TRS matrix — this IS the transform, no GameObject needed
            float scale = Random.Range(minScale, maxScale);
            float yRot = Random.Range(0f, 360f);

            Matrix4x4 mat = Matrix4x4.TRS(
                hit.point + hit.normal * 0.02f,
                Quaternion.Euler(0, yRot, 0),
                new Vector3(scale, scale, scale)
            );

            matrices.Add(mat);
        }

        Debug.Log($"GrassInstancer: prepared {matrices.Count} grass instances.");
    }

    void BuildBatches()
    {
        batches.Clear();

        // Split flat list into 1023-sized chunks
        for (int i = 0; i < matrices.Count; i += BATCH_SIZE)
        {
            int count = Mathf.Min(BATCH_SIZE, matrices.Count - i);
            batches.Add(matrices.GetRange(i, count));
        }

        propertyBlock = new MaterialPropertyBlock();
        propertyBlock.SetFloat("_WindSpeed", windSpeed);
        propertyBlock.SetFloat("_WindStrength", windStrength);
    }

    void Update()
    {
        // DrawMeshInstanced every frame — zero GameObject overhead
        foreach (var batch in batches)
            Graphics.DrawMeshInstanced(
                grassMesh,
                0,                      // submesh index
                grassMaterial,
                batch,
                propertyBlock
            );
    }

#if UNITY_EDITOR
    [ContextMenu("Regenerate")]
    void Regenerate()
    {
        CollectPositions();
        BuildBatches();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.15f);
        Gizmos.DrawSphere(transform.position, spawnRadius);
    }
#endif
}*/