using HarmonyLib;
using Il2Cpp;
using Il2CppBasicTypes;
using Il2CppKernys.Bson;
using System;
using UnityEngine;
using static Il2Cpp.UISpriteStorage;

namespace OG_Addon.Patches
{
    class GameplayPatches
    {
        [HarmonyPatch(typeof(ChatUI), "SendPrivateMessage", new Type[] { typeof(string), typeof(string) })]
        private static class ChatUI_PM
        {
            private static void Postfix(string playerId, string msg)
            {
                if ((Globals.msgHistory.Count > 0 && Globals.msgHistory[0] != msg) || Globals.msgHistory.Count == 0)
                {
                    Globals.msgHistory.Remove(msg);
                    Globals.msgHistory.Insert(0, msg);
                }
                if (Globals.msgHistory.Count > 20)
                {
                    Globals.msgHistory.RemoveAt(20);
                }
            }
        }

        [HarmonyPatch(typeof(OutgoingMessages), "SubmitGlobalChatMessage", new Type[] { typeof(ChatMessage) })]
        internal static class OM_SubmitGlobalMessage
        {
            private static void Prefix(ChatMessage message)
            {
                if ((Globals.msgHistory.Count > 0 && Globals.msgHistory[0] != message.message) || Globals.msgHistory.Count == 0)
                {
                    Globals.msgHistory.Remove(message.message);
                    Globals.msgHistory.Insert(0, message.message);
                }
                if (Globals.msgHistory.Count > 20)
                {
                    Globals.msgHistory.RemoveAt(20);
                }
            }
        }

        [HarmonyPatch(typeof(ChatUI), "NewMessage", new Type[] { typeof(ChatMessage) })]
        private class ChatUI_NewMessage
        {
            private static void Prefix(ref ChatMessage msg)
            {
                if (!StaticPlayer.playerData?.IsPlayerCurrentlyModOrAdmin() ?? true) return;
                if (msg.channel.Length > 0 && msg.channel[0] != '#' && (msg.channelType == 1 || msg.channelType == 2 || msg.channelType == 3) && !msg.message.Contains("(" + msg.channel + ")") && msg.nick != StaticPlayer.theRealPlayername)
                {
                    msg.message = msg.message + " (" + msg.channel + ")";
                }
            }
        }

        [HarmonyPatch(typeof(ChatUI), "Submit")]
        private static class CommandHandler
        {
            private static void Prefix(ref string text)
            {
                if (text != "" && ((Globals.msgHistory.Count > 0 && Globals.msgHistory[0] != text) || Globals.msgHistory.Count == 0))
                {
                    Globals.msgHistory.Remove(text);
                    Globals.msgHistory.Insert(0, text);
                }
                if (Globals.msgHistory.Count > 20)
                {
                    Globals.msgHistory.RemoveAt(20);
                }
            }
        }

        [HarmonyPatch(typeof(AuctionHouseUI), "HandleSpecificItemListLoaded")]
        private static class AuctionHouseUI_ItemListLoaded
        {
            private static void Postfix(bool success, AuctionItemData[] items, int totalPages = -1)
            {
                AuctionHouseUI instance = AuctionHouseUI.GetInstance();
                if (!success || instance == null || items == null)
                {
                    return;
                }
                for (int i = 0; i < instance.slots.Count; i++)
                {
                    AuctionHouseMainViewSlot viewSlot = instance.slots[i];
                    AuctionItemData item = viewSlot.GetItem();
                    PickUpResult val2 = Globals.playerData.CanPlayerPick(new CollectableData(item.ik.blockType, item.amount, item.ik.itemType, item.dataClass), true);
                    viewSlot.mainButton.image.sprite = ControllerHelper.uiSpriteStorage.GetGenericButtonSprite((ButtonSprites)17);
                    viewSlot.mainLabel.text = TextManager.GetBlockTypeOrSeedName(item.ik); // reset it back, because PWE use same slotview instances even if you change item listing
                    //viewSlot.mainButton.enabled = false;
                    if (Globals.playerData.CanPlayerAffordByteCoinPrice(item.price))
                    {
                        PickUpResult val3 = val2;
                        PickUpResult val4 = val3;
                        switch ((int)val4)
                        {
                            case 0:
                                viewSlot.mainButtonLabel.text = Globals.notificationController.GetNotificationText(NotificationController.NotificationType.StackFull);
                                continue;
                            case 2:
                                viewSlot.mainButtonLabel.text = Globals.notificationController.GetNotificationText(NotificationController.NotificationType.StackFull);
                                continue;
                            case 1:
                                viewSlot.mainButtonLabel.text = Globals.notificationController.GetNotificationText(NotificationController.NotificationType.InventoryFull);
                                continue;
                        }
                        viewSlot.mainButton.image.sprite = ControllerHelper.uiSpriteStorage.GetGenericButtonSprite((ButtonSprites)13);
                        //viewSlot.mainButton.enabled = true;
                        viewSlot.mainButtonLabel.text = TextManager.GetLocalizedText("BUY");
                    }
                    string sellerId = item.sellerID; // THIS IS WHERE YOU GET PLAYER ID
                    string? seller = "Test1";
                    viewSlot.mainLabel.text += (string.IsNullOrEmpty(seller) ? "" : $" (by {seller})");
                }
            }
        }


        [HarmonyPatch(typeof(AuctionHouseUI), "HandleSpecificOrderListLoaded")]
        private static class AuctionHouseUI_OrderListLoaded
        {
            private static Color c = new Color(0.318f, 0.922f, 0.475f, 1f);

            private static void Postfix(bool success, AuctionItemData[] orders, int totalPages = -1)
            {
                AuctionHouseUI instance = AuctionHouseUI.GetInstance();
                if (!success || instance == null || orders == null)
                {
                    return;
                }
                for (int i = 0; i < instance.slots.Count; i++)
                {
                    AuctionHouseMainViewSlot slot = instance.slots[i];
                    AuctionOrderData order = slot.GetOrder();

                    if ((slot.priceTabLabel).color == c)
                    {
                        (slot.mainButton).image.sprite = ControllerHelper.uiSpriteStorage.GetGenericButtonSprite((ButtonSprites)13);
                        //(slot.mainButton).enabled = true;
                    }
                    else
                    {
                        slot.mainButton.image.sprite = ControllerHelper.uiSpriteStorage.GetGenericButtonSprite((ButtonSprites)17);
                        //slot.mainButton.enabled = false;
                    }

                    string sellerId = order.buyerID; // THIS IS WHERE YOU GET PLAYER ID
                    string? buyer = "Test1";
                    slot.mainLabel.text += (string.IsNullOrEmpty(buyer) ? "" : $" (by {buyer})");
                }
            }
        }

        [HarmonyPatch(typeof(ConfigData), "ShowLoungeWorldInMainMenu")]
        private static class CD_ShowLounge
        {
            private static bool Prefix(ref bool __result, ref TextManager.LanguageSelection languageSelection)
            {
                __result = true;
                languageSelection = TextManager.LanguageSelection.English;
                return false;
            }
        }

        [HarmonyPatch(typeof(ConfigData), nameof(ConfigData.IsBlockUntradeable))]

        private static class CD_IsBlockUntradeable
        {
            private static void Prefix(ref World.BlockType blockType)
            {
                //if (ConfigData.IsBlockLockWorld(blockType) && blockType != World.BlockType.LockWorldNoob)
                //    blockType = World.BlockType.SoilBlock;
                if (blockType == World.BlockType.SuitUnelias)
                    blockType = World.BlockType.WeaponSwordAdminMidnightWalker;
            }
        }

        [HarmonyPatch(typeof(RootUI), "OnOrOffMenu", typeof(Il2CppSystem.Type))]
        private static class RootUI_Show
        {
            private static readonly Il2CppSystem.Type type_AuctionHousePopupUI = Il2CppInterop.Runtime.Il2CppType.Of<AuctionHousePopupUI>();
            private static void Postfix(Il2CppSystem.Type menuToOnOrOff)
            {
                if (menuToOnOrOff == type_AuctionHousePopupUI)
                {
                    var ui = UnityEngine.Object.FindObjectOfType<AuctionHousePopupUI>();
                    var bg = ui.transform.FindChild("Content").FindChild("BodyBG").FindChild("RemoveBuyGroup").FindChild("PriceLabelBG").FindChild("PriceLabel").GetComponent<Il2CppTMPro.TextMeshProUGUI>();
                    bg.text = bg.text.Replace("<#FFBE22>", "<#FFBE22><b>");
                    bg.text = bg.text.Replace("</color>", "</b></color>");
                    bg.text = bg.text.Replace("Buy this item for", "Buy for");
                    bg.text = bg.text.Replace("Sell this item for", "Sell for");
                    if (AuctionHousePopupUI.itemAmount > 1) bg.text = bg.text.Insert(bg.text.IndexOf("</color>"), $" (1/{ui.GetUnitPriceString()})");

                }
            }
        }

        [HarmonyPatch(typeof(WorldController), "GetTrapFrequencyFixedUpdateCount", typeof(Vector2i))]
        private static class WC_TrapACrasher
        {
            private static bool Prefix(ref int __result, ref Vector2i mapPoint)
            {
                BSONValue fType = Globals.world.worldItemsData[mapPoint.x][mapPoint.y].GetAsBSON()["trapFrequencyType"].int32Value;
                if (fType < 0 || fType > 4)
                {
                    __result = 1;
                    return false;
                }
                else
                    return true;
            }
        }

        [HarmonyPatch(typeof(World), nameof(World.WorldItemUpdate))]
        private static class W_WorldItemUpdatePostfix
        {
            private static void Postfix(BSONObject bson)
            {
                Vector2i mapPoint = new Vector2i(bson);
                var wib = bson[NetStrings.WorldItemBase];
                World.BlockType blockType = (World.BlockType)wib["blockType"].int32Value;
                
                if (blockType == World.BlockType.SellOMat)
                {
                    SellOMatScript.DoSellOMatBlock(mapPoint);
                }
            }
        }


        [HarmonyPatch(typeof(WorldController), nameof(WorldController.SetSpriteHelper))]
        private static class WC_SetSpriteHelperPostfix
        {
            private static void Postfix(Vector2i mapPoint, SpriteRenderer spriteRenderer, World.BlockType blockType, SpriteAnimation spriteAnimation, AnimalAnimation animalAnimation, WorldItemBase worldItemBase, bool useAlternativeSprite, Sprite sprite, SpriteRenderer shadowCenterRenderer, SpriteRenderer shadowRightRenderer, SpriteRenderer shadowBottomRenderer, SpriteRenderer shadowCornerRenderer, Sprite shadowCenterSprite, Sprite shadowRightSprite, Sprite shadowBottomSprite, Sprite shadowCornerSprite)
            {
                if (blockType == World.BlockType.SellOMat)
                {
                    SellOMatScript.DoSellOMatBlock(mapPoint);
                }
            }
        }


        //[HarmonyPatch(typeof(ShowWorldItemTextUI), nameof(ShowWorldItemTextUI.QueryForEligibleItemsAtPlayerMapPointInternal))]
        //private static class ShowWorldItemTextUI_CustomQuery
        //{
        //    private static bool Prefix(ShowWorldItemTextUI __instance, Vector2i mapPoint)
        //    {
        //        World.BlockType blockType = ControllerHelper.worldController.world.GetBlockType(mapPoint);
        //        MelonLoader.MelonLogger.Msg($"{blockType}");
        //        if (ConfigData.GetShouldBlockUseAnimalAnimation(blockType))
        //        {
        //            if (Globals.player.IsPlayerDead())
        //            {
        //                if (__instance.visibleMessages > 0)
        //                {
        //                    for (int i = 0; i < 5; i++)
        //                    {
        //                        __instance.HideTextBoxFor(i);
        //                    }
        //                }

        //                return true;
        //            }
        //            for (int j = 0; j < 5; j++)
        //            {
        //                if (__instance.CheckVisibilityAtPoint(j, mapPoint))
        //                {
        //                    return true;
        //                }
        //            }
        //            __instance.ShowTextBoxAtFor(mapPoint, __instance.ringBufferIndex, blockType);
        //            __instance.ringBufferIndex = (__instance.ringBufferIndex + 1) % 5;
        //            return false;
        //        }

        //        return true;
        //    }
        //}
    }
}
