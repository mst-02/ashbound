using UnityEngine;

/// <summary>
/// Dropped wooden sign / waterproof sailor note placed beside broken island bridge abutments.
/// Guides players on how to chop trees, split Logs into Half-Logs with an Axe, craft Rope,
/// and progressively construct the bridge span.
/// </summary>
public class BridgeRepairNote : MonoBehaviour, IInteractable
{
    [Header("Bridge Info")]
    public string destinationName = "Desert Island";
    [TextArea(3, 6)]
    public string customNote;

    private Transform focusPlaque;

    private void Awake()
    {
        Transform oldGroundBoard = transform.Find("StoryBoard_WorldModel");
        if (oldGroundBoard != null)
        {
            if (Application.isPlaying) Destroy(oldGroundBoard.gameObject);
            else DestroyImmediate(oldGroundBoard.gameObject);
        }
        EnsureStandingDestinationSign();
    }

    private void Start()
    {
        EnsureStandingDestinationSign();
    }

    private void EnsureStandingDestinationSign()
    {
        Transform existingPlaque = transform.Find("SignPost_Plaque");
        if (existingPlaque != null)
        {
            focusPlaque = existingPlaque;
            return;
        }

        // Visible standing wooden post & crisp world-readable 3D sign showing WHICH ISLAND this bridge leads to!
        Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material woodMat = new Material(urp) { color = new Color(0.36f, 0.23f, 0.13f) };
        woodMat.SetFloat("_Smoothness", 0.08f);
        Material boardMat = new Material(urp) { color = new Color(0.86f, 0.79f, 0.62f) };
        boardMat.SetFloat("_Smoothness", 0.03f);

        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "SignPost_Wood";
        post.transform.SetParent(transform, false);
        post.transform.localPosition = new Vector3(0f, 0.68f, -0.25f);
        post.transform.localScale = new Vector3(0.11f, 0.68f, 0.11f);
        DestroySafe(post.GetComponent<Collider>());
        post.GetComponent<Renderer>().sharedMaterial = woodMat;

        GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frame.name = "SignPost_Frame";
        frame.transform.SetParent(transform, false);
        frame.transform.localPosition = new Vector3(0f, 1.32f, -0.32f);
        frame.transform.localRotation = Quaternion.Euler(-6f, 0f, 0f);
        frame.transform.localScale = new Vector3(1.48f, 0.64f, 0.06f);
        DestroySafe(frame.GetComponent<Collider>());
        frame.GetComponent<Renderer>().sharedMaterial = woodMat;

        GameObject plaque = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plaque.name = "SignPost_Plaque";
        plaque.transform.SetParent(transform, false);
        plaque.transform.localPosition = new Vector3(0f, 1.32f, -0.36f);
        plaque.transform.localRotation = Quaternion.Euler(-6f, 0f, 0f);
        plaque.transform.localScale = new Vector3(1.36f, 0.54f, 0.05f);
        DestroySafe(plaque.GetComponent<Collider>());
        plaque.GetComponent<Renderer>().sharedMaterial = boardMat;
        focusPlaque = plaque.transform;

        string dirLabel = string.IsNullOrEmpty(destinationName)
            ? "ROAD TO NEXT ISLAND\n(NEEDS REPAIR)"
            : $"ROAD TO {destinationName.ToUpperInvariant()}\n(NEEDS REPAIR)";

        // Crisp dark ink front-facing TextMesh
        GameObject txtGo = new GameObject("BridgeSign_3DText");
        txtGo.transform.SetParent(plaque.transform, false);
        txtGo.transform.localPosition = new Vector3(0f, 0f, -0.62f);
        txtGo.transform.localRotation = Quaternion.identity;
        txtGo.transform.localScale = new Vector3(0.085f / 1.36f, 0.085f / 0.54f, 1f);
        TextMesh tm = txtGo.AddComponent<TextMesh>();
        tm.text = dirLabel;
        tm.fontSize = 38;
        tm.characterSize = 0.25f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = new Color(0.09f, 0.05f, 0.02f);
    }

    private static void DestroySafe(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }

    public string GetInteractionPrompt()
    {
        return $"[E] Read {destinationName} Signpost";
    }

    public void OnInteract(GameObject interactor)
    {
        string msg = string.IsNullOrEmpty(customNote)
            ? $"The storm tore away the middle spans across to {destinationName}!\n\nChop trees, split Logs with an Axe for Half-Logs, and craft Rope. Walk to the broken edge and press [E] to rebuild each span."
            : customNote;

        DiegeticStoryBoardReader.OpenInWorldZoom(
            focusPlaque != null ? focusPlaque : transform,
            $"{destinationName} Bridge Sign",
            msg,
            zoomDist: 1.08f,
            localLookDir: new Vector3(0f, 0.04f, -1f).normalized);

        if (UIManager.Instance != null && AshboundGameModeManager.AreHintsEnabled)
        {
            UIManager.Instance.SetQuest($"Rebuild the {destinationName} Bridge", "Gather Half-Logs (split Logs with Axe) & Rope, then press [E] at the broken bridge edge.");
        }
    }
}
