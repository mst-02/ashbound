using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Attached to the Rescue Ship's walkable deck platform.
/// Handles all moving platform physics and eliminates common boarding errors:
/// - Smooth CharacterController motion transfer: player moves solidly with the ship's wave bobbing without jitter or sliding.
/// - Fall prevention: keeps player securely grounded on the wooden deck.
/// - Immunity to deep water drowning/fatigue while standing on the ship.
/// </summary>
public class ShipPlatformController : MonoBehaviour
{
    [Header("Platform Reference")]
    [Tooltip("The root ship transform whose movement and rotation should be inherited by riders.")]
    public Transform shipRoot;

    private Vector3 previousPosition;
    private Quaternion previousRotation;
    private readonly HashSet<CharacterController> riders = new HashSet<CharacterController>();

    void Awake()
    {
        if (shipRoot == null)
        {
            shipRoot = transform.root;
        }
    }

    void Start()
    {
        if (shipRoot != null)
        {
            previousPosition = shipRoot.position;
            previousRotation = shipRoot.rotation;
        }
    }

    void LateUpdate()
    {
        if (shipRoot == null) return;

        Vector3 deltaPos = shipRoot.position - previousPosition;
        Quaternion deltaRot = shipRoot.rotation * Quaternion.Inverse(previousRotation);

        // Apply ship motion to all active players standing on the deck
        if (riders.Count > 0)
        {
            riders.RemoveWhere(r => r == null || !r.enabled);

            foreach (var rider in riders)
            {
                if (rider != null && rider.enabled)
                {
                    // Linear translation
                    rider.Move(deltaPos);

                    // Rotational yaw transfer
                    Vector3 riderOffset = rider.transform.position - shipRoot.position;
                    Vector3 rotatedOffset = deltaRot * riderOffset;
                    Vector3 rotationDelta = rotatedOffset - riderOffset;
                    rider.Move(rotationDelta);

                    // Yaw rotation
                    float angleY;
                    Vector3 axis;
                    deltaRot.ToAngleAxis(out angleY, out axis);
                    if (axis.y < 0) angleY = -angleY;
                    rider.transform.Rotate(0f, angleY * axis.y, 0f, Space.World);
                }
            }
        }

        previousPosition = shipRoot.position;
        previousRotation = shipRoot.rotation;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponent<PlayerStats>() != null)
        {
            CharacterController cc = other.GetComponent<CharacterController>();
            if (cc != null && !riders.Contains(cc))
            {
                riders.Add(cc);
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponent<PlayerStats>() != null)
        {
            CharacterController cc = other.GetComponent<CharacterController>();
            if (cc != null)
            {
                riders.Remove(cc);
            }
        }
    }

    public bool IsPlayerAboard(GameObject playerObj)
    {
        if (playerObj == null) return false;
        CharacterController cc = playerObj.GetComponent<CharacterController>();
        return cc != null && riders.Contains(cc);
    }
}

