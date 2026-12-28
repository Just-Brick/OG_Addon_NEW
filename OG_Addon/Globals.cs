using Il2Cpp;
using OG_Addon.StorageScripts;
using System.Collections.Generic;
using UnityEngine;

namespace OG_Addon
{
    public class Globals
    {
        public const string ADDON_VERSION = "0.5.2";

        public static Player player { get => ControllerHelper.worldController?.player; }
        public static PlayerData playerData { get => StaticPlayer.playerData; }
        public static World world { get => ControllerHelper.worldController?.world; }
        public static WorldController worldController { get => ControllerHelper.worldController; }
        public static ChatUI chatUI { get => ControllerHelper.chatUI; }
        public static NotificationController notificationController { get => ControllerHelper.notificationController; }
        public static GameplayUI gameplayUI { get => ControllerHelper.gameplayUI; }
        public static RootUI rootUI { get => ControllerHelper.rootUI; }
        public static AudioManager audioManager { get => ControllerHelper.audioManager; }
        public static KukouriCamera kukouriCamera { get => ControllerHelper.kukouriCamera; }
        public static readonly System.Random pseudoRandom = new System.Random();


        public static Coroutines coroutines = new Coroutines();

        public static WorldStorage WorldStorage { get; set; }

        // Dicts
        public static Dictionary<string, AudioClip> cachedAudio = new Dictionary<string, AudioClip>();
        public static Dictionary<string, Sprite> cachedWebSprites = new Dictionary<string, Sprite>();

        // Lists
        public static List<string> msgHistory = new List<string>();


        public static readonly string discordInviteUrl = "https://discord.gg/ogps";
        public static readonly PlayerData.InventoryKey LockPart = new PlayerData.InventoryKey(World.BlockType.LockPart, PlayerData.InventoryItemType.Throwable); 
    }
}
