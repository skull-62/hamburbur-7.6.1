using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using GorillaNetworking;
using hamburbur.Components;
using hamburbur.Managers;
using hamburbur.Mod_Backend;
using hamburbur.Mods.Movement;
using hamburbur.Mods.Settings;
using hamburbur.Plugins;
using hamburbur.Tools;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace hamburbur.GUI;

public class GUIHandler : Singleton<GUIHandler>
{
    public TextMeshProUGUI NotificationText;

    public GameObject Canvas;

    public GameObject CategoryButtonPrefab;
    public GameObject ModButtonPrefab;

    public GameObject Menu;

    public bool Open;

    private TextMeshProUGUI fpsText;

    private float lastFpsUpdate;
    private float lastTimeDataStreamed;

    private void Start() {
        GameObject canvasPrefab = Plugin.Instance.HamburburBundle.LoadAsset<GameObject>("HamburburGUICanvas");
        Canvas = Instantiate(canvasPrefab);
        canvasPrefab.Obliterate();
        Canvas.name = "HamburburGUICanvas";

        // Watermark has been disabled due to the new array list and the fact that it's annoying
        /*Canvas.transform.TakeChild(2, 1).GetComponent<TextMeshProUGUI>().text =
                $"Build {Constants.PluginVersion}";*/

        CategoryButtonPrefab = Plugin.Instance.HamburburBundle.LoadAsset<GameObject>("CategoryButton");
        ModButtonPrefab = Plugin.Instance.HamburburBundle.LoadAsset<GameObject>("ModButton");

        NotificationText = Canvas.transform.Find("NotificationText").GetComponent<TextMeshProUGUI>();
        NotificationText.text = "";

        Menu = Canvas.transform.TakeChild(1).gameObject;
        Menu.AddComponent<DragObject>();
        fpsText = Menu.transform.TakeChild(1, 1).GetComponent<TextMeshProUGUI>();

        Menu.transform.TakeChild(4).GetComponent<Button>().onClick
            .AddListener(() => ButtonHandler.Instance.SetCategory(nameof(Main)));

        Menu.transform.TakeChild(5).GetComponent<Button>().onClick
            .AddListener(() => NetworkSystem.Instance.ReturnToSinglePlayer());

        Menu.transform.TakeChild(3, 0, 0, 0).AddComponent<GreetingHandler>();


        /*
        Menu.transform.TakeChild(3, 0, 0, 1, 0).GetComponent<TMP_InputField>().onSelect
            .AddListener(_ => WASDFly.DisableMovement = true);

        Menu.transform.TakeChild(3, 0, 0, 1, 0).GetComponent<TMP_InputField>().onDeselect
            .AddListener(_ => WASDFly.DisableMovement = false); */


        //Join Button
        Menu.transform.TakeChild(3, 0, 0, 1, 2).GetComponent<Button>().onClick.AddListener(() => {
            string text = Menu.transform.TakeChild(3, 0, 0, 1, 0)
                              .GetComponent<TMP_InputField>().text;

            if (text.IsNullOrEmpty())
                return;

            PhotonNetworkController.Instance.AttemptToJoinSpecificRoom(text, JoinType.Solo);
        });

        SetUpButtons();

        foreach (Button button in Canvas.GetComponentsInChildren<Button>(true))
            button.gameObject.GetOrAddComponent<ButtonPressAnimator>();

        Menu.SetActive(false);

        Plugin.Instance.MenuLoaded = true;
        Plugin.Instance.WhenMenuLoaded = Time.time;
    }

    private void Update() {
        if (Menu == null ||
            MenuHandler.Instance == null ||
            MenuHandler.Instance.Menu == null)
            return;

        if (Menu.activeInHierarchy && lastFpsUpdate + 0.05f < Time.time) {
            lastFpsUpdate = Time.time;
            int fps = Mathf.FloorToInt(1f / Time.unscaledDeltaTime);
            string colour = fps > 60 ? fps > 72 ? "green" : "yellow" : "red";
            fpsText.text = $"<color={colour}>{fps}</color> FPS";
        }

        if (UnityInput.Current.GetKeyDown(KeyCode.Tab))
            Menu.SetActive(!Menu.activeSelf);

        if (UnityInput.Current.GetKeyDown(KeyCode.H)) {
            if (!Open) {
                GameObject menu = MenuHandler.Instance.Menu;
                Camera cameraToUse = Tools.Utils.GetActiveCamera();

                if (menu == null || cameraToUse == null || menu.transform.parent == null)
                    return;

                menu.transform.parent.SetParent(cameraToUse.transform);
                menu.transform.parent.localRotation = Quaternion.Euler(270f, 270f, 0f);
                menu.transform.parent.localPosition = new Vector3(0f, 0f, 0.5f);

                StartCoroutine(MenuHandler.Instance.OpenMenu());
            }
            else {
                StartCoroutine(CloseMenu());
            }

            Open = !Open;
        }

        if (!Open)
            return;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) {
            Camera cameraToUse = Tools.Utils.GetActiveCamera();

            if (cameraToUse == null)
                return;

            if (Physics.Raycast(cameraToUse.ScreenPointToRay(Mouse.current.position.ReadValue()),
                        out RaycastHit hit,
                        0.6f, 1 << 2, QueryTriggerInteraction.Collide))
                if (hit.collider.TryGetComponent(out ButtonCollider buttonCollider))
                    buttonCollider.Press();
        }

        if (lastTimeDataStreamed + 0.1f > Time.time)
            return;

        lastTimeDataStreamed = Time.time;
    }

    public IEnumerator CloseMenu() {
        yield return StartCoroutine(MenuHandler.Instance.CloseMenu());

        GameObject menu = MenuHandler.Instance.Menu;

        menu.transform.parent.SetParent(Tools.Utils.RealLeftController);
        menu.transform.parent.localPosition = Plugin.Instance.MenuLocalPositionLeft;
        menu.transform.parent.localRotation = Plugin.Instance.MenuLocalRotationLeft;
    }

    private void SetUpButtons() {
        Transform categoryContent = Menu.transform.TakeChild(1).TakeChild(0).TakeChild(0).TakeChild(0);
        Transform modContent = Menu.transform.TakeChild(2, 0).TakeChild(0);

        foreach (KeyValuePair<string, ValueTuple<Type, hamburburmod>[]> category in Buttons.Categories) {
            foreach (ValueTuple<Type, hamburburmod> mod in category.Value)
                if (category.Key == nameof(Main)) {
                    GameObject categoryButton = Instantiate(CategoryButtonPrefab, categoryContent);
                    categoryButton.GetComponentInChildren<TextMeshProUGUI>().text = Buttons.GetDisplayName(mod.Item2);
                    Button categoryUiButton = categoryButton.GetComponent<Button>();
                    categoryUiButton.onClick.AddListener(() => mod.Item2.Toggle(ButtonState.Normal));
                    categoryUiButton.gameObject.GetOrAddComponent<ButtonPressAnimator>();

                    mod.Item2.AssociatedGUIButton = categoryButton;
                    categoryButton.SetActive(Buttons.IsMainCategoryVisible(mod.Item2));
                }
                else {
                    GameObject modButton = Instantiate(ModButtonPrefab, modContent);
                    modButton.transform.TakeChild(0).GetComponent<TextMeshProUGUI>().text =
                            Buttons.GetDisplayName(mod.Item2);
                    modButton.transform.TakeChild(1).GetComponent<TextMeshProUGUI>().text =
                            mod.Item2.AssociatedAttribute.Description;

                    modButton.transform.TakeChild(2, 0).gameObject
                             .SetActive(mod.Item2.AssociatedAttribute.ButtonType != ButtonType.Incremental);

                    modButton.transform.TakeChild(2, 1).gameObject
                             .SetActive(mod.Item2.AssociatedAttribute.ButtonType == ButtonType.Incremental);

                    Button normalButton = modButton.transform.TakeChild(2, 0).GetComponent<Button>();
                    Button minusButton = modButton.transform.TakeChild(2, 1).TakeChild(0).GetComponent<Button>();
                    Button plusButton = modButton.transform.TakeChild(2, 1).TakeChild(1).GetComponent<Button>();

                    normalButton.onClick.AddListener(() => mod.Item2.Toggle(ButtonState.Normal));
                    normalButton.gameObject.GetOrAddComponent<ButtonPressAnimator>();

                    minusButton.gameObject.GetOrAddComponent<HoldButtonRepeater>().Configure(
                            () => mod.Item2.Toggle(ButtonState.Decrement),
                            () => mod.Item2.Toggle(ButtonState.Decrement, false));

                    plusButton.gameObject.GetOrAddComponent<HoldButtonRepeater>().Configure(
                            () => mod.Item2.Toggle(ButtonState.Increment),
                            () => mod.Item2.Toggle(ButtonState.Increment, false));

                    mod.Item2.AssociatedGUIButton = modButton;
                    modButton.SetActive(PluginManager.IsModVisible(mod.Item2));
                }
        }

        UpdateButtons();
    }

    public void UpdateButtons() {
        foreach ((string category, (Type, hamburburmod)[] buttons) in Buttons.Categories) {
            if (category == nameof(Main)) {
                foreach ((Type _, hamburburmod modComp) in buttons) {
                    if (modComp?.AssociatedGUIButton == null)
                        continue;

                    modComp.AssociatedGUIButton.GetComponentInChildren<TextMeshProUGUI>().text =
                            Buttons.GetDisplayName(modComp);
                    modComp.AssociatedGUIButton.SetActive(Buttons.IsMainCategoryVisible(modComp));
                }

                continue;
            }

            foreach ((Type _, hamburburmod modComp) in buttons) {
                if (modComp?.AssociatedGUIButton == null)
                    continue;

                bool isEnabledModsCategory = MenuHandler.Instance.Category == "Enabled Mods";
                bool isFavouriteModsCategory = MenuHandler.Instance.Category == Buttons.FavouriteModsCategory;

                if (!isEnabledModsCategory && !isFavouriteModsCategory) {
                    modComp.AssociatedGUIButton.SetActive(category == MenuHandler.Instance.Category &&
                                                          PluginManager.IsModVisible(modComp));

                    modComp.AssociatedGUIButton.transform.TakeChild(0).GetComponent<TextMeshProUGUI>().text =
                            Buttons.GetDisplayName(modComp);

                    modComp.AssociatedGUIButton.transform.TakeChild(1).GetComponent<TextMeshProUGUI>().text =
                            modComp.AssociatedAttribute.Description;

                    modComp.AssociatedGUIButton.transform.TakeChild(2, 0).gameObject
                           .SetActive(modComp.AssociatedAttribute.ButtonType != ButtonType.Incremental);

                    modComp.AssociatedGUIButton.transform.TakeChild(2, 1).gameObject
                           .SetActive(modComp.AssociatedAttribute.ButtonType == ButtonType.Incremental);

                    modComp.AssociatedGUIButton.transform.TakeChild(2, 0, 0).gameObject
                           .SetActive(modComp.AssociatedAttribute.ButtonType == ButtonType.Fixed);

                    modComp.AssociatedGUIButton.transform.TakeChild(2, 0, 1).gameObject
                           .SetActive(modComp.AssociatedAttribute.ButtonType != ButtonType.Fixed && !modComp.Enabled);

                    modComp.AssociatedGUIButton.transform.TakeChild(2, 0, 2).gameObject
                           .SetActive(modComp.AssociatedAttribute.ButtonType != ButtonType.Fixed && modComp.Enabled);
                }
                else {
                    bool showEnabledMod = PluginManager.IsModVisible(modComp) &&
                                          (isEnabledModsCategory
                                                   ? modComp.Enabled && modComp.AssociatedAttribute.ButtonType ==
                                                     ButtonType.Togglable
                                                   : modComp.IsFavourite && modComp.CanFavourite);

                    modComp.AssociatedGUIButton.SetActive(showEnabledMod);
                    modComp.AssociatedGUIButton.transform.TakeChild(0).GetComponent<TextMeshProUGUI>().text =
                            Buttons.GetDisplayName(modComp);

                    modComp.AssociatedGUIButton.transform.TakeChild(1).GetComponent<TextMeshProUGUI>().text =
                            modComp.AssociatedAttribute.Description;

                    modComp.AssociatedGUIButton.transform.TakeChild(2, 0).gameObject
                           .SetActive(modComp.AssociatedAttribute.ButtonType != ButtonType.Incremental);

                    modComp.AssociatedGUIButton.transform.TakeChild(2, 1).gameObject
                           .SetActive(modComp.AssociatedAttribute.ButtonType == ButtonType.Incremental);

                    modComp.AssociatedGUIButton.transform.TakeChild(2, 0, 0).gameObject
                           .SetActive(modComp.AssociatedAttribute.ButtonType == ButtonType.Fixed);

                    modComp.AssociatedGUIButton.transform.TakeChild(2, 0, 1).gameObject
                           .SetActive(modComp.AssociatedAttribute.ButtonType != ButtonType.Fixed && !modComp.Enabled);

                    modComp.AssociatedGUIButton.transform.TakeChild(2, 0, 2).gameObject
                           .SetActive(modComp.AssociatedAttribute.ButtonType != ButtonType.Fixed && modComp.Enabled);
                }
            }

            Menu.transform.TakeChild(2).gameObject.SetActive(MenuHandler.Instance.Category != nameof(Main));
            Menu.transform.TakeChild(3).gameObject.SetActive(MenuHandler.Instance.Category == nameof(Main));
        }
    }
}
