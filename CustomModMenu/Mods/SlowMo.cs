using hamburbur.Mod_Backend;
using hamburbur.Mods.Categories;
using hamburbur.Plugins;
using hamburbur.Tools;
using UnityEngine;

namespace CustomModMenu.Mods;

[HamburburPluginMod(nameof(Movement))]
[hamburburmod("Slow Motion", "Slows movement speed to half the normal", ButtonType.Togglable, AccessSetting.Public, EnabledType.Disabled, 0)]
public class SlowMo : hamburburmod
{
    protected override void OnEnable() => RigUtils.EnableLowGravity();

    protected override void OnDisable() => RigUtils.DisableLowGravity();
}