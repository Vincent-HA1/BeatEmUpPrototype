
//using UnityEngine;

//[RequireComponent(typeof(Collider2D))]
//public class WorldObject : MonoBehaviour
//{
//    [Header("Object Attributes")]
//    [SerializeField] float height = 0f;

//    [Header("Platform Attributes")]
//    [SerializeField] bool isPlatform = false;
//    [SerializeField] bool canWalkOff = true;

//    public float Height => height;
//    public bool IsPlatform => isPlatform;
//    public bool CanWalkOff => canWalkOff;

//    private void Start()
//    {
//        transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.y); //z is their depth in field
//    }
//}


using UnityEngine;
using System.Collections.Generic;

public class WorldObject : MonoBehaviour
{
    // Registry of active world objects.
    // Used to find platforms independently of their 2D depth bounds.

    static readonly List<WorldObject> activeObjects =
        new List<WorldObject>();

    public static IReadOnlyList<WorldObject> ActiveObjects =>
        activeObjects;

    [Header("Object Attributes")]
    [SerializeField] float height = 0f;

    [Header("Platform Attributes")]
    [SerializeField] bool isPlatform = false; //Can we land on this 
    [SerializeField] bool canWalkOff = true;

    [Tooltip("Minimum player depth required to be on this platform. Higher Y is further back.")]
    [SerializeField] float minDepth = 0f;
    [Tooltip("Maximum player depth that the player can walk to while on the platform. Higher Y is further back.")]
    [SerializeField] float maxWalkDepth = 10f;

    [Tooltip("Collider used to determine platform width. Only its X bounds are considered.")]
    [SerializeField] Collider2D platformWidthCollider;

    public float Height => height;
    public bool IsPlatform => isPlatform;
    public bool CanWalkOff => canWalkOff;

    public float MinDepth => minDepth;
    public float MaxWalkDepth => maxWalkDepth;

    public Collider2D PlatformWidthCollider =>
        platformWidthCollider;


    void Reset()
    {
        platformWidthCollider = GetComponent<Collider2D>();
    }


    void Awake()
    {
        if (platformWidthCollider == null)
        {
            platformWidthCollider = GetComponent<Collider2D>();
        }

        if (isPlatform && platformWidthCollider == null)
        {
            Debug.LogError(
                "Platform requires a width collider.",
                this
            );
        }
    }


    void OnEnable()
    {
        if (!activeObjects.Contains(this))
        {
            activeObjects.Add(this);
        }
    }


    void OnDisable()
    {
        activeObjects.Remove(this);
    }


    // ========================================
    // DEBUG
    // ========================================

    void OnDrawGizmosSelected()
    {
        if (!isPlatform)
            return;

        Collider2D col = platformWidthCollider;

        if (col == null)
            col = GetComponent<Collider2D>();

        if (col == null)
            return;

        Bounds bounds = col.bounds;

        // Draw the depth threshold across the platform width.

        Gizmos.color = Color.cyan;

        // Minimum depth boundary
        Gizmos.DrawLine(
            new Vector3(bounds.min.x, minDepth, 0),
            new Vector3(bounds.max.x, minDepth, 0)
        );

        // Maximum depth boundary
        Gizmos.color = Color.yellow;

        Gizmos.DrawLine(
            new Vector3(bounds.min.x, MaxWalkDepth, 0),
            new Vector3(bounds.max.x, MaxWalkDepth, 0)
        );

    }
}
