using UnityEngine;

/// <summary>
/// Safe grounded pickup float & slow rotation animation.
/// Grounds onto terrain at Start, then gently bobs & turns when player is within 24m.
/// </summary>
public class DropBobAnimation : MonoBehaviour
{
    private Vector3 groundedPos;
    private float phaseOffset;
    private bool initialized;

    void Start()
    {
        groundedPos = transform.position;
        if (Physics.Raycast(transform.position + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 25f, ~0, QueryTriggerInteraction.Ignore))
        {
            groundedPos = new Vector3(transform.position.x, hit.point.y + 0.12f, transform.position.z);
            transform.position = groundedPos;
        }
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        initialized = true;
    }

    void Update()
    {
        if (!initialized) return;
        if (PlayerStats.LocalPlayer != null)
        {
            Vector3 d = PlayerStats.LocalPlayer.transform.position - groundedPos;
            if (d.sqrMagnitude > 576f) return; // Cull beyond 24m for crisp FPS
        }
        float bob = Mathf.Sin(Time.time * 2.4f + phaseOffset) * 0.045f;
        transform.position = new Vector3(groundedPos.x, groundedPos.y + bob, groundedPos.z);
        transform.Rotate(0f, 32f * Time.deltaTime, 0f, Space.World);
    }
}
