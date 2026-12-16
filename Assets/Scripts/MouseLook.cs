using UnityEngine;

[DefaultExecutionOrder(-60)]
public class MouseLook : MonoBehaviour
{
    public float mouseSensitivity = 100f;
    public Transform playerBody;

    private float xRotation = 0f;
    private float mountFreeYaw = 0f;

    public float CurrentPitch => xRotation;

    public void SetPitch(float pitch)
    {
        xRotation = Mathf.Clamp(pitch, -90f, 90f);
        float y = PlayerMovement.ActiveMount != null ? mountFreeYaw : 0f;
        transform.localRotation = Quaternion.Euler(xRotation, y, 0f);
    }

    public void ResetMountFreeYaw()
    {
        mountFreeYaw = 0f;
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }

    public void CompensateMountYaw(float deltaYaw)
    {
        if (Mathf.Abs(deltaYaw) < 0.0001f) return;
        mountFreeYaw = Mathf.Repeat(mountFreeYaw - deltaYaw, 360f);
        transform.localRotation = Quaternion.Euler(xRotation, mountFreeYaw, 0f);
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
        float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity * dt;
        float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity * dt * (AshboundInput.InvertY ? -1f : 1f);

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        if (PlayerMovement.ActiveMount != null)
        {
            // While mounted: camera orbits 360° freely to look around, WITHOUT spinning rider body on the horse!
            mountFreeYaw = Mathf.Repeat(mountFreeYaw + mouseX, 360f);
            transform.localRotation = Quaternion.Euler(xRotation, mountFreeYaw, 0f);
        }
        else
        {
            if (Mathf.Abs(mountFreeYaw) > 0.01f) mountFreeYaw = 0f;
            transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            playerBody.Rotate(Vector3.up * mouseX);
        }
    }
}
