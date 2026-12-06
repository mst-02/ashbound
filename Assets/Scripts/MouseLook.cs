using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public float mouseSensitivity = 100f;
    public Transform playerBody;

    private float xRotation = 0f;

    public float CurrentPitch => xRotation;

    public void SetPitch(float pitch)
    {
        xRotation = Mathf.Clamp(pitch, -90f, 90f);
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }

    void Start()
    {
        AshboundInput.EnsureInitialized();
        mouseSensitivity = AshboundInput.MouseSensitivity;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        if (!NetworkGameBridge.IsLocalOwner(gameObject)) return;

        if (Input.GetMouseButtonDown(0))
        {
            if (UIManager.Instance == null || !UIManager.Instance.IsAnyModalOpen)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        if (Cursor.lockState != CursorLockMode.Locked) return;

        mouseSensitivity = AshboundInput.MouseSensitivity;
        float dt = Time.unscaledDeltaTime > 0.1f ? 0.016f : Time.unscaledDeltaTime;
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * dt;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * dt * (AshboundInput.InvertY ? -1f : 1f);

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        playerBody.Rotate(Vector3.up * mouseX);
    }
}
