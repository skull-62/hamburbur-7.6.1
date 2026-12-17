using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Reflection;
using GorillaLocomotion;
using GorillaNetworking;
using hamburbur.GUI;
using hamburbur.Managers;
using hamburbur.Mod_Backend;
using hamburbur.Mods.Settings;
using hamburbur.Plugins;
using hamburbur.Tools;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using Photon.Voice.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Video;

namespace hamburbur;

public class Plugin : MonoBehaviour
{
    public bool MenuLoaded;
    public float WhenMenuLoaded;
    public bool JarvisDidFirstInitialisation;

    public bool PlayedStartAnim;

    public readonly Color MainColour = new(0.1694782f, 0.1504984f, 0.3584906f);

    public readonly Vector3 MenuLocalPositionLeft = new(0.06f, 0.05f, 0.06f);
    public readonly Vector3 MenuLocalPositionRight = new(-0.06f, 0.05f, 0.06f);
    public readonly Quaternion MenuLocalRotationLeft = Quaternion.Euler(315f, 345f, 180f);
    public readonly Quaternion MenuLocalRotationRight = Quaternion.Euler(315f, 15f, 0f);

    public readonly Color SecondaryColour = new(0.03906193f, 0.0252314f, 0.1981132f);

    public readonly Dictionary<string, string> SpecialCosmetics = new();
    public readonly Dictionary<string, string> SpecialCosmeticsDetailed = new();

    private AudioSource menuAudioSource;
    public static Plugin Instance { get; private set; }

    public AssetBundle HamburburBundle { get; private set; }
    public GameObject ComponentHolder { get; private set; }
    public AudioClip HamburgerSound { get; private set; }

    public TMP_FontAsset DiloWorldFont { get; private set; }

    public Texture2D HamburburIcon { get; private set; }
    public Texture2D ErrorIcon { get; private set; }

    public Camera FirstPersonCamera { get; private set; }
    public Camera ThirdPersonCamera { get; private set; }

    public GameObject GnomePrefab { get; private set; }

    public bool IsSteam { get; private set; }

    public Material MainMaterial { get; private set; }
    public Material SecondaryMaterial { get; private set; }

    private void Awake() => Instance = this;

    private void Start() {
        if (!PatchManager.PatchAll())
            return;

        GorillaTagger.OnPlayerSpawned(OnGameInitialized);
    }

    private void DelayedStart() {
        Transform realRight = new GameObject("RealRightController").transform;
        Tools.Utils.RealRightController = realRight;

        Transform realLeft = new GameObject("RealLeftController").transform;
        Tools.Utils.RealLeftController = realLeft;

        GameObject menuParent = new("hamburbur menu parent");

        menuParent.transform.SetParent(realLeft);
        menuParent.transform.localPosition = MenuLocalPositionLeft;
        menuParent.transform.localRotation = MenuLocalRotationLeft;
        menuParent.transform.localScale = Vector3.one;

        GameObject menuPrefab = HamburburBundle.LoadAsset<GameObject>("hamburburv2");

        Themes.ThemesDict["hamburburv2"] = menuPrefab;

        ComponentHolder.AddComponent<InputManager>();

        ComponentHolder.AddComponent<MenuHandler>()
            .SetUpMenu(
                menuPrefab,
                menuParent.transform,
                Vector3.zero,
                Quaternion.identity,
                MainColour,
                SecondaryColour,
                -0.29f,
                false,
                true
            );
    }

    private void OnGameInitialized() {
        Debug.Log(Constants.HamburgerAscii + Constants.HamburburTextAscii + Constants.PluginDescription);

        IsSteam = PlayFabAuthenticator.instance.platform.PlatformTag.Contains("Steam");

        Stream bundleStream =
                Assembly.GetExecutingAssembly().GetManifestResourceStream("hamburbur.Resources.hamburbur");

        HamburburBundle = AssetBundle.LoadFromStream(bundleStream);
        bundleStream?.Close();

        MainMaterial = new Material(Shaders.UberShader) { color = MainColour, };
        SecondaryMaterial = new Material(Shaders.UberShader) { color = SecondaryColour, };

        ComponentHolder = new GameObject("hamburbur components");
        ComponentHolder.AddComponent<CoroutineManager>();

        menuAudioSource = ComponentHolder.AddComponent<AudioSource>();
        menuAudioSource.spatialBlend = 0f;
        menuAudioSource.playOnAwake = false;

        HamburburIcon = HamburburBundle.LoadAsset<Texture2D>("hamburburStatus");
        ErrorIcon = HamburburBundle.LoadAsset<Texture2D>("errorStatus");

        FirstPersonCamera = GTPlayer.Instance.mainCamera;
        ThirdPersonCamera = GorillaTagger.Instance.thirdPersonCamera?.transform.GetChild(0)?.GetComponent<Camera>();

        if (PlayerPrefsExtensions.GetBool(DoLoadingScreen.PlayerPrefsKey, true)) {
            GameObject loadingScreenHolder = new("hamburbur loading screen");
            loadingScreenHolder.AddComponent<LoadingScreenManager>();
        }
        DelayedStart();
    }

    private static readonly Queue<float> MasterNotifTimes = new();

    public void PlaySound(AudioClip clip) {
        if (clip != null && menuAudioSource != null) menuAudioSource.PlayOneShot(clip);
    }
}
