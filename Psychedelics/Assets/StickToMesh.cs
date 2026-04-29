using UnityEngine;

public class StickToMesh : MonoBehaviour
{
    [Header("Settings")]
    public LayerMask meshLayer;          // Set to your mesh's layer
    public float raycastDistance = 10f;  // How far to ray cast downward
    public bool alignToNormal = true;    // Rotate object to match surface normal
    public float normalBlend = 10f;      // Smoothness of normal alignment

    public float downFix = -0.2f;

    private float heightOffset;          // Auto-detected offset (object's bottom)

    void Start()
    {
        // Calculate offset so the object sits ON the surface, not inside it
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null)
            heightOffset = transform.position.y - rend.bounds.min.y;
        else
            heightOffset = 0f;
    }

    void LateUpdate()  // LateUpdate so mesh has already morphed this frame
    {
        Ray ray = new Ray(transform.position + Vector3.up * 5f, Vector3.down);

        if (Physics.Raycast(ray, out RaycastHit hit, raycastDistance, meshLayer))
        {
            // Snap position to surface
            Vector3 targetPos = hit.point + Vector3.up * (heightOffset - downFix);
            transform.position = targetPos;

            // Align rotation to mesh normal
            if (alignToNormal)
            {
                Quaternion targetRot = Quaternion.FromToRotation(transform.up, hit.normal)
                                       * transform.rotation;
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRot,
                                                     Time.deltaTime * normalBlend);
            }
        }
    }
}