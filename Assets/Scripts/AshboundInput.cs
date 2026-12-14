using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameAction
{
    MoveForward,
    MoveBackward,
    MoveLeft,
    MoveRight,
    Jump,
    Sprint,
    Crouch,
    Interact,
    Upgrade,
    RotateBuild,
    Inventory,
    Book,
    Map,
    CameraToggle,
    DropItem,
    Attack,
    Secondary
}

public struct ActionDefinition
{
    public GameAction action;
    public string label;
    public KeyCode defaultKey;
    public bool allowMouseBind;
}

/// <summary>
/// Centralized remappable Input, Crouch/Sprint Hold-or-Click, Gameplay, Audio & Video preferences for Ashbound.
/// Automatically persists to PlayerPrefs and notifies audio, movement, camera & UI listeners on any change.
/// </summary>
public static class AshboundInput
{
    public static event Action OnSettingsChanged;

    public static readonly ActionDefinition[] AllActions =
    {
        new ActionDefinition { action = GameAction.MoveForward,  label = "Move Forward",      defaultKey = KeyCode.W,           allowMouseBind = false },
        new ActionDefinition { action = GameAction.MoveBackward, label = "Move Back",         defaultKey = KeyCode.S,           allowMouseBind = false },
        new ActionDefinition { action = GameAction.MoveLeft,     label = "Move Left",         defaultKey = KeyCode.A,           allowMouseBind = false },
        new ActionDefinition { action = GameAction.MoveRight,    label = "Move Right",        defaultKey = KeyCode.D,           allowMouseBind = false },
        new ActionDefinition { action = GameAction.Jump,         label = "Jump",              defaultKey = KeyCode.Space,       allowMouseBind = true  },
        new ActionDefinition { action = GameAction.Sprint,       label = "Sprint",            defaultKey = KeyCode.LeftShift,   allowMouseBind = true  },
        new ActionDefinition { action = GameAction.Crouch,       label = "Crouch",            defaultKey = KeyCode.LeftControl, allowMouseBind = true  },
        new ActionDefinition { action = GameAction.Interact,     label = "Interact",          defaultKey = KeyCode.E,           allowMouseBind = true  },
        new ActionDefinition { action = GameAction.Upgrade,      label = "Upgrade",           defaultKey = KeyCode.F,           allowMouseBind = true  },
        new ActionDefinition { action = GameAction.RotateBuild,  label = "Rotate Build",      defaultKey = KeyCode.R,           allowMouseBind = true  },
        new ActionDefinition { action = GameAction.Inventory,    label = "Backpack",          defaultKey = KeyCode.I,           allowMouseBind = false },
        new ActionDefinition { action = GameAction.Book,         label = "Field Book",        defaultKey = KeyCode.B,           allowMouseBind = false },
        new ActionDefinition { action = GameAction.Map,          label = "Map",               defaultKey = KeyCode.M,           allowMouseBind = false },
        new ActionDefinition { action = GameAction.CameraToggle, label = "Camera View",       defaultKey = KeyCode.V,           allowMouseBind = true  },
        new ActionDefinition { action = GameAction.DropItem,     label = "Drop Item",         defaultKey = KeyCode.Q,           allowMouseBind = false },
        new ActionDefinition { action = GameAction.Attack,       label = "Attack / Use",      defaultKey = KeyCode.Mouse0,      allowMouseBind = true  },
        new ActionDefinition { action = GameAction.Secondary,    label = "Secondary / Eat",   defaultKey = KeyCode.Mouse1,      allowMouseBind = true  },
    };

    private const string BindPrefix = "Ashbound_Key_";
    private const string PrefCrouchToggle = "Ashbound_CrouchToggle";
    private const string PrefSprintToggle = "Ashbound_SprintToggle";
    private const string PrefMouseSens = "Ashbound_MouseSens";
    private const string PrefSensLegacy = "Ashbound_Sens";
    private const string PrefInvertY = "Ashbound_InvertY";
    private const string PrefFOV = "Ashbound_FOV";
    private const string PrefHeadBob = "Ashbound_HeadBob";
    private const string PrefDefaultThirdPerson = "Ashbound_Default3rd";

    private const string PrefMasterVol = "Ashbound_Volume";
    private const string PrefSfxVol = "Ashbound_SfxVol";
    private const string PrefNatureVol = "Ashbound_NatureVol";
    private const string PrefFireVol = "Ashbound_FireVol";
    private const string PrefMuted = "Ashbound_Muted";

    private const string PrefQualityTier = "Ashbound_QualityTier";
    private const string PrefFullscreen = "Ashbound_Fullscreen";
    private const string PrefVSync = "Ashbound_VSync";
    private const string PrefTargetFps = "Ashbound_TargetFps";
    private const string PrefSimRadius = "Ashbound_SimRadius";
    private const string PrefDetailLevel = "Ashbound_DetailLevel";
    private const string PrefVolumetricFog = "Ashbound_VolumetricFog";

    private static readonly Dictionary<GameAction, KeyCode> bindings = new Dictionary<GameAction, KeyCode>();
    private static bool initialized = false;

    // Gameplay properties
    public static bool CrouchIsToggle { get; private set; }
    public static bool SprintIsToggle { get; private set; }
    public static float MouseSensitivity { get; private set; } = 100f;
    public static bool InvertY { get; private set; }
    public static float FieldOfView { get; private set; } = 68f;
    public static bool HeadBobEnabled { get; private set; } = true;
    public static bool DefaultThirdPerson { get; private set; }

    // Audio properties
    public static float MasterVolume { get; private set; } = 0.85f;
    public static float SfxVolume { get; private set; } = 0.88f;
    public static float NatureVolume { get; private set; } = 0.22f;
    public static float CampfireVolume { get; private set; } = 0.24f;
    public static bool Muted { get; private set; }

    // Video properties
    public static int QualityTier { get; private set; } = 2;
    public static bool Fullscreen { get; private set; } = true;
    public static bool VSyncEnabled { get; private set; } = false;
    public static int TargetFps { get; private set; } = 60;
    public static float ActiveBubbleRadius { get; private set; } = 150f;
    public static int DetailLevel { get; private set; } = 1; // 0=Simple, 1=Standard, 2=High
    public static bool VolumetricFogEnabled { get; private set; } = true;

    // Live Hold/Click runtime state
    private static bool crouchToggleState = false;
    private static bool sprintToggleState = false;
    private static int lastStanceFrame = -1;
    public static bool IsListeningForRebind { get; set; }

    public static void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;
        LoadAllFromPrefs();
    }

    public static void LoadAllFromPrefs()
    {
        bindings.Clear();
        for (int i = 0; i < AllActions.Length; i++)
        {
            ActionDefinition def = AllActions[i];
            int saved = PlayerPrefs.GetInt(BindPrefix + def.action, (int)def.defaultKey);
            bindings[def.action] = Enum.IsDefined(typeof(KeyCode), saved) ? (KeyCode)saved : def.defaultKey;
        }

        CrouchIsToggle = PlayerPrefs.GetInt(PrefCrouchToggle, 0) == 1;
        SprintIsToggle = PlayerPrefs.GetInt(PrefSprintToggle, 0) == 1;
        float fallbackSens = PlayerPrefs.HasKey(PrefSensLegacy) ? PlayerPrefs.GetFloat(PrefSensLegacy, 100f) : 100f;
        MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefMouseSens, fallbackSens), 20f, 260f);
        InvertY = PlayerPrefs.GetInt(PrefInvertY, 0) == 1;
        FieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(PrefFOV, 68f), 58f, 95f);
        HeadBobEnabled = PlayerPrefs.GetInt(PrefHeadBob, 1) == 1;
        DefaultThirdPerson = PlayerPrefs.GetInt(PrefDefaultThirdPerson, 0) == 1;

        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, 0.85f));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, 0.88f));
        NatureVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefNatureVol, 0.22f));
        CampfireVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefFireVol, 0.24f));
        Muted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;

        QualityTier = Mathf.Clamp(PlayerPrefs.GetInt(PrefQualityTier, 2), 0, 3);
        Fullscreen = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        VSyncEnabled = PlayerPrefs.GetInt(PrefVSync, 0) == 1;
        TargetFps = PlayerPrefs.GetInt(PrefTargetFps, 60);
        ActiveBubbleRadius = Mathf.Clamp(PlayerPrefs.GetFloat(PrefSimRadius, 150f), 60f, 240f);
        DetailLevel = Mathf.Clamp(PlayerPrefs.GetInt(PrefDetailLevel, 1), 0, 2);
        VolumetricFogEnabled = PlayerPrefs.GetInt(PrefVolumetricFog, 1) == 1;

        ApplyAudioAndVideoRuntime();
    }

    public static KeyCode GetKey(GameAction action)
    {
        EnsureInitialized();
        return bindings.TryGetValue(action, out KeyCode kc) ? kc : KeyCode.None;
    }

    public static bool GetAction(GameAction action)
    {
        if (IsListeningForRebind) return false;
        KeyCode kc = GetKey(action);
        if (kc == KeyCode.None) return false;
        if (Input.GetKey(kc)) return true;

        // Optional clean secondary defaults when uncontested
        if (action == GameAction.Crouch && kc == KeyCode.LeftControl && !IsKeyAssignedElsewhere(KeyCode.C, GameAction.Crouch))
            return Input.GetKey(KeyCode.C);
        if (action == GameAction.Inventory && kc == KeyCode.I && !IsKeyAssignedElsewhere(KeyCode.Tab, GameAction.Inventory))
            return Input.GetKey(KeyCode.Tab);
        return false;
    }

    public static bool GetActionDown(GameAction action)
    {
        if (IsListeningForRebind) return false;
        KeyCode kc = GetKey(action);
        if (kc == KeyCode.None) return false;
        if (Input.GetKeyDown(kc)) return true;

        if (action == GameAction.Crouch && kc == KeyCode.LeftControl && !IsKeyAssignedElsewhere(KeyCode.C, GameAction.Crouch))
            return Input.GetKeyDown(KeyCode.C);
        if (action == GameAction.Inventory && kc == KeyCode.I && !IsKeyAssignedElsewhere(KeyCode.Tab, GameAction.Inventory))
            return Input.GetKeyDown(KeyCode.Tab);
        return false;
    }

    public static bool GetActionUp(GameAction action)
    {
        if (IsListeningForRebind) return false;
        KeyCode kc = GetKey(action);
        if (kc == KeyCode.None) return false;
        if (Input.GetKeyUp(kc)) return true;

        if (action == GameAction.Crouch && kc == KeyCode.LeftControl && !IsKeyAssignedElsewhere(KeyCode.C, GameAction.Crouch))
            return Input.GetKeyUp(KeyCode.C);
        if (action == GameAction.Inventory && kc == KeyCode.I && !IsKeyAssignedElsewhere(KeyCode.Tab, GameAction.Inventory))
            return Input.GetKeyUp(KeyCode.Tab);
        return false;
    }

    public static Vector2 GetMoveVector()
    {
        EnsureInitialized();
        if (IsListeningForRebind) return Vector2.zero;

        float x = 0f;
        float z = 0f;
        if (GetAction(GameAction.MoveForward)) z += 1f;
        if (GetAction(GameAction.MoveBackward)) z -= 1f;
        if (GetAction(GameAction.MoveRight)) x += 1f;
        if (GetAction(GameAction.MoveLeft)) x -= 1f;

        // Keep Arrow keys working as fallback when not rebound to movement actions
        if (Mathf.Approximately(z, 0f))
        {
            if (!IsKeyAssigned(KeyCode.UpArrow) && Input.GetKey(KeyCode.UpArrow)) z += 1f;
            if (!IsKeyAssigned(KeyCode.DownArrow) && Input.GetKey(KeyCode.DownArrow)) z -= 1f;
        }
        if (Mathf.Approximately(x, 0f))
        {
            if (!IsKeyAssigned(KeyCode.RightArrow) && Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (!IsKeyAssigned(KeyCode.LeftArrow) && Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
        }

        Vector2 v = new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(z, -1f, 1f));
        if (v.sqrMagnitude > 1f) v.Normalize();
        return v;
    }

    public static bool IsCrouchActive(bool forceLowCeiling)
    {
        UpdateHoldClickStates();
        if (forceLowCeiling)
        {
            crouchToggleState = true;
            return true;
        }
        return CrouchIsToggle ? crouchToggleState : GetAction(GameAction.Crouch);
    }

    public static bool IsSprintActive(bool canSprint)
    {
        UpdateHoldClickStates();
        if (!canSprint)
        {
            sprintToggleState = false;
            return false;
        }
        return SprintIsToggle ? sprintToggleState : GetAction(GameAction.Sprint);
    }

    public static void ClearStanceToggles()
    {
        crouchToggleState = false;
        sprintToggleState = false;
    }

    private static void UpdateHoldClickStates()
    {
        if (lastStanceFrame == Time.frameCount) return;
        lastStanceFrame = Time.frameCount;

        if (Time.timeScale == 0f || IsListeningForRebind) return;
        if (UIManager.Instance != null && UIManager.Instance.IsAnyModalOpen) return;

        if (CrouchIsToggle && GetActionDown(GameAction.Crouch))
            crouchToggleState = !crouchToggleState;
        else if (!CrouchIsToggle)
            crouchToggleState = GetAction(GameAction.Crouch);

        if (SprintIsToggle && GetActionDown(GameAction.Sprint))
            sprintToggleState = !sprintToggleState;
        else if (!SprintIsToggle)
            sprintToggleState = GetAction(GameAction.Sprint);
    }

    public static void Rebind(GameAction action, KeyCode newKey)
    {
        EnsureInitialized();
        if (newKey == KeyCode.None || newKey == KeyCode.Escape) return;

        KeyCode oldKey = GetKey(action);
        if (oldKey == newKey) return;

        // Swap any conflicting binding cleanly so no action becomes stranded
        foreach (var def in AllActions)
        {
            if (def.action != action && bindings.TryGetValue(def.action, out KeyCode existing) && existing == newKey)
            {
                if (oldKey != KeyCode.None && (def.allowMouseBind || !IsMouseKey(oldKey)))
                {
                    bindings[def.action] = oldKey;
                    PlayerPrefs.SetInt(BindPrefix + def.action, (int)oldKey);
                }
            }
        }

        bindings[action] = newKey;
        PlayerPrefs.SetInt(BindPrefix + action, (int)newKey);
        PlayerPrefs.Save();
        crouchToggleState = false;
        sprintToggleState = false;
        OnSettingsChanged?.Invoke();
    }

    public static void SetCrouchToggle(bool isToggle)
    {
        EnsureInitialized();
        CrouchIsToggle = isToggle;
        crouchToggleState = false;
        PlayerPrefs.SetInt(PrefCrouchToggle, isToggle ? 1 : 0);
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    public static void SetSprintToggle(bool isToggle)
    {
        EnsureInitialized();
        SprintIsToggle = isToggle;
        sprintToggleState = false;
        PlayerPrefs.SetInt(PrefSprintToggle, isToggle ? 1 : 0);
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    public static void SetMouseSensitivity(float sens)
    {
        EnsureInitialized();
        MouseSensitivity = Mathf.Clamp(sens, 20f, 260f);
        PlayerPrefs.SetFloat(PrefMouseSens, MouseSensitivity);
        PlayerPrefs.SetFloat(PrefSensLegacy, MouseSensitivity);
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    public static void SetInvertY(bool invert)
    {
        EnsureInitialized();
        InvertY = invert;
        PlayerPrefs.SetInt(PrefInvertY, invert ? 1 : 0);
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    public static void SetFieldOfView(float fov)
    {
        EnsureInitialized();
        FieldOfView = Mathf.Clamp(fov, 58f, 95f);
        PlayerPrefs.SetFloat(PrefFOV, FieldOfView);
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    public static void SetHeadBob(bool enabled)
    {
        EnsureInitialized();
        HeadBobEnabled = enabled;
        PlayerPrefs.SetInt(PrefHeadBob, enabled ? 1 : 0);
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    public static void SetDefaultThirdPerson(bool thirdPerson)
    {
        EnsureInitialized();
        DefaultThirdPerson = thirdPerson;
        PlayerPrefs.SetInt(PrefDefaultThirdPerson, thirdPerson ? 1 : 0);
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    public static void SetAudioVolumes(float master, float sfx, float nature, float campfire, bool muted)
    {
        EnsureInitialized();
        MasterVolume = Mathf.Clamp01(master);
        SfxVolume = Mathf.Clamp01(sfx);
        NatureVolume = Mathf.Clamp01(nature);
        CampfireVolume = Mathf.Clamp01(campfire);
        Muted = muted;

        PlayerPrefs.SetFloat(PrefMasterVol, MasterVolume);
        PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
        PlayerPrefs.SetFloat(PrefNatureVol, NatureVolume);
        PlayerPrefs.SetFloat(PrefFireVol, CampfireVolume);
        PlayerPrefs.SetInt(PrefMuted, Muted ? 1 : 0);
        PlayerPrefs.Save();

        ApplyAudioAndVideoRuntime();
        OnSettingsChanged?.Invoke();
    }

    public static void SetVideoSettings(int qualityTier, bool fullscreen, bool vsync)
    {
        EnsureInitialized();
        QualityTier = Mathf.Clamp(qualityTier, 0, 3);
        Fullscreen = fullscreen;
        VSyncEnabled = vsync;

        PlayerPrefs.SetInt(PrefQualityTier, QualityTier);
        PlayerPrefs.SetInt(PrefFullscreen, Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(PrefVSync, VSyncEnabled ? 1 : 0);
        PlayerPrefs.Save();

        ApplyAudioAndVideoRuntime();
        OnSettingsChanged?.Invoke();
    }

    public static void SetTargetFps(int fps)
    {
        EnsureInitialized();
        TargetFps = fps;
        if (fps > 0) VSyncEnabled = false;
        PlayerPrefs.SetInt(PrefTargetFps, TargetFps);
        PlayerPrefs.SetInt(PrefVSync, VSyncEnabled ? 1 : 0);
        PlayerPrefs.Save();
        ApplyAudioAndVideoRuntime();
        OnSettingsChanged?.Invoke();
    }

    public static void SetActiveBubbleRadius(float radius)
    {
        EnsureInitialized();
        ActiveBubbleRadius = Mathf.Clamp(radius, 60f, 240f);
        PlayerPrefs.SetFloat(PrefSimRadius, ActiveBubbleRadius);
        PlayerPrefs.Save();
        ApplyAudioAndVideoRuntime();
        OnSettingsChanged?.Invoke();
    }

    public static void SetDetailLevel(int detail)
    {
        EnsureInitialized();
        DetailLevel = Mathf.Clamp(detail, 0, 2);
        PlayerPrefs.SetInt(PrefDetailLevel, DetailLevel);
        PlayerPrefs.Save();
        ApplyAudioAndVideoRuntime();
        OnSettingsChanged?.Invoke();
    }

    public static void SetVolumetricFogEnabled(bool enabled)
    {
        EnsureInitialized();
        VolumetricFogEnabled = enabled;
        PlayerPrefs.SetInt(PrefVolumetricFog, enabled ? 1 : 0);
        PlayerPrefs.Save();
        ApplyAudioAndVideoRuntime();
        OnSettingsChanged?.Invoke();
    }

    public static void ApplyAudioAndVideoRuntime()
    {
        AudioListener.volume = Muted ? 0f : MasterVolume;
        if (AshboundAudioManager.Instance != null)
        {
            AshboundAudioManager.Instance.ApplyVolumeProfile(SfxVolume, NatureVolume, CampfireVolume);
        }

        if (QualitySettings.names.Length > 0)
        {
            int maxLvl = QualitySettings.names.Length - 1;
            int mapped = Mathf.Clamp(Mathf.RoundToInt((QualityTier / 3f) * maxLvl), 0, maxLvl);
            if (QualitySettings.GetQualityLevel() != mapped)
                QualitySettings.SetQualityLevel(mapped, applyExpensiveChanges: true);
        }

        // Enforce FPS Cap + VSync cleanly
        if (VSyncEnabled)
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
        }
        else
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFps > 0 ? TargetFps : -1;
        }

        // Apply lightweight graphics scaling for mid/low-spec PCs
        if (QualityTier == 0 || DetailLevel == 0)
        {
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.shadowDistance = 22f;
            QualitySettings.lodBias = 0.50f;
            QualitySettings.globalTextureMipmapLimit = 1;
            QualitySettings.pixelLightCount = 1;
        }
        else if (QualityTier == 1 || DetailLevel == 1)
        {
            QualitySettings.shadows = ShadowQuality.HardOnly;
            QualitySettings.shadowDistance = 48f;
            QualitySettings.lodBias = 0.80f;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.pixelLightCount = 2;
        }
        else if (QualityTier == 2)
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 78f;
            QualitySettings.lodBias = 1.0f;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.pixelLightCount = 4;
        }
        else
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 120f;
            QualitySettings.lodBias = 1.4f;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.pixelLightCount = 6;
        }

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.farClipPlane = ActiveBubbleRadius <= 110f ? 280f : (ActiveBubbleRadius <= 165f ? 420f : 650f);
        }

        if (Screen.fullScreen != Fullscreen)
            Screen.fullScreen = Fullscreen;

        AshboundPerformanceOptimizer.NotifySettingsUpdated();
        AshboundAtmosphereVolumetrics.NotifySettingsChanged();
    }

    public static void ResetAllToDefaults()
    {
        EnsureInitialized();
        bindings.Clear();
        for (int i = 0; i < AllActions.Length; i++)
        {
            bindings[AllActions[i].action] = AllActions[i].defaultKey;
            PlayerPrefs.SetInt(BindPrefix + AllActions[i].action, (int)AllActions[i].defaultKey);
        }

        CrouchIsToggle = false;
        SprintIsToggle = false;
        MouseSensitivity = 100f;
        InvertY = false;
        FieldOfView = 68f;
        HeadBobEnabled = true;
        DefaultThirdPerson = false;

        MasterVolume = 0.85f;
        SfxVolume = 0.88f;
        NatureVolume = 0.22f;
        CampfireVolume = 0.24f;
        Muted = false;

        QualityTier = 2;
        Fullscreen = true;
        VSyncEnabled = true;
        VolumetricFogEnabled = true;

        PlayerPrefs.SetInt(PrefCrouchToggle, 0);
        PlayerPrefs.SetInt(PrefSprintToggle, 0);
        PlayerPrefs.SetFloat(PrefMouseSens, MouseSensitivity);
        PlayerPrefs.SetFloat(PrefSensLegacy, MouseSensitivity);
        PlayerPrefs.SetInt(PrefInvertY, 0);
        PlayerPrefs.SetFloat(PrefFOV, FieldOfView);
        PlayerPrefs.SetInt(PrefHeadBob, 1);
        PlayerPrefs.SetInt(PrefDefaultThirdPerson, 0);
        PlayerPrefs.SetFloat(PrefMasterVol, MasterVolume);
        PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
        PlayerPrefs.SetFloat(PrefNatureVol, NatureVolume);
        PlayerPrefs.SetFloat(PrefFireVol, CampfireVolume);
        PlayerPrefs.SetInt(PrefMuted, 0);
        PlayerPrefs.SetInt(PrefQualityTier, QualityTier);
        PlayerPrefs.SetInt(PrefFullscreen, 1);
        PlayerPrefs.SetInt(PrefVSync, 1);
        PlayerPrefs.SetInt(PrefVolumetricFog, 1);
        PlayerPrefs.Save();

        crouchToggleState = false;
        sprintToggleState = false;
        ApplyAudioAndVideoRuntime();
        OnSettingsChanged?.Invoke();
    }

    public static void ResetKeybindsOnly()
    {
        EnsureInitialized();
        bindings.Clear();
        for (int i = 0; i < AllActions.Length; i++)
        {
            bindings[AllActions[i].action] = AllActions[i].defaultKey;
            PlayerPrefs.SetInt(BindPrefix + AllActions[i].action, (int)AllActions[i].defaultKey);
        }
        CrouchIsToggle = false;
        SprintIsToggle = false;
        PlayerPrefs.SetInt(PrefCrouchToggle, 0);
        PlayerPrefs.SetInt(PrefSprintToggle, 0);
        PlayerPrefs.Save();
        crouchToggleState = false;
        sprintToggleState = false;
        OnSettingsChanged?.Invoke();
    }

    public static string GetKeyLabel(GameAction action)
    {
        return FormatKeyName(GetKey(action));
    }

    public static string FormatKeyName(KeyCode kc)
    {
        return kc switch
        {
            KeyCode.Mouse0 => "LMB",
            KeyCode.Mouse1 => "RMB",
            KeyCode.Mouse2 => "MMB",
            KeyCode.LeftShift => "L-Shift",
            KeyCode.RightShift => "R-Shift",
            KeyCode.LeftControl => "L-Ctrl",
            KeyCode.RightControl => "R-Ctrl",
            KeyCode.LeftAlt => "L-Alt",
            KeyCode.RightAlt => "R-Alt",
            KeyCode.Space => "Space",
            KeyCode.Return => "Enter",
            KeyCode.BackQuote => "~",
            KeyCode.UpArrow => "Up",
            KeyCode.DownArrow => "Down",
            KeyCode.LeftArrow => "Left",
            KeyCode.RightArrow => "Right",
            _ => kc.ToString()
        };
    }

    private static bool IsMouseKey(KeyCode kc)
    {
        return kc >= KeyCode.Mouse0 && kc <= KeyCode.Mouse6;
    }

    private static bool IsKeyAssigned(KeyCode kc)
    {
        foreach (var kv in bindings)
            if (kv.Value == kc) return true;
        return false;
    }

    private static bool IsKeyAssignedElsewhere(KeyCode kc, GameAction ignoreAction)
    {
        foreach (var kv in bindings)
            if (kv.Key != ignoreAction && kv.Value == kc) return true;
        return false;
    }
}
