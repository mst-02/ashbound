using UnityEngine;

/// <summary>
/// Animates the sails (FLG 1 and FLG 2) of the Rescue Ship with realistic wind billowing:
/// - Smooth multi-frequency rotational sway simulating sea breeze gusts.
/// - Dynamic canvas swelling / breathing along the billow axis.
/// - Phase offset between FLG 1 and FLG 2 so both sails react organically to the wind.
/// </summary>
public class ShipSailAnimation : MonoBehaviour
{
    [Header("Sail References")]
    [Tooltip("Main sail transform (FLG 1)")]
    public Transform sail1;
    [Tooltip("Secondary sail transform (FLG 2)")]
    public Transform sail2;

    [Header("Wind Sway Tuning")]
    public float windSpeed = 1.4f;
    public float flutterAngle = 4.5f;
    public float billowAmount = 0.045f;
    public float gustFrequency = 0.35f;

    private Quaternion sail1InitialRot = Quaternion.identity;
    private Quaternion sail2InitialRot = Quaternion.identity;
    private Vector3 sail1InitialScale = Vector3.one;
    private Vector3 sail2InitialScale = Vector3.one;

    void Awake()
    {
        FindSailsIfNull();
        StoreInitialTransforms();
    }

    public void FindSailsIfNull()
    {
        if (sail1 == null || sail2 == null)
        {
            Transform[] allChildren = GetComponentsInChildren<Transform>(true);
            foreach (var child in allChildren)
            {
                string n = child.name.ToUpper();
                if (sail1 == null && (n.Contains("FLG 1") || n.Contains("FLG1") || n.Contains("SAIL 1") || n.Contains("SAIL1")))
                {
                    sail1 = child;
                }
                else if (sail2 == null && (n.Contains("FLG 2") || n.Contains("FLG2") || n.Contains("SAIL 2") || n.Contains("SAIL2")))
                {
                    sail2 = child;
                }
            }
        }
    }

    private void StoreInitialTransforms()
    {
        if (sail1 != null)
        {
            sail1InitialRot = sail1.localRotation;
            sail1InitialScale = sail1.localScale;
        }
        if (sail2 != null)
        {
            sail2InitialRot = sail2.localRotation;
            sail2InitialScale = sail2.localScale;
        }
    }

    void Update()
    {
        float time = Time.time * windSpeed;

        // Multi-frequency wind gust wave
        float gust = Mathf.Sin(Time.time * gustFrequency) * 0.35f;
        float wave1 = Mathf.Sin(time) * flutterAngle + Mathf.Sin(time * 2.1f) * (flutterAngle * 0.4f) + gust * flutterAngle;
        float wave2 = Mathf.Sin(time + 1.25f) * flutterAngle + Mathf.Sin((time + 1.25f) * 1.8f) * (flutterAngle * 0.35f) + gust * flutterAngle;

        // Billow canvas expansion
        float billow1 = 1f + (Mathf.Sin(time * 0.85f) * 0.5f + 0.5f) * billowAmount;
        float billow2 = 1f + (Mathf.Sin(time * 0.95f + 1.1f) * 0.5f + 0.5f) * billowAmount;

        if (sail1 != null)
        {
            Quaternion swayRot = Quaternion.Euler(wave1 * 0.4f, wave1, wave1 * 0.3f);
            sail1.localRotation = sail1InitialRot * swayRot;
            sail1.localScale = new Vector3(sail1InitialScale.x * billow1, sail1InitialScale.y, sail1InitialScale.z);
        }

        if (sail2 != null)
        {
            Quaternion swayRot = Quaternion.Euler(wave2 * 0.35f, wave2 * 0.9f, -wave2 * 0.25f);
            sail2.localRotation = sail2InitialRot * swayRot;
            sail2.localScale = new Vector3(sail2InitialScale.x * billow2, sail2InitialScale.y, sail2InitialScale.z);
        }
    }
}

