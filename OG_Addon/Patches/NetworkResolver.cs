using HarmonyLib;
using Il2Cpp;
using Il2CppBasicTypes;
using Il2CppKernys.Bson;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using OG_Addon.Extensions;
using static MelonLoader.MelonLogger;
using static OG_Addon.Globals;
using static Il2CppInterop.Runtime.Il2CppType;

namespace OG_Addon.Patches
{
    class NetworkResolver
    {
        internal static bool lagSwitch;
        private const string UnknownKey = "U";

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


        //[HarmonyPatch(typeof(BSONObject), "get_Item")]
        //public static class BSONObjectKeySniffer
        //{
        //    [HarmonyPrefix]
        //    public static void LogGetKey(string key)
        //    {
        //        if (Main.DEBUG_keysniffer && !_ignoredKeysPattern.IsMatch(key))
        //        {
        //            Msg($"[GET] Key: {key}");
        //        }
        //    }
        //}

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
                                handleThisPacket = false;
                            }
                            break;

                        case "AudioStream":
                            {
                                if (packet.ContainsKey("url") && packet.ContainsKey("audioType") && packet["url"].stringValue.Contains("/"))
                                {
                                    ResolveAudioStream(packet.Cast<BSONObject>());
                                }
                                handleThisPacket = false;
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
                                handleThisPacket = false;
                            }
                            break;

                        case "SlowLoginFail":
                            {
                                if (packet.ContainsKey("CredentialType") && packet.ContainsKey("ER"))
                                {
                                    ResolveSlowLoginFail(packet["CredentialType"].int32Value, packet["ER"].stringValue);
                                }
                                handleThisPacket = false;
                            }
                            break;

                        case "CognitoIdUpdate":
                            {
                                if (packet.ContainsKey("Cogn"))
                                    UserIdent.SetCognitoIDAndMarkReady(packet["Cogn"].stringValue);
                                handleThisPacket = false;
                            }
                            break;

                        case "ChallengeC":
                            ResolveChallengeNotification(packet);
                            handleThisPacket = false;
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

                        case "DCusN":
                            ResolveCustomNotification(packet.Cast<BSONObject>());
                            handleThisPacket = false;
                            break;

                        case "ReqInput":
                            ResolveInputRequest(packet);
                            handleThisPacket = false;
                            break;

                        case "ReqConfirmation":
                            ResolveConfirmationRequest(packet);
                            handleThisPacket = false;
                            break;

                        case "ChangePassword":
                            ResolveChangePassword(packet);
                            handleThisPacket = false;
                            break;

                        default:
                            continue;
                    }
                    //Custom Packet handled
                    if (!handleThisPacket)
                    {
                        packet["ID"] = UnknownKey;
                    }
                }
                return true;
            }
        }

        private static void ResolveAudioStream(BSONObject b)
        {
            string url = b["url"].stringValue;
            AudioType audioType = (AudioType)b["audioType"].int32Value;
            float volume = b.ContainsKey("volume") ? (float)b["volume"].doubleValue : 1f; // volume modifier
            if (cachedAudio.ContainsKey(url))
            {
                ControllerHelper.audioManager.PlayAudio(cachedAudio[url], volume, 1, 0, -1, AudioManager.AudioMixerType.SFX, ConfigData.sfxVolume, Fake3DAudioDistance.Long);
            }
            else
            {
                MelonLoader.MelonCoroutines.Start(coroutines.DownloadAndPlayAudio(url, audioType));
            }
        }

        private static void ResolveSlowLoginFail(int credentialType, string error)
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

        private static void ResolvePlayerLeft(BSONValue bson)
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

        private static void ResolveChallengeNotification(BSONValue bson)
        {
            if (ControllerHelper.networkClient.playerConnectionStatus == PlayerConnectionStatus.InRoom)
            {
                try
                {
                    var rarity = (ItemRollValuation)bson["r"].int32Value;
                    var reward = (RewardType)bson["rt"].int32Value;
                    UI.UI.ShowChallengeCompleteNotification(false, bson["m0"], bson["m1"], rarity, reward);
                }
                catch (Exception e)
                {
                    Error(e.ToString());
                }
            }
        }

        private static void ResolveCustomNotification(BSONObject bson)
        {
            if (ControllerHelper.networkClient.playerConnectionStatus == PlayerConnectionStatus.InRoom)
            {
                if (bson.ContainsKey(NetStrings.message))
                {
                    Vector2i mp = Vector2i.DoesValidate(bson) ? new Vector2i(bson) : player.currentPlayerMapPoint;
                    UI.UI.DoCustomNotification(bson[NetStrings.message].stringValue, mp);
                }
            }
        }

        private static void ResolveInputRequest(BSONValue bson)
        {
            if (!bson.ContainsKey(NetStrings.VersionNumberKey)) return;
            string guid = bson[NetStrings.VersionNumberKey];
            if (ControllerHelper.networkClient.playerConnectionStatus == PlayerConnectionStatus.InRoom)
            {
                if (bson.ContainsKey("title") && bson.ContainsKey("body"))
                {
                    string title = bson["title"].stringValue;
                    string body = bson["body"].stringValue;
                    string initialValue = bson.ContainsKey("msg") ? bson["msg"].stringValue : "";
                    string note = bson.ContainsKey("body2") ? bson["body2"].stringValue : "";
                    bool confirmOnly = bson.ContainsKey("c") ? bson["c"].boolValue : false;
                    SimpleInputUI.SetSimpleInputUIValues(title, body, initialValue, new Action<string>((string text) =>
                    {
                        OutgoingMessages.AddOneMessageToList(new BSONObject()
                        {
                            ["ID"] = "ReqInput",
                            [NetStrings.VersionNumberKey] = guid,
                            ["msg"] = UnityEngine.Object.FindObjectOfType<SimpleInputUI>().inputField.text
                        });
                    }), TextManager.GetLocalizedText("OK"), TextManager.GetLocalizedText("CANCEL"), note, confirmOnly);
                    rootUI.OnOrOffMenu(Of<SimpleInputUI>());
                }
            }
        }

        private static void ResolveConfirmationRequest(BSONValue bson)
        {
            if (!bson.ContainsKey(NetStrings.VersionNumberKey)) return;
            string guid = bson[NetStrings.VersionNumberKey];
            if (ControllerHelper.networkClient.playerConnectionStatus == PlayerConnectionStatus.InRoom)
            {
                if (bson.ContainsKey("title") && bson.ContainsKey("body"))
                {
                    string title = bson["title"].stringValue;
                    string body = bson["body"].stringValue;
                    PopupUI.SetPopupValue(PopupMode.ActionAndClose, title, body, TextManager.GetLocalizedText("OK"), TextManager.GetLocalizedText("CANCEL"),
                        new Action(() =>
                        {
                            OutgoingMessages.AddOneMessageToList(new BSONObject()
                            {
                                ["ID"] = "ReqConfirmation",
                                [NetStrings.VersionNumberKey] = guid,
                                ["BewF"] = true
                            });
                        }),
                        new Action(() =>
                        {
                            OutgoingMessages.AddOneMessageToList(new BSONObject()
                            {
                                ["ID"] = "ReqConfirmation",
                                [NetStrings.VersionNumberKey] = guid,
                                ["BewF"] = false
                            });
                        }));
                    rootUI.OnOrOffMenu(Of<PopupUI>());
                }
            }
        }

        private static void ResolveChangePassword(BSONValue bson)
        {
            bool success = bson.ContainsKey(NetStrings.Success) && bson[NetStrings.Success].boolValue;
            LoadingScreenController.HideLoading();
            var mainMenuLogic = UnityEngine.Object.FindObjectOfType<MainMenuLogic>();
            mainMenuLogic.ShowGeneralMessage("", "PASSWORD_CHANGE".Localize(), success ? "PASSWORD_CHANGED_SUGGESSFULLY".Localize() : "WRONG_OLD_PASSWORD".Localize(), null);

        }
    }
}
