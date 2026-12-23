using UnityEngine;
using UnityEngine.InputSystem;

// 2D version of your PlayerMove: same idea, but for Rigidbody2D.
public class PlayerMove : MonoBehaviour
{
    //References
    private InputAction moveAction;
    private InputAction jumpAction;
    public Rigidbody2D rb; //set this in the inspector

    //Tuneable variables
    public float moveForce = 5f;
    public float jumpForce = 5f;
    public float maxSpeed = 5f;

    void Start()
    {
        //get the references to the player actions from the InputSystem
        if (InputSystem.actions != null)
        {
            moveAction = InputSystem.actions.FindAction("Move");
            jumpAction = InputSystem.actions.FindAction("Jump");
        }

        //if the project has no project-wide "Move" / "Jump" actions, make our own
        //(WASD / arrow keys / gamepad stick to move, Space / gamepad A to jump)
        if (moveAction == null) moveAction = CreateMoveAction();
        if (jumpAction == null) jumpAction = CreateJumpAction();

        //if the rigidbody is not set,
        //set it to the rigidbody component on the same gameobject that this script is attached to
        if (rb == null) rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        //read the player input
        Vector2 moveInput = moveAction.ReadValue<Vector2>();

        //move the object by adding force to the ball to its rigidbody
        rb.AddForce(moveInput * moveForce);

        //make sure the ball doesn't move faster than maxSpeed
        rb.linearVelocity = Vector2.ClampMagnitude(rb.linearVelocity, maxSpeed);

        //jump, if the player presses the jump button
        if (jumpAction.WasPressedThisFrame())
        {
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
        }
    }

    static InputAction CreateMoveAction()
    {
        var a = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
        a.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        a.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        a.AddBinding("<Gamepad>/leftStick");
        a.Enable();
        return a;
    }

    static InputAction CreateJumpAction()
    {
        var a = new InputAction("Jump", InputActionType.Button);
        a.AddBinding("<Keyboard>/space");
        a.AddBinding("<Gamepad>/buttonSouth");
        a.Enable();
        return a;
    }
}
