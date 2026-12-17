using System.Collections.Generic;
using GorillaLocomotion.Climbing;
using hamburbur.Components;
using hamburbur.Managers;
using hamburbur.Mod_Backend;
using hamburbur.Mods.Settings;
using hamburbur.Tools;
using UnityEngine;

namespace hamburbur.Mods.Movement;

[hamburburmod(nameof(Platforms), "Show platforms when you press the grip buttons", ButtonType.Togglable, AccessSetting.Public, EnabledType.Disabled, 0)]
public class Platforms : hamburburmod
{
    private static Platforms instance;

    private static readonly Dictionary<VRRig, (GameObject leftPlatform, GameObject rightPlatform)> platforms = [];
    private GorillaClimbable leftClimbable;
    private GameObject leftPlatform;

    private GorillaClimbable rightClimbable;
    private GameObject rightPlatform;

    private List<Renderer> platformRenderers;

    protected override void Start() {
        platformRenderers = [];
        instance = this;
        RigUtils.OnRigUnloaded += rig => {
            if (!platforms.Remove(rig, out (GameObject leftPlatform, GameObject rightPlatform) _)) return;

            if (leftPlatform != null) RemoveLeftPlatform();
            if (rightPlatform != null) RemoveRightPlatform();
        };
    }

    protected override void LateUpdate() {
        if (InputManager.Instance.RightGrip.WasPressed) {
            rightPlatform.SetActive(true);

            if (!StickyPlatforms.IsEnabled) {
                rightPlatform.transform.position = Tools.Utils.RealRightController.position - Tools.Utils.RealRightController.right * 0.05f;
            }
            else rightPlatform.transform.position = Tools.Utils.RealRightController.position;
            rightPlatform.transform.rotation = Tools.Utils.RealRightController.rotation;
        }
        else if (InputManager.Instance.RightGrip.WasReleased) {
            rightPlatform.SetActive(false);
        }

        if (InputManager.Instance.LeftGrip.WasPressed) {
            leftPlatform.SetActive(true);

            if (!StickyPlatforms.IsEnabled) {
                leftPlatform.transform.position = Tools.Utils.RealLeftController.position + Tools.Utils.RealLeftController.right * 0.05f;
            }
            else leftPlatform.transform.position = Tools.Utils.RealLeftController.position;
            leftPlatform.transform.rotation = Tools.Utils.RealLeftController.rotation;
        }
        else if (InputManager.Instance.LeftGrip.WasReleased) {
            leftPlatform.SetActive(false);
        }
    }

    Color platformColor = Color.red;
    float h = 0f;
    protected override void Update() {
        if (platformRenderers == null || platformRenderers.Count <= 0) return;
        h = (h + 2f) % 360f;
        platformColor = Color.HSVToRGB(h, 0.8f, 1f);
        foreach (var renderer in platformRenderers) {
            if (renderer != null) renderer.material.color = platformColor;
        }
    }

    protected override void OnEnable() {
        rightPlatform = CreatePlatform(ref rightClimbable);
        leftPlatform = CreatePlatform(ref leftClimbable);

        StickyPlatforms.ToggledPlatformsSticky += UpdatePlatformsSticky;
    }

    protected override void OnDisable() {
        RemoveLeftPlatform();
        RemoveRightPlatform();

        StickyPlatforms.ToggledPlatformsSticky -= UpdatePlatformsSticky;
    }

    private void RemoveLeftPlatform() {
        if (leftPlatform == null) return;
        if (leftPlatform.TryGetComponent(out Renderer leftRenderer)) {
            platformRenderers.Remove(leftRenderer);
        }
        leftPlatform.Obliterate();
    }

    private void RemoveRightPlatform() {
        if (rightPlatform == null) return;
        if (rightPlatform.TryGetComponent(out Renderer rightRenderer)) {
            platformRenderers.Remove(rightRenderer);
        }
        rightPlatform.Obliterate();
    }

    private void UpdatePlatformsSticky(bool isSticky) {
        leftClimbable.enabled = isSticky;
        rightClimbable.enabled = isSticky;
    }

    private GameObject CreatePlatform(ref GorillaClimbable gorillaClimbable) {
        GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.SetActive(false);

        if (platform.TryGetComponent(out Renderer renderer)) {
            renderer.material.shader = Shaders.UberShader;
            platformRenderers.Add(renderer);
        }

        platform.transform.localScale = new Vector3(0.015f, 0.28f, 0.28f);
        // platform.AddComponent<ColourChanger>();

        GameObject gorillaClimbableObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gorillaClimbableObject.GetComponent<Renderer>().Obliterate();
        gorillaClimbableObject.transform.localScale = Vector3.one * 0.5f;
        gorillaClimbableObject.transform.SetParent(platform.transform);
        gorillaClimbableObject.transform.localPosition = Vector3.zero;
        gorillaClimbableObject.transform.localRotation = Quaternion.identity;
        gorillaClimbable = gorillaClimbableObject.AddComponent<GorillaClimbable>();
        gorillaClimbableObject.SetLayer(UnityLayer.GorillaInteractable);

        gorillaClimbable.enabled = StickyPlatforms.IsEnabled;

        return platform;
    }
}