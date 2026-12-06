using UnityEngine;

/// <summary>
/// Starting-beach Dead Sailor corpse prop (non-interactive atmosphere beside the wrecked ship).
/// Retains lighterClaimed save state synced seamlessly with WreckChestInteractable.
/// </summary>
public class SailorIntroNote : MonoBehaviour
{
    [Header("Intro Story State")]
    public bool lighterClaimed = false;
    [TextArea(3, 6)]
    public string noteMessage = "Sailor's Log: 'Our ship broke apart across the 3 islands. Take this Lighter, chop 2 logs, and build a Campfire—when night falls, every beast turns cursed. Find iron deep in the caves, repair the bridges, and rebuild the Escape Ship on the Arctic cove!'";

    private void Awake()
    {
        BoxCollider existingCol = GetComponent<BoxCollider>();
        if (existingCol != null)
        {
            existingCol.isTrigger = false;
            existingCol.center = new Vector3(0f, 0.22f, 0.30f);
            existingCol.size = new Vector3(0.75f, 0.36f, 1.65f);
        }

        if (transform.Find("DeadSailor_Visual") != null) return;

        MeshRenderer rootMr = GetComponent<MeshRenderer>();
        if (rootMr != null) rootMr.enabled = false;
        for (int i = 0; i < transform.childCount; i++)
        {
            transform.GetChild(i).gameObject.SetActive(false);
        }

        // Build Fallen Survivor using our EXACT Hero Body Parts (same character style as the player!)
        BuildFallenHeroBody();
    }

    private void BuildFallenHeroBody()
    {
        GameObject root = new GameObject("DeadSailor_Visual");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, 0.17f, 0.35f);
        root.transform.localRotation = Quaternion.Euler(88f, 18f, 0f); // Lying flat on beach sand

        Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material skinMat = new Material(urp) { color = new Color(0.84f, 0.67f, 0.56f) };
        skinMat.SetFloat("_Smoothness", 0.18f);
        Material jacketMat = new Material(urp) { color = new Color(0.22f, 0.34f, 0.46f) };
        jacketMat.SetFloat("_Smoothness", 0.22f);
        Material pantsMat = new Material(urp) { color = new Color(0.24f, 0.20f, 0.17f) };
        pantsMat.SetFloat("_Smoothness", 0.15f);
        Material bootMat = new Material(urp) { color = new Color(0.16f, 0.12f, 0.10f) };
        Material hairMat = new Material(urp) { color = new Color(0.24f, 0.16f, 0.10f) };

        Transform pelvis = CreateJoint(root.transform, "PelvisPivot", Vector3.zero);
        AttachHeroMesh(pelvis, "Hero_Pelvis_3D", "Pelvis", Vector3.zero, Quaternion.identity, new Vector3(0.32f, 0.22f, 0.24f), pantsMat);

        Transform torso = CreateJoint(pelvis, "TorsoPivot", new Vector3(0f, 0.11f, 0f), Quaternion.Euler(0f, 0f, 3f));
        AttachHeroMesh(torso, "Hero_Torso_3D", "Torso", Vector3.zero, Quaternion.identity, new Vector3(0.38f, 0.50f, 0.24f), jacketMat);

        Transform head = CreateJoint(torso, "HeadPivot", new Vector3(0f, 0.50f, 0f), Quaternion.Euler(5f, -22f, 8f));
        AttachHeroMesh(head, "Hero_Head_3D", "Head", Vector3.zero, Quaternion.identity, new Vector3(0.24f, 0.26f, 0.24f), skinMat);

        GameObject hair = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hair.name = "Hair";
        hair.transform.SetParent(head, false);
        hair.transform.localPosition = new Vector3(0f, 0.20f, -0.02f);
        hair.transform.localScale = new Vector3(0.26f, 0.20f, 0.25f);
        DestroySafe(hair.GetComponent<Collider>());
        hair.GetComponent<Renderer>().sharedMaterial = hairMat;

        // Sprawled Arms + ForearmHands
        Transform armL = CreateJoint(torso, "ArmLPivot", new Vector3(-0.205f, 0.42f, 0f), Quaternion.Euler(14f, 0f, 32f));
        AttachHeroMesh(armL, "Hero_UpperArm_3D", "ArmL", Vector3.zero, Quaternion.identity, new Vector3(0.11f, 0.28f, 0.11f), jacketMat);
        Transform forearmL = CreateJoint(armL, "ForearmLPivot", new Vector3(0f, -0.27f, 0f), Quaternion.Euler(-16f, 0f, 16f));
        AttachHeroMesh(forearmL, "Hero_ForearmHand_3D", "ForearmL", Vector3.zero, Quaternion.identity, new Vector3(0.09f, 0.28f, 0.09f), skinMat);

        Transform armR = CreateJoint(torso, "ArmRPivot", new Vector3(0.205f, 0.42f, 0f), Quaternion.Euler(-18f, 0f, -42f));
        AttachHeroMesh(armR, "Hero_UpperArm_3D", "ArmR", Vector3.zero, Quaternion.identity, new Vector3(0.11f, 0.28f, 0.11f), jacketMat);
        Transform forearmR = CreateJoint(armR, "ForearmRPivot", new Vector3(0f, -0.27f, 0f), Quaternion.Euler(-20f, 0f, -22f));
        AttachHeroMesh(forearmR, "Hero_ForearmHand_3D", "ForearmR", Vector3.zero, Quaternion.identity, new Vector3(0.09f, 0.28f, 0.09f), skinMat);

        // Sprawled Thighs + Hero_ShinBoot_3D legs
        Transform thighL = CreateJoint(pelvis, "ThighLPivot", new Vector3(-0.105f, -0.04f, 0f), Quaternion.Euler(-6f, 0f, 9f));
        AttachHeroMesh(thighL, "Hero_Thigh_3D", "ThighL", Vector3.zero, Quaternion.identity, new Vector3(0.15f, 0.40f, 0.15f), pantsMat);
        Transform shinL = CreateJoint(thighL, "CalfLPivot", new Vector3(0f, -0.40f, 0f), Quaternion.Euler(8f, 0f, 6f));
        AttachHeroMesh(shinL, "Hero_ShinBoot_3D", "BootL", Vector3.zero, Quaternion.identity, new Vector3(0.13f, 0.42f, 0.14f), bootMat);

        Transform thighR = CreateJoint(pelvis, "ThighRPivot", new Vector3(0.105f, -0.04f, 0f), Quaternion.Euler(5f, 0f, -11f));
        AttachHeroMesh(thighR, "Hero_Thigh_3D", "ThighR", Vector3.zero, Quaternion.identity, new Vector3(0.15f, 0.40f, 0.15f), pantsMat);
        Transform shinR = CreateJoint(thighR, "CalfRPivot", new Vector3(0f, -0.40f, 0f), Quaternion.Euler(6f, 0f, -9f));
        AttachHeroMesh(shinR, "Hero_ShinBoot_3D", "BootR", Vector3.zero, Quaternion.identity, new Vector3(0.13f, 0.42f, 0.14f), bootMat);

        // Parchment & chest are now handled cleanly by WreckChestInteractable beside the wreck
    }

    private static Transform CreateJoint(Transform parent, string name, Vector3 localPos, Quaternion localRot = default)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot == default ? Quaternion.identity : localRot;
        return go.transform;
    }

    private void AttachHeroMesh(Transform parent, string prefKey, string childName, Vector3 localPos, Quaternion localRot, Vector3 fallbackScale, Material mat)
    {
        GameObject p = AshboundAssetRegistry.GetPrefab(prefKey);
        GameObject go;
        if (p != null)
        {
            go = Instantiate(p, parent);
            go.name = childName;
            go.transform.localScale = Vector3.one;
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = childName;
            go.transform.SetParent(parent, false);
            go.transform.localScale = fallbackScale;
        }
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) DestroySafe(c);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r != null && mat != null && p == null) r.sharedMaterial = mat;
        }
    }

    private static void DestroySafe(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}
