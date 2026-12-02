using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour {
    public float movementSpeed = 10f;
    public float lookSpeed = 1f;
    public float jumpForce = 50f;

    public GameObject spawnObject;

    Vector2 movement;
    Vector2 mouse;

    Rigidbody rb;
    Camera cam;

    void Start() {
        rb = GetComponent<Rigidbody>();
        cam = Camera.main;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void OnMove(InputValue value) {
        movement = value.Get<Vector2>();
    }

    void OnLook(InputValue value) {
        mouse = value.Get<Vector2>();
    }

    void OnJump(InputValue value) {
        if (Mathf.Abs(rb.linearVelocity.y) > 0.01) return; // Prevent double jump

        if (value.isPressed) {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    void OnAttack(InputValue value) {
        if (value.isPressed) {
            if (!spawnObject) return;
            GameObject cube = Instantiate(spawnObject);
            cube.transform.position = cam.transform.position + cam.transform.forward * 1f;
            cube.GetComponent<Rigidbody>().linearVelocity = rb.linearVelocity + cam.transform.forward * 5f;
        }
    }

    void OnCaptureMouse(InputValue value) {
        if (value.isPressed) {
            Cursor.lockState = Cursor.lockState == CursorLockMode.None ? CursorLockMode.Locked : CursorLockMode.None;
        }
    }

    void Move() {
        // Forward movement direction
        Vector3 forward = cam.transform.forward;

        // Move even if the camera is looking straight up or down
        if (Vector3.Dot(forward, Vector3.up) > 0.9f) {
            forward = -cam.transform.up;
        } else if (Vector3.Dot(forward, Vector3.down) > 0.9f) {
            forward = cam.transform.up;
        }

        forward.y = 0;
        forward.Normalize();


        // Right movement direction
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        right.Normalize();

        Vector3 velocity = forward * movement.y + right * movement.x;
        velocity *= movementSpeed;
        rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);
    }

    void Look() {
        mouse *= lookSpeed * Time.deltaTime;
        Quaternion pitchRotation = Quaternion.AngleAxis(-mouse.y, Vector3.right);
        Quaternion yawRotation = Quaternion.AngleAxis(mouse.x, Vector3.up);

        transform.rotation *= yawRotation;
        cam.transform.rotation *= pitchRotation;

        // Prevent camera from flipping upside down
        if (Vector3.Dot(cam.transform.up, Vector3.up) <= 0) {
            Vector3 newForward = Vector3.up;
            if (Vector3.Dot(cam.transform.forward, Vector3.down) > 0) {
                newForward = Vector3.down;
            }

            cam.transform.rotation = Quaternion.LookRotation(newForward, cam.transform.up).normalized;
        }
    }

    void Update() {
        Move();
        Look();
    }
}
