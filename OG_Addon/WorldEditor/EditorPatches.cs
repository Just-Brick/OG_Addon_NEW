using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Il2Cpp;
using Il2CppInterop.Runtime;
using OG_Addon;
using HarmonyLib;
using static OG_Addon.Globals;
using static MelonLoader.MelonLogger;
using static Il2Cpp.AuctionHousePlaceOrderUI;
using Il2CppBasicTypes;

namespace OG_Addon.WorldEditor
{
    class EditorPatches
    {
        [HarmonyPatch(typeof(KukouriCamera), nameof(kukouriCamera.UpdateCameraPosition))]
        private static class KukouriCamera_UpdateCameraPosition
        {
            private static bool Prefix()
            {
                return !EditorLogic.IsRunning();
            }
        }

        // ZoomHelper also recenters the camera independently of UpdateCameraPosition.
        [HarmonyPatch(typeof(KukouriCamera), nameof(KukouriCamera.ForceUpdatePosition))]
        private static class KukouriCamera_ForceUpdatePosition
        {
            private static bool Prefix(KukouriCamera __instance) => !EditorLogic.IsFreeCamera(__instance);
        }

        private static void UpdateTakeButton(AuctionHouseMainViewSlot slot, PlayerData.InventoryKey ik)
        {
            bool owned = playerData.IsItemAvailable(ik);
            bool full = !owned && playerData.GetCurrentFreeSlotsCount() < 1;
            slot.mainButtonLabel.text = full
                ? Globals.notificationController.GetNotificationText(NotificationController.NotificationType.InventoryFull)
                : TextManager.GetLocalizedText(owned ? "ITEM_TAKEN" : "BUTTON_TAKE_ITEM");
            var color = slot.mainButton.image.color;
            color.a = owned || full ? 0.5f : 1f;
            slot.mainButton.image.color = color;
        }

        [HarmonyPatch(typeof(AuctionHouseMainViewSlot), nameof(AuctionHouseMainViewSlot.UpdateItem))]
        private static class AuctionHouseSlot_UpdateItem
        {
            private static void Postfix(AuctionHouseMainViewSlot __instance, PlayerData.InventoryKey ik)
            {
                if (EditorLogic.IsRunning())
                {
                    if (__instance.order != null)
                    {
                        if (!EditorLogic.SupportedItemType(ik.itemType))
                        {
                            __instance.UpdateSlotForOrder(null);
                        }
                        else
                        {
                            UpdateTakeButton(__instance, ik);
                        }
                    }
                    else
                    {
                        UnityEngine.Object.Destroy(__instance.gameObject);
                    }
                }
            }
        }

        [HarmonyPatch(typeof(AuctionHouseMainViewSlot), nameof(AuctionHouseMainViewSlot.SlotMainButtonPressed))]
        private static class AuctionHouseSlot_SlotMainButtonPressed
        {
            private static bool Prefix(AuctionHouseMainViewSlot __instance)
            {
                if (EditorLogic.IsRunning())
                {
                    if (__instance.GetCurrentSlotType() == AuctionHouseMainViewSlot.SlotType.SelectItemForOrder)
                    {
                        var ik = __instance.GetOrder().ik;
                        if (EditorLogic.SupportedItemType(ik.itemType))
                        {
                            bool taking = !playerData.IsItemAvailable(ik);
                            bool selected = EditorLogic.TrySelectBeltItem(ik);
                            UpdateTakeButton(__instance, ik);
                            if (!selected) return false;
                            notificationController.MakeUINotification(NotificationController.NotificationType.ItemTaken, __instance.mainButton.transform);
                            if (taking && playerData.GetCurrentFreeSlotsCount() < 1)
                            {
                                foreach (var slot in UnityEngine.Object.FindObjectsOfType<AuctionHouseMainViewSlot>())
                                {
                                    if (slot.order != null && slot.GetCurrentSlotType() == AuctionHouseMainViewSlot.SlotType.SelectItemForOrder)
                                        UpdateTakeButton(slot, slot.GetOrder().ik);
                                }
                            }
                            return false;
                        }
                    }
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(World), nameof(World.IsMapPointNearEnough))]
        private static class World_IsMapPointNearEnough
        {
            private static bool Prefix(ref bool __result, Vector2i mapPoint, Vector2i playerMapPoint, int range)
            {
                if (EditorLogic.IsRunning())
                {
                    __result = true;
                    return false;
                }
                return true;
            }
        }

        //[HarmonyPatch(typeof(ConfigData), nameof(ConfigData.IsValidForAuctionHouse))]
        //private static class ConfigData_IsValidForAuctionHouse
        //{
        //    private static bool Prefix(ref bool __result, World.BlockType blockType)
        //    {
        //        if (EditorLogic.IsRunning())
        //        {
        //            __result = EditorLogic.SupportedItemType(ConfigData.GetBlockTypeInventoryItemType(blockType)); 
        //            return false;
        //        }
        //        return true;
        //    }
        //}

        [HarmonyPatch(typeof(AuctionHousePlaceOrderUI), nameof(AuctionHousePlaceOrderUI.SearchFieldUpdated))]
        private static class ConfigData_IsValidForAuctionHouse
        {
            private static bool Prefix(AuctionHousePlaceOrderUI __instance)
            {
                if (EditorLogic.IsRunning())
                {
                    string text = __instance.searchField.text;
                    if (string.IsNullOrEmpty(text))
                    {
                        __instance.plainTextGroup.SetActive(true);
                        __instance.plainTextLabel.text = TextManager.GetLocalizedText("PWE_SEARCH_TOO_MANY_1");
                        return false;
                    }
                    __instance.ClearCategorySelections();
                    __instance.searchResults ??= new Il2CppSystem.Collections.Generic.List<PlayerData.InventoryKey>();
                    __instance.searchResults.Clear();

                        for (World.BlockType blockType = World.BlockType.None; blockType < World.BlockType.END_OF_THE_ENUM; blockType++)
                        {
                            if (TextManager.GetBlockTypeName(blockType).ToUpperInvariant().Contains(text.ToUpperInvariant()))
                            {
                                PlayerData.InventoryKey item = new PlayerData.InventoryKey(blockType);
                                if (EditorLogic.SupportedItemType(item.itemType))
                                    __instance.searchResults.Add(item);
                            }
                        }

                    if (__instance.searchResults.Count == 0)
                    {
                        __instance.plainTextGroup.SetActive(true);
                        __instance.plainTextLabel.text = TextManager.GetLocalizedText("NO_ITEMS_FOUND");
                        return false;
                    }

                    //MyInventoryKeyOrderingClass orderingClass = new MyInventoryKeyOrderingClass();
                    //__instance.searchResults.Sort(delegate(PlayerData.InventoryKey x, PlayerData.InventoryKey y) { orderingClass.Compare(x, y); });
                    //__instance.searchResults.Sort((x, y) => orderingClass.Compare(x, y));
                    __instance.currentPage = 0;
                    __instance.savedScrollPosition = 0f;
                    __instance.ShowSearchResults();

                    return false;
                }
                return true;
            }
        }
    }
}
