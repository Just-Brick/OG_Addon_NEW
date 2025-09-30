using HarmonyLib;
using Il2Cpp;
using Il2CppKernys.Bson;
using System;
using UnityEngine;
using UnityEngine.UI;
using OG_Addon.Extensions;
using System.Linq;
using System.Collections.Generic;

namespace OG_Addon.Patches
{
    class ServicePatches
    {

        [HarmonyPatch(typeof(WelcomeSceneLogic), "StartNewGameClicked")]
        private static class WelcomeSceneLogic_StartNewGameClicked
        {
            private static bool Prefix(WelcomeSceneLogic __instance)
            {
                //if (string.IsNullOrEmpty(UserIdent.CognitoID) || !UserIdent.CognitoID.StartsWith("#LOGIN"))
                //{
                //    UserIdent.CognitoID = "#FORCE_NEW";
                //}
                //UserIdent.SetCognitoIDAndMarkReady(UserIdent.CognitoID);
                //return true;

                if (!string.IsNullOrEmpty(UserIdent.CognitoID) || UserIdent.CognitoID.StartsWith("#LOGIN"))
                {
                    UserIdent.SetCognitoIDAndMarkReady(UserIdent.CognitoID);
                    return true;
                }

                BluePopupUI.SetPopupValue(PopupMode.JustAction, string.Empty, "Register via Discord", "The server register accounts through a discord bot. To create an account, DM OGPS Bot from our discord server and send <b>/account create</b>. Then login to account with given credentials.",
                    TextManager.GetLocalizedText("OKAY"), string.Empty, new Action(() =>
                    {
                        __instance.popup.HideMenu();
                        __instance.OpenURLClicked(Globals.discordInviteUrl);
                    }));
                __instance.popup.ShowMenu(true);
                return false;

            }
        }

        [HarmonyPatch(typeof(WelcomeSceneLogic), "LogInClicked")]
        private static class WelcomeSceneLogic_LogInClicked
        {
            private static bool Prefix(WelcomeSceneLogic __instance)
            {
                UserIdent.CognitoID = $"#LOGIN,{__instance.fieldUserName.text},{Cryptography.ComputeHash_MD5(__instance.fieldUserPassword.text)}";
                UserIdent.SetCognitoIDAndMarkReady(UserIdent.CognitoID);
                __instance.StartNewGameClicked();
                return false;
            }
        }

        [HarmonyPatch(typeof(MainMenuAccountPopup), "StartNameChange")]
        private static class MainMenuAccountPopup_StartNameChange
        {
            private static bool Prefix(MainMenuAccountPopup __instance)
            {
                if (__instance.fieldUserPassword.text == __instance.fieldUserPasswordAgain.text)
                {
                    __instance.ourMainMenuLogic.ShowLoading(TextManager.GetLocalizedText("SAVING_TO_SERVER"), false, string.Empty, true);
                    ControllerHelper.networkClient.actionMainMenuRenameSucceed = new Action<BSONObject>(__instance.RegisterUser);
                    OutgoingMessages.AddOneMessageToList(new BSONObject()
                    {
                        ["ID"] = "RenamePlayer",
                        ["UN"] = __instance.fieldUserName.text,
                        ["Pw"] = Cryptography.ComputeHash_MD5(__instance.fieldUserPassword.text)
                    });
                }
                return false;
            }
        }

        [HarmonyPatch(typeof(MainMenuAccountPopup), "RegisterUser")]
        private static class MainMenuAccountPopup_RegisterUser
        {
            private static bool Prefix(MainMenuAccountPopup __instance, BSONObject message)
            {
                ControllerHelper.networkClient.actionMainMenuRenameSucceed = null;
                if (message.ContainsKey(NetStrings.Success) && message[NetStrings.Success])
                {
                    __instance.ourMainMenuLogic.HideLoading();
                    //__instance.OnUserNameChanged(__instance.fieldUserName.text);
                    string name = __instance.fieldUserName.text;
                    StaticPlayer.playerName = name.ToUpper();
                    StaticPlayer.theRealPlayername = name;
                    var mainMenuPersonal = UnityEngine.Object.FindObjectOfType<MainMenuPersonal>();
                    if (mainMenuPersonal != null)
                    {
                        mainMenuPersonal.playerNameLabel.text = name;
                        mainMenuPersonal.playerNameLabel.color = mainMenuPersonal.colorPositive;
                        StaticPlayer.playerData.nameChangeCounter++;
                        if (mainMenuPersonal.buttonSelectName != null)
                        {
                            (mainMenuPersonal.buttonSelectName.GetComponent<Button>()).interactable = false;
                            mainMenuPersonal.GlowChangeNameButton(on: false);
                            (mainMenuPersonal.buttonSetEmail.GetComponent<Button>()).interactable = true;
                            mainMenuPersonal.GlowChangeEmailButton(on: false);
                        }
                        if (StaticPlayer.playerData != null && StaticPlayer.playerData.nameChangeCounter >= ConfigData.maxNameChangeCount)
                        {
                            mainMenuPersonal.changePasswordButton.gameObject.SetActive(true);
                        }
                    }
                    RectTransform component = __instance.fieldUserName.GetComponent<RectTransform>();
                    Vector2 rectPivot = MainMenuLogic.GetRectPivot(component, Pivot.RightMiddle);
                    __instance.helperBubbleUserName = __instance.ourMainMenuLogic.GetHelperBubble(TextManager.GetLocalizedText("PASSWORD_CHANGED_SUGGESSFULLY"), new Vector3(rectPivot.x + 5f, rectPivot.y));
                    __instance.HideMenu();
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UserIdent), "RegisterUser")]
        private static class UserIdent_RegisterUser
        {
            private static bool Prefix(string username, string password)
            {
                return false;
            }
        }

        [HarmonyPatch(typeof(UserIdent), nameof(UserIdent.ChangePassword))]
        private static class UserIdent_ChangePassword
        {
            private static bool Prefix(string username, string oldPassword, string newPassword)
            {
                OutgoingMessages.AddOneMessageToList(new BSONObject()
                {
                    ["ID"] = "ChangePassword",
                    ["val0"] = Cryptography.ComputeHash_MD5(oldPassword),
                    ["val1"] = Cryptography.ComputeHash_MD5(newPassword),
                });
                LoadingScreenController.ShowLoading("SAVING_TO_SERVER".Localize());
                return false;
            }
        }

        [HarmonyPatch(typeof(OutgoingMessages), nameof(OutgoingMessages.SendGetGameVersionMessage))]
        private static class OM_VChk
        {
            private static bool Prefix()
            {
                OutgoingMessages.AddOneMessageToList(new BSONObject()
                {
                    ["ID"] = "VChk",
                    ["OS"] = "MelonClient",
                    ["OSt"] = 3,
                    ["dui"] = SystemInfo.deviceUniqueIdentifier
                });
                return false;
            }
        }

        [HarmonyPatch(typeof(OutgoingMessages), nameof(OutgoingMessages.SendGetPlayerDataMessage), new Type[] { typeof(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStringArray) })]
        private static class OM_GPd
        {
            private static bool Prefix(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStringArray info)
            {
                if (!ResourcePatcher.csvResourcesRequested)
                {
                    ResourcePatcher.csvResourcesRequested = true;
                    BSONObject message = new BSONObject()
                    {
                        ["ID"] = "GPd",
                        ["CoID"] = info[0],
                        ["Tk"] = info[1],
                        ["cgy"] = 877
                    };
                    message[NetStrings.VersionNumberKey] = ResourcePatcher.csvResourcesVersion ?? string.Empty;
                    OutgoingMessages.AddOneMessageToList(message);
                    return false;
                }
                return true;
            }
        }

        //[HarmonyPatch(typeof(ShopNode), nameof(ShopNode.AddChild), new Type[] { typeof(ShopNode) })]
        //private static class ShopNode_AddChild
        //{
        //    private static void Prefix(ref ShopNode child)
        //    {
        //        if (child.GetIAPID() != iapId.Error)
        //        {
        //            //MelonLoader.MelonLogger.Msg($"New Child [id: {child.GetProductID()}, price: {child.price}, lprice: {child.GetLocalizedPrice()}]");
        //            //Console.WriteLine(TextManager.GetIAPTitle(child.GetProductID()));
        //            //Console.WriteLine(TextManager.GetIAPDescription(child.GetProductID()));
        //            child.name = TextManager.GetIAPTitle(child.GetProductID());
        //            child.description = TextManager.GetIAPDescription(child.GetProductID());
        //        }
        //    }
        //}

        [HarmonyPatch(typeof(MainMenuShopLogic), nameof(MainMenuShopLogic.BuyVIPPack))]
        private static class MainMenuShopLogic_BuyVIPPack
        {
            private static bool Prefix(MainMenuShopLogic __instance)
            {
                PatchedUtils.EmulateSteamInAppPurchase(__instance);
                return false;
            }
        }

        [HarmonyPatch(typeof(MainMenuShopLogic), nameof(MainMenuShopLogic.BuyShopIAPItem))]
        private static class MainMenuShopLogic_BuyShopIAPItem
        {
            private static bool Prefix(MainMenuShopLogic __instance)
            {
                PatchedUtils.EmulateSteamInAppPurchase(__instance);
                return false;
            }
        }

        [HarmonyPatch(typeof(MainMenuShopLogic), nameof(MainMenuShopLogic.BuyLimitedPack))]
        private static class MainMenuShopLogic_BuyLimitedPack
        {
            private static bool Prefix(MainMenuShopLogic __instance)
            {
                PatchedUtils.EmulateSteamInAppPurchase(__instance);
                return false;
            }
        }

        [HarmonyPatch(typeof(MainMenuShopLogic), nameof(MainMenuShopLogic.ShowBuyVIP))]
        private static class MainMenuShopLogic_ShowBuyVIP
        {
            private static void Postfix(ShopNode shopNode)
            {
                var buyItempackUI = UnityEngine.Object.FindObjectOfType<BuyItempackUI>();
                if (buyItempackUI != null)
                {
                    buyItempackUI.buyButtonText.text = PatchedUtils.ParseCents(shopNode.localizedPrice);
                    buyItempackUI.bytecoinIcon.sprite = ControllerHelper.genericStorage.GetSpriteForUI(Globals.LockPart, BlockDirection.None);
                    buyItempackUI.bytecoinIcon.gameObject.SetActive(true);

                    RectTransform rectTransform = buyItempackUI.bytecoinIcon.rectTransform;
                    Vector2 savedSize = rectTransform.sizeDelta;

                    rectTransform.sizeDelta = savedSize;
                    rectTransform.localScale = new Vector3(2.3f, 2.3f, 1f);
                }
            }
        }

        [HarmonyPatch(typeof(MainMenuShopLogic), nameof(MainMenuShopLogic.ShowItemPackBuyWindow))]
        private static class MainMenuShopLogic_ShowItemPackBuyWindow
        {
            private static void Postfix(ShopNode shopNode)
            {
                if (!shopNode.isIAP()) return;
                var buyItempackUI = UnityEngine.Object.FindObjectOfType<BuyItempackUI>();
                if (buyItempackUI != null)
                {
                    buyItempackUI.buyButtonText.text = PatchedUtils.ParseCents(shopNode.localizedPrice);
                    buyItempackUI.bytecoinIcon.sprite = ControllerHelper.genericStorage.GetSpriteForUI(Globals.LockPart, BlockDirection.None);
                    buyItempackUI.bytecoinIcon.gameObject.SetActive(true);

                    RectTransform rectTransform = buyItempackUI.bytecoinIcon.rectTransform;
                    Vector2 savedSize = rectTransform.sizeDelta;

                    rectTransform.sizeDelta = savedSize;
                    rectTransform.localScale = new Vector3(2.3f, 2.3f, 1f);
                }
            }
        }

        [HarmonyPatch(typeof(MainMenuShopLogic.BytecoinStoreButtonItem), nameof(MainMenuShopLogic.BytecoinStoreButtonItem.ShowConfirmPurchase))]
        private static class BytecoinStoreButtonItem_ShowConfirmPurchase
        {
            private static void Postfix(ItemPacks.ByteCoinShopItem item)
            {
                var buyItempackUI = UnityEngine.Object.FindObjectOfType<BuyItempackUI>();
                buyItempackUI.bytecoinIcon.sprite = ControllerHelper.uiSpriteStorage.GetStoreImages(UISpriteStorage.StoreSprites.ByteCoins).sprite;
                RectTransform rectTransform = buyItempackUI.bytecoinIcon.rectTransform;
                Vector2 savedSize = rectTransform.sizeDelta; 
                rectTransform.sizeDelta = savedSize;
                rectTransform.localScale = new Vector3(1.5f, 1.5f, 1f);
            }
        }

        [HarmonyPatch(typeof(MainMenuShopButtonScript), nameof(MainMenuShopButtonScript.Init))]
        private static class MainMenuShopButtonScript_Init
        {
            private static void Postfix(MainMenuShopButtonScript __instance, ShopNode node)
            {
                if (node.IsByteCoins())
                {
                    var image = __instance.priceDiamondIcon.GetComponent<Image>();
                    image.sprite = ControllerHelper.uiSpriteStorage.GetStoreImages(UISpriteStorage.StoreSprites.Gem).sprite;
                    RectTransform rectTransform = image.GetComponent<RectTransform>();
                    Vector2 savedSize = rectTransform.sizeDelta;
                    rectTransform.sizeDelta = savedSize;
                    rectTransform.localScale = new Vector3(5f, 5f, 1f);
                }
                else if (node.isIAP() && !node.IsByteCoins() && !node.IsAd())
                {
                    __instance.textmeshLabelPrice.text = PatchedUtils.ParseCents(node.localizedPrice);
                    __instance.textmeshLabelPrice.alignment = Il2CppTMPro.TextAlignmentOptions.Right;
                    __instance.priceDiamondIcon.gameObject.SetActive(true);

                    var image = __instance.priceDiamondIcon.GetComponent<Image>();
                    RectTransform rectTransform = image.GetComponent<RectTransform>();
                    Vector2 savedSize = rectTransform.sizeDelta;

                    image.sprite = ControllerHelper.genericStorage.GetSpriteForUI(Globals.LockPart, BlockDirection.None);
                    rectTransform.sizeDelta = savedSize;
                    rectTransform.localScale = new Vector3(1.2f, 1.2f, 1f);
                }
            }
        }
        
        [HarmonyPatch(typeof(UserIdent), nameof(UserIdent.ConnectCognito))]
        private static class UserIdent_ConnectCognito
        {
            private static bool Prefix()
            {
                UserIdent.LogOut();
                return false;
            }
        }



        //[HarmonyPatch(typeof(SteamGameManager), nameof(SteamGameManager.StartIapPurchase))]
        //private static class SteamGameManager_EmulateIAP
        //{
        //    private static bool Prefix(int itemId, int description)
        //    {
        //        //PopupUI.SetPopupValue(PopupMode.ActionAndClose, $"Buy {description}", $"Do you want to purchase this item?", TextManager.GetLocalizedText("BUTTON_ACCEPT"), TextManager.GetLocalizedText("BUTTON_CANCEL"), new Action(() =>
        //        //{
        //        //    OutgoingMessages.AddIfDoesNotContain(new BSONObject()
        //        //    {
        //        //        ["ID"] = "SteamInAppRequest",
        //        //        ["SteamIapID"] = itemId
        //        //    });
        //        //}));
                
        //        return false;
        //    }
        //}
    }
}