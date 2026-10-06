using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GridPathMesh : MonoBehaviour
{
    [Header("Path")]
    [SerializeField] private Transform[] points;
    [SerializeField] private TempPointAuthoring auth;

    [Min(0.01f)]
    [SerializeField] private float width = 2f;

    [Header("Colliders")]
    [Min(0.01f)]
    [SerializeField] private float colliderHeight = 0.2f;

    [SerializeField] private float colliderYOffset = -0.1f;

    [Header("Generation")]
    [SerializeField] private bool generateOnStart = true;

    [SerializeField] private MeshFilter meshFilter;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
    }

    private void Start()
    {
        if (generateOnStart)
            Generate();
    }

    [ContextMenu("Generate Path")]
    public void Generate()
    {
        points = auth.Waypoints;

        if (points == null || points.Length < 2)
        {
            Debug.LogWarning("GridPathMesh needs at least 2 points.");
            return;
        }

        GenerateMesh();
        GenerateColliders();
    }

    // =========================================================
    // MESH
    // =========================================================

    private void GenerateMesh()
    {
        float halfWidth = width * 0.5f;
        int count = points.Length;

        Vector3[] vertices = new Vector3[count * 2];
        Vector2[] uvs = new Vector2[count * 2];
        int[] triangles = new int[(count - 1) * 6];

        float distance = 0f;

        for (int i = 0; i < count; i++)
        {
            Vector3 position = points[i].position;
            Vector3 side;

            // First point
            if (i == 0)
            {
                Vector3 dir =
                    (points[1].position - points[0].position).normalized;

                side = Perpendicular(dir) * halfWidth;
            }

            // Last point
            else if (i == count - 1)
            {
                Vector3 dir =
                    (points[i].position - points[i - 1].position).normalized;

                side = Perpendicular(dir) * halfWidth;
            }

            // Corner / straight section
            else
            {
                Vector3 incoming =
                    (points[i].position - points[i - 1].position).normalized;

                Vector3 outgoing =
                    (points[i + 1].position - points[i].position).normalized;

                Vector3 sideIn = Perpendicular(incoming);
                Vector3 sideOut = Perpendicular(outgoing);

                // For a 90-degree corner this produces the correct
                // miter length to keep the path width constant.
                Vector3 miter = (sideIn + sideOut).normalized;

                float dot = Vector3.Dot(miter, sideIn);

                if (Mathf.Abs(dot) > 0.001f)
                    side = miter * (halfWidth / dot);
                else
                    side = sideIn * halfWidth;
            }

            vertices[i * 2] =
                transform.InverseTransformPoint(position + side);

            vertices[i * 2 + 1] =
                transform.InverseTransformPoint(position - side);

            if (i > 0)
            {
                distance += Vector3.Distance(
                    points[i - 1].position,
                    points[i].position
                );
            }

            uvs[i * 2] = new Vector2(0f, distance);
            uvs[i * 2 + 1] = new Vector2(1f, distance);
        }

        int t = 0;

        for (int i = 0; i < count - 1; i++)
        {
            int a = i * 2;
            int b = i * 2 + 1;
            int c = (i + 1) * 2;
            int d = (i + 1) * 2 + 1;

            triangles[t++] = a;
            triangles[t++] = c;
            triangles[t++] = b;

            triangles[t++] = b;
            triangles[t++] = c;
            triangles[t++] = d;
        }

        Mesh mesh = new Mesh();
        mesh.name = "Grid Path Mesh";

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        meshFilter.sharedMesh = mesh;
    }

    // =========================================================
    // BOX COLLIDERS
    // =========================================================

    private void GenerateColliders()
    {
        BoxCollider[] existingColliders = GetComponents<BoxCollider>();
    
        for (int i = existingColliders.Length - 1; i >= 0; i--)
        {
            if (Application.isPlaying)
                Destroy(existingColliders[i]);
            else
                DestroyImmediate(existingColliders[i]);
        }
    
        float extension = width * 0.5f;
    
        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector3 start =
                transform.InverseTransformPoint(points[i].position);
    
            Vector3 end =
                transform.InverseTransformPoint(points[i + 1].position);
    
            Vector3 difference = end - start;
            difference.y = 0f;
    
            float length = difference.magnitude;
    
            if (length <= 0.001f)
                continue;
    
            Vector3 direction = difference.normalized;
    
            // Extend the collider past both ends.
            Vector3 extendedStart = start - direction * extension;
            Vector3 extendedEnd = end + direction * extension;
    
            Vector3 center = (extendedStart + extendedEnd) * 0.5f;
            center.y += colliderYOffset;
    
            float extendedLength =
                Vector3.Distance(extendedStart, extendedEnd);
    
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.center = center;
    
            if (Mathf.Abs(direction.x) > Mathf.Abs(direction.z))
            {
                box.size = new Vector3(
                    extendedLength,
                    colliderHeight,
                    width
                );
            }
            else
            {
                box.size = new Vector3(
                    width,
                    colliderHeight,
                    extendedLength
                );
            }
        }
    }

    private Vector3 Perpendicular(Vector3 direction)
    {
        direction.y = 0f;
        direction.Normalize();

        return new Vector3(
            -direction.z,
            0f,
            direction.x
        );
    }
}