using UnityEngine;

public enum CharacterAnimState
{
    Idle,
    Walk,
    Run,
    Attack,
    Chop,
    Eat,
    Carry,
    Dead
}

/// <summary>
/// Standardizes the 'Root -> VisualModel (Rig/Animator)' hierarchy across
/// Player, Farm Livestock, Biome Birds, Predators, Mounts, and Cave/Night Monsters,
/// driving crisp locomotion, quadruped leg articulation, attack lunges, and death collapses.
/// </summary>
public class ProceduralAnimationRig : MonoBehaviour
{
    [Header("Standardized Hierarchy")]
    public Transform visualModel;
    public Animator animator;

    [Header("State (Read Only)")]
    public CharacterAnimState animState = CharacterAnimState.Idle;
    public bool animateTransformBody = false; // True for rigs without external Animator clips whose scripts don't double-bob VisualModel

    private Transform legFL, legFR, legBL, legBR;
    private Transform headTr, wingL, wingR;

    private Vector3 lastWorldPos;
    private float gaitPhase = 0f;
    private float attackAnimTimer = 0f;
    private float hurtAnimTimer = 0f;
    private float deathProgress = 0f;
    private float idlePhaseSeed = 0f;
    private bool isDeadState = false;

    private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
    private static readonly int AnimMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int AnimDeadHash = Animator.StringToHash("IsDead");
    private static readonly int AnimCarryHash = Animator.StringToHash("IsCarrying");
    private static readonly int AnimAttackTrig = Animator.StringToHash("Attack");
    private static readonly int AnimChopTrig = Animator.StringToHash("Chop");
    private static readonly int AnimEatTrig = Animator.StringToHash("Eat");
    private static readonly int AnimDieTrig = Animator.StringToHash("Die");

    private void Awake()
    {
        lastWorldPos = transform.position;
        idlePhaseSeed = (transform.GetInstanceID() & 255) * 0.13f;
        BindStandardHierarchy();
    }

    public void BindStandardHierarchy()
    {
        if (visualModel == null)
        {
            visualModel = AshboundRigUtils.EnsureVisualModelHierarchy(transform);
        }
        if (animator == null && visualModel != null)
        {
            animator = visualModel.GetComponent<Animator>();
        }

        if (visualModel != null)
        {
            legFL = visualModel.Find("LegFL");
            legFR = visualModel.Find("LegFR");
            legBL = visualModel.Find("LegBL");
            legBR = visualModel.Find("LegBR");
            headTr = visualModel.Find("Head");
            wingL = visualModel.Find("WingL");
            wingR = visualModel.Find("WingR");
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0.0001f) return;

        Vector3 delta = transform.position - lastWorldPos;
        delta.y = 0f;
        float speed = delta.magnitude / dt;
        lastWorldPos = transform.position;

        if (isDeadState)
        {
            deathProgress = Mathf.Min(1f, deathProgress + dt * 4.5f);
            if (visualModel != null && (animator == null || animator.runtimeAnimatorController == null))
            {
                visualModel.localRotation = Quaternion.Slerp(
                    visualModel.localRotation,
                    Quaternion.Euler(0f, 0f, 88f),
                    dt * 10f);
                Vector3 lp = visualModel.localPosition;
                lp.y = Mathf.Lerp(lp.y, -0.25f, dt * 8f);
                visualModel.localPosition = lp;
            }
            return;
        }

        if (attackAnimTimer > 0f)
        {
            attackAnimTimer = Mathf.Max(0f, attackAnimTimer - dt);
        }
        if (hurtAnimTimer > 0f)
        {
            hurtAnimTimer = Mathf.Max(0f, hurtAnimTimer - dt);
        }

        animState = speed > 4.2f ? CharacterAnimState.Run : (speed > 0.25f ? CharacterAnimState.Walk : CharacterAnimState.Idle);

        // Drive Animator parameters if a RuntimeAnimatorController is bound
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetFloat(AnimSpeedHash, speed);
            animator.SetBool(AnimMovingHash, speed > 0.25f);
            animator.SetBool(AnimDeadHash, false);
        }

        // Articulate procedural limb pivots cleanly without interfering with existing parent scripts
        if (legFL != null || legFR != null || legBL != null || legBR != null)
        {
            if (speed > 0.2f)
            {
                bool galloping = speed > 5.0f;
                gaitPhase += dt * Mathf.Clamp(speed * (galloping ? 2.15f : 1.75f), 3.6f, 16f);
                float maxAmp = galloping ? 36f : 24f;
                if (galloping)
                {
                    // Realistic asymmetrical 4-beat canter/gallop stride
                    float fl = Mathf.Sin(gaitPhase) * maxAmp;
                    float fr = Mathf.Sin(gaitPhase - 0.85f) * (maxAmp * 0.94f);
                    float bl = Mathf.Sin(gaitPhase - 2.35f) * (maxAmp * 1.02f);
                    float br = Mathf.Sin(gaitPhase - 3.15f) * (maxAmp * 0.96f);
                    if (legFL != null) legFL.localRotation = Quaternion.Euler(fl, 0f, 0f);
                    if (legFR != null) legFR.localRotation = Quaternion.Euler(fr, 0f, 0f);
                    if (legBL != null) legBL.localRotation = Quaternion.Euler(bl, 0f, 0f);
                    if (legBR != null) legBR.localRotation = Quaternion.Euler(br, 0f, 0f);
                }
                else
                {
                    // Smooth 4-beat equine walk / diagonal trot blend
                    float tDiag = Mathf.Clamp01((speed - 2.4f) / 2.6f);
                    float fl = Mathf.Sin(gaitPhase) * maxAmp;
                    float br = Mathf.Sin(gaitPhase + Mathf.Lerp(1.57f, 0f, tDiag)) * maxAmp;
                    float fr = Mathf.Sin(gaitPhase + Mathf.PI) * maxAmp;
                    float bl = Mathf.Sin(gaitPhase + Mathf.PI + Mathf.Lerp(1.57f, 0f, tDiag)) * maxAmp;
                    if (legFL != null) legFL.localRotation = Quaternion.Euler(fl, 0f, 0f);
                    if (legBR != null) legBR.localRotation = Quaternion.Euler(br, 0f, 0f);
                    if (legFR != null) legFR.localRotation = Quaternion.Euler(fr, 0f, 0f);
                    if (legBL != null) legBL.localRotation = Quaternion.Euler(bl, 0f, 0f);
                }
            }
            else
            {
                Quaternion id = Quaternion.identity;
                if (legFL != null) legFL.localRotation = Quaternion.Slerp(legFL.localRotation, id, dt * 10f);
                if (legFR != null) legFR.localRotation = Quaternion.Slerp(legFR.localRotation, id, dt * 10f);
                if (legBL != null) legBL.localRotation = Quaternion.Slerp(legBL.localRotation, id, dt * 10f);
                if (legBR != null) legBR.localRotation = Quaternion.Slerp(legBR.localRotation, id, dt * 10f);
            }
        }

        if (animateTransformBody && visualModel != null && (animator == null || animator.runtimeAnimatorController == null))
        {
            if (attackAnimTimer > 0f)
            {
                float p = Mathf.Sin((attackAnimTimer / 0.28f) * Mathf.PI);
                visualModel.localRotation = Quaternion.Euler(p * 18f, 0f, 0f);
                visualModel.localPosition = new Vector3(0f, p * 0.08f, p * 0.25f);
            }
            else if (hurtAnimTimer > 0f)
            {
                float p = Mathf.Sin((hurtAnimTimer / 0.22f) * Mathf.PI);
                visualModel.localRotation = Quaternion.Euler(-p * 16f, 0f, p * 8f);
            }
            else if (speed > 0.2f)
            {
                gaitPhase += dt * speed * 2.0f;
                visualModel.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(gaitPhase)) * 0.08f, 0f);
                visualModel.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(gaitPhase) * 3.5f);
            }
            else
            {
                float breathY = Mathf.Sin(Time.time * 2.0f + idlePhaseSeed) * 0.015f;
                visualModel.localPosition = Vector3.Lerp(visualModel.localPosition, new Vector3(0f, breathY, 0f), dt * 6f);
                visualModel.localRotation = Quaternion.Slerp(visualModel.localRotation, Quaternion.identity, dt * 8f);
            }
        }

        if (headTr != null)
        {
            if (attackAnimTimer > 0f)
            {
                float lunge = Mathf.Sin((attackAnimTimer / 0.28f) * Mathf.PI);
                headTr.localRotation = Quaternion.Euler(lunge * 26f, 0f, 0f);
            }
            else if (hurtAnimTimer > 0f)
            {
                float flinch = Mathf.Sin((hurtAnimTimer / 0.22f) * Mathf.PI);
                headTr.localRotation = Quaternion.Euler(-flinch * 24f, flinch * 14f, 0f);
            }
            else if (speed <= 0.25f)
            {
                float idleNod = Mathf.Sin(Time.time * 1.8f + idlePhaseSeed) * 5.5f;
                float idleLook = Mathf.Sin(Time.time * 0.9f + idlePhaseSeed * 2f) * 8f;
                headTr.localRotation = Quaternion.Slerp(headTr.localRotation, Quaternion.Euler(idleNod, idleLook, 0f), dt * 5f);
            }
            else
            {
                bool galloping = speed > 5.0f;
                float moveNod = Mathf.Sin(gaitPhase) * (galloping ? 8.5f : 5.2f);
                float moveReach = galloping ? 10f : 3.5f;
                headTr.localRotation = Quaternion.Slerp(headTr.localRotation, Quaternion.Euler(moveReach + moveNod, 0f, 0f), dt * 9f);
            }
        }
    }

    public void TriggerHurt()
    {
        hurtAnimTimer = 0.22f;
    }

    public void TriggerAttack()
    {
        attackAnimTimer = 0.28f;
        animState = CharacterAnimState.Attack;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetTrigger(AnimAttackTrig);
        }
    }

    public void TriggerChop()
    {
        attackAnimTimer = 0.28f;
        animState = CharacterAnimState.Chop;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetTrigger(AnimChopTrig);
        }
    }

    public void TriggerEat()
    {
        animState = CharacterAnimState.Eat;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetTrigger(AnimEatTrig);
        }
    }

    public void SetCarrying(bool carrying)
    {
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool(AnimCarryHash, carrying);
        }
    }

    public void TriggerDeath()
    {
        isDeadState = true;
        animState = CharacterAnimState.Dead;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool(AnimDeadHash, true);
            animator.SetTrigger(AnimDieTrig);
        }
    }
}

public static class AshboundRigUtils
{
    /// <summary>
    /// Guarantees a 'Root -> VisualModel' child hierarchy with an Animator component attached.
    /// Safe when called multiple times or on creatures whose visuals were built procedurally or via FBX.
    /// </summary>
    public static Transform EnsureVisualModelHierarchy(Transform root)
    {
        if (root == null) return null;

        Transform vm = root.Find("VisualModel");
        if (vm == null)
        {
            if (root.childCount > 0)
            {
                Transform firstChild = root.GetChild(0);
                // Avoid renaming camera holders on players
                if (firstChild.GetComponent<Camera>() == null && !firstChild.name.Contains("Camera"))
                {
                    vm = firstChild;
                }
            }

            if (vm == null)
            {
                GameObject vmObj = new GameObject("VisualModel");
                vmObj.transform.SetParent(root, false);
                vm = vmObj.transform;
            }
        }

        Animator anim = vm.GetComponent<Animator>();
        if (anim == null)
        {
            anim = vm.gameObject.AddComponent<Animator>();
            anim.applyRootMotion = false;
        }

        return vm;
    }

    public static ProceduralAnimationRig AttachRig(GameObject rootObj, bool animateTransformBody = false)
    {
        if (rootObj == null) return null;
        ProceduralAnimationRig rig = rootObj.GetComponent<ProceduralAnimationRig>();
        if (rig == null) rig = rootObj.AddComponent<ProceduralAnimationRig>();
        rig.animateTransformBody = animateTransformBody;
        rig.BindStandardHierarchy();
        return rig;
    }
}
