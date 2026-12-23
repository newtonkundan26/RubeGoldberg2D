using UnityEngine;

// Slides the camera sideways to follow the player ball.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float minX = 2.5f;
    public float maxX = 13.5f;
    public float smooth = 3f;

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 p = transform.position;
        float x = Mathf.Clamp(target.position.x, minX, maxX);
        p.x = Mathf.Lerp(p.x, x, smooth * Time.deltaTime);
        transform.position = p;
    }
}
