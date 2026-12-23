using UnityEngine;

// 2D version of your AddForce: a one-time push when the scene starts.
public class AddForce : MonoBehaviour
{
    public Rigidbody2D rigidbody;
    public float force;
    public Vector2 direction;

    void Start()
    {
        if (rigidbody == null) rigidbody = GetComponent<Rigidbody2D>();

        //add force to the ball
        Debug.Log("Start, adding force");
        rigidbody.AddForce(force * direction, ForceMode2D.Impulse);
    }
}
