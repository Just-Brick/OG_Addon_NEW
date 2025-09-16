using HarmonyLib;
using Il2Cpp;
using Il2CppKernys.Bson;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using static MelonLoader.MelonLogger;
using static OG_Addon.Globals;

namespace OG_Addon.Patches
{
    class NetworkResolver
    {
        internal static bool lagSwitch;

        private static readonly Regex _ignoredKeysPattern = new Regex(
        @"^(mc|m\d+|p|mP|mp|ST|ID|trapFrequencyType)$",
        RegexOptions.Compiled
    );

        [HarmonyPatch(typeof(NetworkClient), nameof(NetworkClient.Update))]
        private static class NC_Update
        {
            private static bool Prefix()
            {
                return !lagSwitch;
            }
        }


        [HarmonyPatch(typeof(BSONObject), "get_Item")]
        public static class BSONObjectKeySniffer
        {
            [HarmonyPrefix]
            public static void LogGetKey(string key)
            {
                if (Main.DEBUG_keysniffer && !_ignoredKeysPattern.IsMatch(key))
                {
                    Msg($"[GET] Key: {key}");
                }
            }
        }

        [HarmonyPatch(typeof(NetworkClient), "HandleMessages", new System.Type[] { typeof(BSONObject) })]
        public static class ClientPacketRecieved
        {
            public static bool Prefix(ref BSONObject messages)
            {



                for (int i = 0; i < messages["mc"].int32Value; i++)
                {
                    BSONValue packet = messages["m" + i];
                    var p = packet["ID"].stringValue;
                    bool handleThisPacket = true;

                    switch (p)
                    {
                        case "PlaySFX":
                            {
                                if (packet.ContainsKey("soundType"))
                                {
                                    float distance = packet.ContainsKey("distance") ? (float)packet["distance"].doubleValue : 0;
                                    ControllerHelper.audioManager.PlaySFX((AudioManager.SoundType)packet["soundType"].int32Value, distance);
                                }
                            }
                            break;

                        case "AudioStream":
                            {
                                if (packet.ContainsKey("url") && packet.ContainsKey("audioType") && packet["url"].stringValue.Contains("/"))
                                {
                                    ResolveAudioStream(packet.Cast<BSONObject>());
                                }
                            }
                            break;

                        case "RollbackSetPos":
                            {
                                if (player != null && packet.ContainsKey("x") && packet.ContainsKey("y"))
                                {
                                    player.myTransform.position = new Vector3((float)packet["x"].doubleValue, (float)packet["y"].doubleValue) + player.warpPositionFix;
                                    player.justWarped = true;
                                    if (packet.ContainsKey("ic") && packet["ic"].boolValue)
                                        player.SetVelocity(new Vector3(player.velocity.x * -1, player.velocity.y * -1));
                                    ControllerHelper.audioManager.PlaySFX(AudioManager.SoundType.PlayerJump, (World.BlockMaterialClass)pseudoRandom.Next(0, 4));
                                }
                            }
                            break;

                        case "SlowLoginFail":
                            {
                                if (packet.ContainsKey("CredentialType") && packet.ContainsKey("ER"))
                                {
                                    ResolveSlowLoginFail(packet["CredentialType"].int32Value, packet["ER"].stringValue);
                                }
                            }
                            break;

                        case "CognitoIdUpdate":
                            {
                                if (packet.ContainsKey("Cogn"))
                                    UserIdent.SetCognitoIDAndMarkReady(packet["Cogn"].stringValue);
                            }
                            break;

                        case "DebugChallenge":
                            {
                                try
                                {
                                    UI.ShowAchieventmentUnlockedNotification(false, packet[NetStrings.message]);
                                }
                                catch (Exception e)
                                {
                                    Error(e.ToString());
                                }
                            }
                            break;

                        case "PL":
                            {
                                if (packet.ContainsKey("Idx") && packet.ContainsKey("RUN"))
                                {
                                    if (player != null)
                                    {
                                        ResolvePlayerLeft(packet);
                                        handleThisPacket = false;
                                    }
                                }
                            }
                            break;

                        case "CsvDownload":
                            return !ResourcePatcher.ResolveDownloadCSV(packet);

                        default:
                            continue;
                    }
                    //Custom Packet handled
                    if (!handleThisPacket)
                    {
                        messages.Keys.Remove("m" + i.ToString());
                        i--;
                    }
                }
                return true;
            }
        }

        private static void ResolveAudioStream(BSONObject b)
        {
            string url = b["url"].stringValue;
            AudioType audioType = (AudioType)b["audioType"].int32Value;
            if (cachedAudio.ContainsKey(url))
            {
                ControllerHelper.audioManager.PlayAudio(cachedAudio[url], ControllerHelper.audioManager.musicVolume, 1, 0, -1, AudioManager.AudioMixerType.SFX, 100, Fake3DAudioDistance.Long);
            }
            else
            {
                MelonLoader.MelonCoroutines.Start(coroutines.DownloadAndPlayAudio(url, audioType));
            }
        }

        public static void ResolveSlowLoginFail(int credentialType, string error)
        {
            bool customError = !Enum.GetNames(typeof(NameValidity)).Contains(error);
            NameValidity vResult = NameValidity.Ok;
            Enum.TryParse(error, out vResult);

            var gameObject = UnityEngine.Object.FindObjectOfType<TitleScreenLogic>();

            if (gameObject != null)
            {
                if (!customError)
                {
                    if (credentialType < 1)
                        error = PlayerNameChecker.GetErrorMessage(vResult);
                    else
                        error = PasswordChecker.GetErrorMessage(vResult);
                }

                if (!gameObject.isConnectionRetryVisible)
                {
                    error = TextManager.GetLocalizedText(error);
                    gameObject.isConnectionRetryVisible = true;
                    gameObject.retryPopup.transform.localPosition = Vector3.zero;
                    PopupUI.SetPopupValue(PopupMode.OkAndCancel, TextManager.GetLocalizedText("LOGIN_ERROR"), error, TextManager.GetLocalizedText("RETRY"), TextManager.GetLocalizedText("LOGOUT"),
                        new Action(() =>
                        {
                            gameObject.RetryConnection();
                            var instance = LoadingScreenController.GetInstance();
                            if (instance != null)
                            {
                                var popup = instance.transform.FindChild("PopupScalerParent");
                                if (popup != null)
                                    UnityEngine.Object.Destroy(popup.gameObject);
                            }
                        }),
                        new Action(() =>
                        {
                            gameObject.retryPopup.HideMenu(true); gameObject.isConnectionRetryVisible = false; LoadingScreenController.HideLoading(); UserIdent.LogOut(); SceneLoader.GoToWelcomeScene();
                            var instance = LoadingScreenController.GetInstance();
                            if (instance != null)
                            {
                                var popup = instance.transform.FindChild("PopupScalerParent");
                                if (popup != null)
                                    UnityEngine.Object.Destroy(popup.gameObject);
                            }
                        }));
                    gameObject.retryPopup.ShowMenu(true);
                }
            }
        }

        public static void ResolvePlayerLeft(BSONValue bson)
        {
            int idx = bson["Idx"];
            string otherPlayerId = bson["U"];
            //string username = bson["UN"];
            string username2 = bson["RUN"];

            string message;
            string ending;
            TextManager.LanguageSelection lang = (TextManager.LanguageSelection)ConfigData.languageSelection;
            switch (lang)
            {
                case TextManager.LanguageSelection.Finnish:
                    ending = string.Format(" {0} toimesta", username2);
                    break;
                case TextManager.LanguageSelection.Polish:
                    ending = string.Format(" przez {0}", username2);
                    break;
                case TextManager.LanguageSelection.Swedish:
                    ending = string.Format(" av {0}", username2);
                    break;
                case TextManager.LanguageSelection.Spanish:
                    ending = string.Format(" por {0}", username2);
                    break;
                default:
                    ending = " by " + username2;
                    break;
            }
            switch (idx)
            {
                case 0:
                    message = TextManager.GetLocalizedText("WAS_KICKED_WORLD") + ending;
                    break;
                case 1:
                    message = TextManager.GetLocalizedText("WAS_BANNED_WORLD") + ending;
                    break;
                case 2:
                    message = TextManager.GetLocalizedText("WAS_BANNED_GAME") + ending;
                    break;
                default:
                    {
                        message = TextUtilities.randomPlayerLeftTextForUnknownReasons[Globals.pseudoRandom.Next(0, TextUtilities.randomPlayerLeftTextForUnknownReasons.Count)];
                    };
                    break;
            }


            TradeUIUtility.PlayerCancelledTrade(otherPlayerId);
            //CardGameUI.PlayerCancelledGame(MultiplayerMinigameUtility.MultiplayerMinigameExitReason.LocalPlayerLeft, otherPlayerId);
            var otherPlayers = NetworkPlayers.otherPlayers;
            for (int i = 0; i < otherPlayers.Count; i++)
            {
                if (otherPlayers[i].clientId.Equals(otherPlayerId))
                {
                    if (ConfigData.IsBlockPortal(otherPlayers[i].playerScript.currentPlayerPositionBlockType))
                    {
                        otherPlayers[i].gameObject.transform.position = ControllerHelper.worldController.ConvertMapPointToWorldPoint(otherPlayers[i].playerScript.currentPlayerMapPoint) - new Vector3(0f, ConfigData.tileSizeY * 0.5f, 0f);
                        ControllerHelper.teleportController.ActivateOut(otherPlayers[i].gameObject, otherPlayers[i].playerScript.currentPlayerPositionBlockType);
                    }
                    else if (ConfigData.IsAnyDoor(otherPlayers[i].playerScript.currentPlayerPositionBlockType))
                    {
                        ControllerHelper.worldController.CheckDoorAnimationDeactivate(otherPlayers[i].playerScript.currentPlayerMapPoint, isLocalPlayer: false, otherPlayers[i].playerScript.myPlayerData);
                    }
                    if (ConfigData.usePlayerPool)
                    {
                        ControllerHelper.playerPool.StoreRemotePlayerGameObject(otherPlayers[i].gameObject);
                    }
                    else
                    {
                        UnityEngine.Object.Destroy(otherPlayers[i].gameObject);
                    }
                    message = string.Format(message, otherPlayers[i].name);
                    ChatUI.SendLogMessage(message);
                    otherPlayers.Remove(otherPlayers[i--]);
                    break;
                }
            }
        }
    }
}
