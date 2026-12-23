using UnityEngine;

// Draws a thin line between two transforms (used for the rope and spring visuals).
[RequireComponent(typeof(LineRenderer))]
public class JointLine : MonoBehaviour
{
    public Transform from;
    public Transform to;
    LineRenderer line;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 2;
    }

    void LateUpdate()
    {
        if (from == null || to == null) return;
        line.SetPosition(0, from.position + Vector3.back * 0.5f);
        line.SetPosition(1, to.position + Vector3.back * 0.5f);
    }
}
