using Harmony;
using Il2Cpp;
using MelonLoader;
using OG_Addon.WorldEditor;
using System;
using System.Collections;
using UnityEngine;
using static Il2CppInterop.Runtime.Il2CppType;

namespace OG_Addon
{
    public class Main : MelonMod
    {

        public override void OnLateInitializeMelon()
        {
            //UserIdent.IdentityPoolId = string.Empty;
            ConfigData.globalChatMessagePriceInGems = 1000;
            ConfigData.globalMessageExperienceLevelLimit = 10;
            //ConfigData.loungeWorldNameShort = "WORLD";
            //ConfigData.loungeWorldExtensions[0] = string.Empty;


            //AsynchronousClient.serverAddress = "brickssoftgamesserviceogps.online";
            //BuildHelper.productionEndpoint = "brickssoftgamesserviceogps.online";
            BuildHelper.developmentEndpoint = /*"devserver.brickssoftportalworldsgameogps.pw"*/"127.0.0.1";

            AsynchronousClient.serverAddress = "91.108.242.131";
            BuildHelper.productionEndpoint = "91.108.242.131";
#if DEBUG
            MelonLogger.Warning("This is DEBUG build of mod. You will be connected to localhost.");

            //---------  Uncomment for local server
            //AsynchronousClient.serverAddress = "127.0.0.1";
            //---------
#endif

        }

        public override void OnApplicationStart()
        {
            Patches.ResourcePatcher.LoadLocalResourcesCSV();
        }
        public override void OnUpdate()
        {
            ShortcutHandler.ScortcutUpdate();
        }

        public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
        {
            if (sceneName == SceneLoader.worldSceneName)
            {
                if (EditorLogic.IsRunning())
                {
                    EditorLogic.QuitEditor();
                }

                SellOMatDataExtensions.CleanupStaleData();
                AnimalDataExtensions.CleanupStaleData();
                Globals.WorldStorage = null!;
            }
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            if (sceneName == SceneLoader.worldSceneName)
            {
                Globals.WorldStorage = new StorageScripts.WorldStorage(Globals.worldController);
            }
        }

        public override void OnGUI()
        {
            if (EditorLogic.IsRunning() && EditorLogic.IsSelecting() && Input.GetMouseButton(0))
            {
                Rect rect = EditorLogic.GetSelectionScreenRect();
                UI.UI.DrawScreenRect(rect, new Color(0.8f, 0.8f, 1f, 0.25f));
                UI.UI.DrawScreenRectBorder(rect, 2, new Color(0.8f, 0.8f, 1f));
            }
        }
    }
}
