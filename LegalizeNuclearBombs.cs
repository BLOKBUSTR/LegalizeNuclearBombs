using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using REPOLib;
using REPOLib.Modules;
using UnityEngine;
using Object = UnityEngine.Object;

#pragma warning disable CS8618 // Resharper disable InconsistentNaming
namespace LegalizeNuclearBombs;

[BepInPlugin("BLOKBUSTR.LegalizeNuclearBombs", "LegalizeNuclearBombs", "3.2.0")]
[BepInDependency("REPOLib")]
public class LegalizeNuclearBombs : BaseUnityPlugin
{
    internal static LegalizeNuclearBombs Instance { get; private set; } = null!;
    internal new static ManualLogSource Logger => Instance._logger;
    private ManualLogSource _logger => base.Logger;
    internal Harmony? Harmony { get; set; }
    
    #region ConfigEntries
    
    // Nuke
    public enum HitSensitivity { Light, Medium, Heavy }
    public static ConfigEntry<HitSensitivity> configHitSensitivity;
    public static ConfigEntry<int> configMaxHitCount;
    public static ConfigEntry<float> configExplosionStrength;
    public static ConfigEntry<int> configPlayerDamage;
    public static ConfigEntry<int> configEnemyDamage;
    public static ConfigEntry<float> configCameraShakeStrength;
    
    // Explosion Delay
    public static ConfigEntry<float> configExplosionDelayTime;
    public static ConfigEntry<float> configExplosionDelayVolume;
    public static ConfigEntry<bool> configExplosionDelayParticles;
    public static ConfigEntry<bool> configExplosionDelayCameraGlitch;
    
    // Uranium Cloud
    public static ConfigEntry<bool> configSpawnUraniumCloud;
    public static ConfigEntry<float> configUraniumCloudSize;
    public static ConfigEntry<float> configUraniumCloudDuration;
    public static ConfigEntry<int> configUraniumPlayerDamage;
    public static ConfigEntry<float> configUraniumPlayerDamageRate;
    public static ConfigEntry<int> configUraniumEnemyDamage;
    public static ConfigEntry<float> configUraniumEnemyDamageRate;
    
    // Break Warning
    public static ConfigEntry<float> configWarningVolume;
    public static ConfigEntry<bool> configShowWarningVisual;
    public static ConfigEntry<float> configWarningCameraShakeStrength;
    
    // Items
    public static ConfigEntry<float> configFeatherDroneBatteryDrain;
    public static ConfigEntry<float> configIndestructibleDroneBatteryDrain;
    public static ConfigEntry<float> configRollDroneBatteryDrain;
    public static ConfigEntry<float> configZeroGravityDroneBatteryDrain;
    
    // Debug
    public static ConfigEntry<bool> configVerboseDebug;
    
    #endregion
    
    private void Awake()
    {
        Instance = this;
        
        gameObject.transform.parent = null;
        gameObject.hideFlags = HideFlags.HideAndDontSave;
        
        RegisterConfig();
        FixUraniumCloudAudioMixer();
        new Harmony(Info.Metadata.GUID).PatchAll();
        
        Logger.LogInfo($"{Info.Metadata.GUID} v{Info.Metadata.Version} has loaded!");
    }
    
    private void RegisterConfig()
    {
        // Nuke
        configHitSensitivity = Config.Bind("Nuke", "HitSensitivity", HitSensitivity.Medium,
            "The minimum impact strength that the nuke is sensitive to.");
        configMaxHitCount = Config.Bind("Nuke", "MaxHitCount", 3,
            new ConfigDescription("The number of hits the nuke can take until it explodes. Set to 0 to disable and make it explode only when it loses all value (this will disable the explosion delay).",
                new AcceptableValueRange<int>(0, 10)));
        configExplosionStrength = Config.Bind("Nuke", "ExplosionStrength", 5f,
            new ConfigDescription("The strength of the explosion.",
                new AcceptableValueRange<float>(1f, 15f)));
        configPlayerDamage = Config.Bind("Nuke", "PlayerDamage", 150,
            new ConfigDescription("The amount of damage dealt to players.",
                new AcceptableValueRange<int>(0, 1000)));
        configEnemyDamage = Config.Bind("Nuke", "EnemyDamage", 200,
            new ConfigDescription("The amount of damage dealt to enemies.",
                new AcceptableValueRange<int>(0, 1000)));
        configCameraShakeStrength = Config.Bind("Nuke", "CameraShakeStrength", 5f,
            new ConfigDescription("The intensity of the explosion camera shake.",
                new AcceptableValueRange<float>(0f, 10f)));
        
        // Explosion Delay
        configExplosionDelayTime = Config.Bind("Explosion Delay", "ExplosionDelayTime", 1f,
            // ReSharper disable once StringLiteralTypo
            new ConfigDescription("Time in seconds that the explosion will be delayed after the nuke has taken its last hit. Can be adjusted to match the length of a custom sound added with loaforcsSoundAPI, as long as it's under 10 seconds. Please do not change if using the default sound.",
                new AcceptableValueRange<float>(0f, 10f), "HideFromREPOConfig"));
        configExplosionDelayVolume = Config.Bind("Explosion Delay", "ExplosionDelayVolume", .75f,
            new ConfigDescription("The volume of the explosion delay sound.",
                new AcceptableValueRange<float>(0f, 1f)));
        configExplosionDelayParticles = Config.Bind("Explosion Delay", "ExplosionDelayParticles", true,
            "Whether to play particle effects during the explosion delay, unless Photosensitivity is enabled.");
        configExplosionDelayCameraGlitch = Config.Bind("Explosion Delay", "ExplosionDelayCameraGlitch", true,
            "Whether to play the camera glitch effect to players holding the nuke when its explosion delay begins, unless Photosensitivity is enabled.");
        
        // Uranium Cloud
        configSpawnUraniumCloud = Config.Bind("Uranium Cloud", "SpawnUraniumCloud", true,
            "Whether to spawn a uranium cloud upon explosion.");
        configUraniumCloudSize = Config.Bind("Uranium Cloud", "UraniumCloudSize", 20f,
            new ConfigDescription("The size of the uranium cloud, including its damage range. For reference, 15 is the size of one level module.",
                new AcceptableValueRange<float>(5f, 45f)));
        configUraniumCloudDuration = Config.Bind("Uranium Cloud", "UraniumCloudDuration", 15f,
            new ConfigDescription("The duration that the uranium cloud will linger for. The HurtCollider will disappear once the duration expires, but particles will remain for several seconds longer.",
                new AcceptableValueRange<float>(5f, 45f)));
        configUraniumPlayerDamage = Config.Bind("Uranium Cloud", "UraniumPlayerDamage", 5,
            new ConfigDescription("The amount of damage dealt to players who are inside the uranium cloud.",
                new AcceptableValueRange<int>(0, 25)));
        configUraniumPlayerDamageRate = Config.Bind("Uranium Cloud", "UraniumPlayerDamageRate", 1.5f,
            new ConfigDescription("The rate that the uranium cloud damages the player, in seconds.",
                new AcceptableValueRange<float>(.25f, 5f)));
        configUraniumEnemyDamage = Config.Bind("Uranium Cloud", "UraniumEnemyDamage", 5,
            new ConfigDescription("The amount of damage dealt to enemies that are inside the uranium cloud.",
                new AcceptableValueRange<int>(0, 25)));
        configUraniumEnemyDamageRate = Config.Bind("Uranium Cloud", "UraniumEnemyDamageRate", 2f,
            new ConfigDescription("The rate that the uranium cloud damages enemies, in seconds.",
                new AcceptableValueRange<float>(.25f, 5f)));
        
        // Break Warning
        configWarningVolume = Config.Bind("Break Warning", "WarningVolume", .35f,
            new ConfigDescription("The volume of the warning sound that plays when the nuke has one hit remaining. Set to 0 to disable the sound.",
                new AcceptableValueRange<float>(0f, 1f)));
        configShowWarningVisual = Config.Bind("Break Warning", "ShowWarningVisual", true,
            "Whether to momentarily show a red glow on the nuke when the break warning triggers.");
        configWarningCameraShakeStrength = Config.Bind("Break Warning", "WarningCameraShakeStrength", 1.5f,
            new ConfigDescription("The intensity of the warning camera shake.",
                new AcceptableValueRange<float>(0f, 3f)));
        
        // Items
        configFeatherDroneBatteryDrain = Config.Bind("Items", "FeatherDroneBatteryDrain", 2f,
            new ConfigDescription("The multiplier to accelerate the Feather Drone's battery drain when attached to the Nuke. Set to 1 for vanilla behavior.",
                new AcceptableValueRange<float>(1f, 15f)));
        configIndestructibleDroneBatteryDrain = Config.Bind("Items", "IndestructibleDroneBatteryDrain", 2f,
            new ConfigDescription("The multiplier to accelerate the Indestructible Drone's battery drain when attached to the Nuke. Set to 1 for vanilla behavior.",
                new AcceptableValueRange<float>(1f, 15f)));
        configRollDroneBatteryDrain = Config.Bind("Items", "RollDroneBatteryDrain", 2f,
            new ConfigDescription("The multiplier to accelerate the Roll Drone's battery drain when attached to the Nuke. Set to 1 for vanilla behavior.",
                new AcceptableValueRange<float>(1f, 15f)));
        configZeroGravityDroneBatteryDrain = Config.Bind("Items", "ZeroGravityDroneBatteryDrain", 2f,
            new ConfigDescription("The multiplier to accelerate the Zero Gravity Drone's battery drain when attached to the Nuke. Set to 1 for vanilla behavior.",
                new AcceptableValueRange<float>(1f, 15f)));
        
        // Debug
        configVerboseDebug = Config.Bind("Debug", "VerboseDebug", false,
            "Whether to enable verbose debug logging, such as timers.");
        
        // Thanks, LC Modding
        var orphanedConfigEntries = (Dictionary<ConfigDefinition, string>)Config.GetType().GetProperty(
            "OrphanedEntries", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Config, null);
        if (orphanedConfigEntries.Any())
        {
            var s = "Found and removed orphaned ConfigEntries:";
            foreach (var entry in orphanedConfigEntries) s += $"\n{entry.Key} > {entry.Value}";
            Logger.LogInfo(s);
            orphanedConfigEntries.Clear();
        }
        Config.Save();
    }
    
    private void FixUraniumCloudAudioMixer()
    {
        try
        {
            Logger.LogInfo("Loading AssetBundle...");
            var path = Path.Combine(Path.GetDirectoryName(Info.Location)!, "LegalizeNuclearBombs");
            BundleLoader.LoadBundle(path, assetBundle =>
            {
                foreach (var a in assetBundle.GetAllAssetNames()) Logger.LogDebug(a);
                
                var prefab = assetBundle.LoadAsset<GameObject>("Warhead Uranium Cloud");
                Logger.LogDebug($"{prefab}");
                if (prefab) Utilities.FixAudioMixerGroups(prefab);
                else Logger.LogError("Warhead Uranium Cloud prefab not found");
            }, true);
        }
        catch (Exception e)
        {
            Logger.LogError(
                "Failed to fix Audio Mixer Group on \"Warhead Uranium Cloud\" prefab with exception:\n" + e.Message);
        }
    }
    
    internal static void Debug(string message, Object? obj = null, bool verbose = false)
    {
        if (verbose && !configVerboseDebug.Value) return;
        Logger.LogDebug((bool)obj ? $"{obj} ({obj.GetInstanceID()}): {message}" : message);
    }
    
    // public static void Error(string message, Object? obj = null)
    // {
    //     Logger.LogError((bool)obj ? $"{obj} ({obj!.GetInstanceID()}): {message}" : message);
    // }
}
