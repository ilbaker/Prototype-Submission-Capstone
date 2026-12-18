using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Food : Interactable
{
    public float serveTime = 1.5f;
    public Vector3 lineDirection = Vector3.back;
    public float spacing = 1.2f;
    public float gap = 0.5f;
    public int maxInLine = 10;

    [SerializeField] List<Creature> line = new List<Creature>();

    Collider col;

    public bool HasRoom => line.Count < maxInLine;

    void Awake()
    {
        col = GetComponentInChildren<Collider>();
    }

    void Start()
    {
        ObjectManager.Register(this);
    }

    public bool JoinLine(Creature c)
    {
        if (!HasRoom || line.Contains(c)) return false;
        line.Add(c);
        return true;
    }

    public void LeaveLine(Creature c)
    {
        line.Remove(c);
    }

    public bool IsFront(Creature c) => line.Count > 0 && line[0] == c;

    public Vector3 GetSpot(Creature c)
    {
        int i = line.IndexOf(c);
        return i < 0 ? transform.position : GetSpotPosition(i);
    }

    Vector3 GetSpotPosition(int i)
    {
        Vector3 dir = transform.TransformDirection(lineDirection);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.back;
        dir.Normalize();

        Collider c = col != null ? col : GetComponentInChildren<Collider>();
        Vector3 center = transform.position;
        float edge = 0f;

        if (c != null)
        {
            Bounds b = c.bounds;
            center = b.center;
            edge = Mathf.Abs(dir.x) * b.extents.x + Mathf.Abs(dir.z) * b.extents.z;
        }

        Vector3 pos = center + dir * (edge + gap + i * spacing);
        pos.y = transform.position.y;

        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, spacing, NavMesh.AllAreas))
            return hit.position;
        return pos;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        for (int i = 0; i < maxInLine; i++)
            Gizmos.DrawWireSphere(GetSpotPosition(i), 0.3f);
    }
}