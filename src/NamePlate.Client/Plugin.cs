using System;
using System.IO;
using BepInEx;
using SPTushonka.Reflection.Il2Cpp;
using BepInEx.Unity.IL2CPP;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace NamePlate.Client;

[BepInPlugin("com.mybutthasarash.nameplate", "Name Plate", ModVersion.Value)]
// This mod before it was renamed (Edition Customizer / ChangeIcons): both copies would patch the same
// things, so BepInEx loads only one and says why
[BepInIncompatibility("com.mybutthasarash.editioncustomizer")]
// Loads after MoxoPixel's Menu Overhaul when that's installed, so its name label can be found
[BepInDependency("com.moxopixel.menuoverhaul", BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
        /// <summary>Set when the plugin could not start: its runner then does nothing.</summary>
        internal static bool Disabled;

        /// <summary>The loaded plugin, for its runner to call into.</summary>
        internal static Plugin Instance;

    public static ManualLogSource Logger;
    public static string Folder;
    public static IconConfig Settings;
    public static BepInEx.Configuration.ConfigEntry<bool> DeveloperConsolePopup;

    private string _configPath;
    private FileSystemWatcher _watcher;

    // Set from the watcher's thread, acted on in Update: Unity objects are main thread only
    private volatile bool _changed;
    private float _reloadAt;

    public override void Load()
    {
        Logger = Log;

            // IL2CPP: BasePlugin is not a MonoBehaviour, so Unity callbacks run on an injected component.
            Il2CppInjection.RegisterAll(typeof(Plugin).Assembly, Log);
            Instance = this;
            AddComponent<PluginRunner>();
        Folder = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
        _configPath = Path.Combine(Folder, "icons.json");
        DeveloperConsolePopup = Config.Bind("Developer icon", "Errors open the console", false,
            "EFT pops the console open on every error for profiles with the Developer icon. Off keeps the icon without that.");

        Settings = LoadConfig() ?? new IconConfig();
        RealPlayers.Load(Folder);
        Nemesis.Load(Folder);
        BotLooks.Configure(Settings.Bots);
        NamePlatePatch.EnableAll();
        MenuOverhaulCompat.TryPatch();

        // The editor saves icons.json and icons\*.png; pick those up without a restart
        _watcher = new FileSystemWatcher(Folder) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size };
        _watcher.Changed += OnFileChanged;
        _watcher.Created += OnFileChanged;
        _watcher.Renamed += OnFileChanged;
        _watcher.EnableRaisingEvents = true;
    }

    private IconConfig LoadConfig()
    {
        try
        {
            var config = File.Exists(_configPath) ? IconConfig.Load(_configPath) : new IconConfig();
            Logger.LogInfo($"Loaded {config.Icons.Count} icon entr{(config.Icons.Count == 1 ? "y" : "ies")} from {_configPath}");
            return config;
        }
        catch (Exception e)
        {
            // A typo in icons.json should leave the icons as they are, not stop the game
            Logger.LogError($"Couldn't read {_configPath}, changing nothing: {e.Message}");
            return null;
        }
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        // Our own dump writes to originals\; that isn't a change to apply
        var relative = e.FullPath.Substring(Folder.Length).TrimStart('\\', '/');
        if (relative.Equals("icons.json", StringComparison.OrdinalIgnoreCase)
            || relative.StartsWith("icons" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            _changed = true;
        }
    }

    internal void PluginUpdate()
    {
        SharedNamePlates.Tick();
        if (_changed)
        {
            // Wait for the burst of events one save makes to settle
            _changed = false;
            _reloadAt = Time.unscaledTime + 0.5f;
        }

        if (_reloadAt > 0 && Time.unscaledTime >= _reloadAt)
        {
            _reloadAt = 0;
            var config = LoadConfig();
            if (config != null)
            {
                Settings = config;
                BotLooks.Configure(config.Bots);
                IconTable.Reload();
                Logger.LogInfo("Reloaded icons.json. Reopen a screen to see the change.");
            }
        }
    }

    internal void PluginOnDestroy() => _watcher?.Dispose();
}

    /// <summary>Runs the plugin's Unity callbacks (BasePlugin itself is not a MonoBehaviour on IL2CPP).</summary>
    public class PluginRunner : UnityEngine.MonoBehaviour
    {
        public PluginRunner(System.IntPtr pointer) : base(pointer) { }

        private void Update()
        {
            if (Plugin.Disabled || Plugin.Instance == null) return;
            Plugin.Instance.PluginUpdate();
        }

        private void OnDestroy()
        {
            if (Plugin.Disabled || Plugin.Instance == null) return;
            Plugin.Instance.PluginOnDestroy();
        }
    }
