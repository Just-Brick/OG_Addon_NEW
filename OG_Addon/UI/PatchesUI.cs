using HarmonyLib;
using Il2Cpp;
using Il2CppBasicTypes;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppKernys.Bson;
using Il2CppPrime31.ZestKit;
using MelonLoader;
using OG_Addon.Extensions;
using OG_Addon.Patches;
using System;
using UnityEngine;
using UnityEngine.UI;
using static Il2Cpp.UISpriteStorage;
using static Il2CppInterop.Runtime.Il2CppType;
using static UnityEngine.UI.GridLayoutGroup;

namespace OG_Addon.UI
{
    internal sealed class PatchesUI
    {
        private static class Harmony_AchievementUnlockedNotification
        {
            [HarmonyPatch(typeof(AchievementUnlockedNotification), "Show", typeof(PlayerData.Achievement), typeof(bool))]
            private static class Patch_Show
            {
                [HarmonyPrefix]
                private static bool Show(PlayerData.Achievement achievement, bool instant)
                {
                    if (instant) return true;
                    if ((int)achievement != 666) return true;
                    if (!UI.waitingChallengeNotification.HasValue) return true;
                    var vt = UI.waitingChallengeNotification.Value;

                    var nController = ControllerHelper.gameplayUI.GetAchievementNotification();
                    nController.gameObject.SetActive(true);
                    switch (vt.rewardType)
                    {
                        case RewardType.Gem:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementSprite(UISpriteStorage.AchievementSprite.RewardIconGem);
                            break;
                        case RewardType.ByteCoin:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementSprite(UISpriteStorage.AchievementSprite.RewardIconByteCoinBig);
                            break;
                        case RewardType.XP:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementSprite(UISpriteStorage.AchievementSprite.XP_Big);
                            break;
                        case RewardType.VIP:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementSprite(UISpriteStorage.AchievementSprite.RewardIconVIP);
                            break;
                        case RewardType.Item:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementSprite(UISpriteStorage.AchievementSprite.RewardIconItem);
                            break;
                        default:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementIcon(PlayerData.Achievement.Secret1);
                            break;
                    }

                    nController.revealTween = ZestKitExtensions.ZKsizeDeltaTo(nController.rect, new Vector2(nController.maxWidth, nController.rect.sizeDelta.y), 0.4f);
                    nController.revealTween.setContext(nController).setCompletionHandler((Action<ITween<Vector2>>)delegate (ITween<Vector2> tween)
                    {
                        tween.Cast<ITweenControl>().context.Cast<AchievementUnlockedNotification>().ShowComplete();
                    }).Cast<ITweenable>().start();
                    nController.tweenState = MenuTweenState.Tweening;

                    AudioManager.SoundType soundType = AudioManager.SoundType.ShopFlipCardRare;
                    if (vt.rarity == ItemRollValuation.UltraRare) soundType = AudioManager.SoundType.ShopFlipCardUltraRare;
                    if (vt.rarity == ItemRollValuation.Legendary) soundType = AudioManager.SoundType.ShopFlipCardLegendary;
                    if (vt.rarity == ItemRollValuation.LegendaryPlus) soundType = AudioManager.SoundType.RoulettePrizeFiveStar;
                    ControllerHelper.audioManager.PlaySFX(soundType);
                    UI.waitingChallengeNotification = null;
                    nController.waitingAchievement = 0;
                    nController.targetBlockType = 0;
                    return false;
                }
            }
        }

        [HarmonyPatch(typeof(ActionPopupUI), nameof(ActionPopupUI.SetActionPopupUI))]
        class PatchUI_SetActionPopupUI
        {
            static void Prefix(string newTopic, ref Il2CppStringArray textsForButtons, ref Il2CppStructArray<UISpriteStorage.ButtonIconSprites> buttonIconTypes, ref Il2CppReferenceArray<Il2CppSystem.Action> actions, Il2CppStructArray<UISpriteStorage.ButtonSprites> buttonTypes = null, Il2CppSystem.Action onClose = null)
            {
                if (buttonIconTypes != null && buttonIconTypes.Length >= 3 && StaticPlayer.playerData.IsPlayerCurrentlyModOrAdmin() && buttonIconTypes[0] == ButtonIconSprites.Info)
                {
                    int newSize = buttonIconTypes.Length + 1;

                    var newButtonIconTypes = new UISpriteStorage.ButtonIconSprites[newSize];
                    buttonIconTypes.CopyTo(newButtonIconTypes, 0);
                    newButtonIconTypes[buttonIconTypes.Length] = ButtonIconSprites.Inspect;

                    textsForButtons = textsForButtons.Add("Inspect");

                    var newActions = new Il2CppSystem.Action[newSize];
                    actions.CopyTo(newActions, 0);
                    newActions[actions.Length] = new Action(() =>
                    {
                        // open player inspect ui
                    });

                    buttonIconTypes = newButtonIconTypes;
                    actions = newActions;
                }
            }
        }

        [HarmonyPatch(typeof(WorldButtonsUI), nameof(WorldButtonsUI.SetButtonImageAndTextBasedOnBlockType))]

        private static class WB_SetButtonImagePrefix
        {
            private static bool Prefix(WorldButtonsUI __instance, ref bool __result, WorldButtonBubble bubble, World.BlockType blockType)
            {
                //if (ConfigData.GetShouldBlockUseAnimalAnimation(blockType) && bubble.mapPoint.HasValue)
                //{
                //    WorldItemTextStorage.AddOrUpdateItem(bubble.mapPoint.Value, "Cow", "Punch to milk");
                //    if (ControllerHelper.showWorldItemTextUI != null)
                //    {
                //        ControllerHelper.showWorldItemTextUI.ForceTextBoxUpdate(bubble.mapPoint.Value);
                //    }
                //    ControllerHelper.freeSpaceController.ForceUpdate();
                //    return false;
                //}
                //else
                if (blockType == World.BlockType.SellOMat)
                {
                    WorldItemBase itemData = Globals.world.GetWorldItemData(bubble.GetMapPoint());
                    if (itemData == null || itemData.blockType != blockType) return true;
                    var sellomat = itemData.Cast<SellOMatData>();

                    if (sellomat.isItemsToSell)
                    {
                        int price = SellOMatDataExtensions.GetPrice(sellomat);
                        int amount = SellOMatDataExtensions.GetAmount(sellomat);
                        var item = SellOMatDataExtensions.GetItem(sellomat);

                        string text = $"Buy {amount} {TextManager.GetBlockTypeOrSeedName(item)} 1/{TextManager.SeparateThousandsWithSpaces(price)}";
                        Image image = BaseMenuUI.FindComponent<Image>(bubble.GetBaseObject().transform, "Bubble/Button");
                        Image icon = BaseMenuUI.FindComponent<Image>(bubble.GetBaseObject().transform, "Bubble/Icon");
                        image.sprite = __instance.pweTerminalButtonImage;
                        icon.gameObject.SetActive(false);
                        bubble.SetMessage(text, active: true, WorldButtonBubbleVisualLookType.Default);
                        __result = true;
                        return false;
                    }
                    else
                    {
                        string owner = Globals.world.GetOwnerOfTheMapPointPlayerID(bubble.GetMapPoint());
                        if (string.IsNullOrEmpty(owner) || Globals.world.DoesPlayerHaveRightToModifyMapPoint(bubble.GetMapPoint(), Globals.playerData.playerId, false, blockType, Globals.playerData, false))
                        {
                            Image image = BaseMenuUI.FindComponent<Image>(bubble.GetBaseObject().transform, "Bubble/Button");
                            Image icon = BaseMenuUI.FindComponent<Image>(bubble.GetBaseObject().transform, "Bubble/Icon");
                            image.sprite = __instance.safeBoxButtonImage;
                            icon.gameObject.SetActive(false);
                            bubble.SetMessage("No items to sell.", active: true, WorldButtonBubbleVisualLookType.Default);
                            __result = true;
                            return false;
                        }
                        else
                        {
                            __result = false;
                            return false;
                        }
                    }
                }
                else if (ConfigData.GetShouldBlockUseAnimalAnimation(blockType))
                {
                    WorldItemBase itemData = Globals.world.GetWorldItemData(bubble.GetMapPoint());
                    if (itemData == null || itemData.blockType != blockType) return true;

                    var availTicks = AnimalDataExtensions.GetAvailabilityTicks(itemData);
                    bool isCollectableStateOn = false;
                    if (itemData.blockType == World.BlockType.Cow)
                        isCollectableStateOn = itemData.Cast<CowData>().isCollectableStateOn;
                    else if (itemData.blockType == World.BlockType.Sheep)
                        isCollectableStateOn = itemData.Cast<SheepData>().isCollectableStateOn;
                    else if (itemData.blockType == World.BlockType.Chicken)
                        isCollectableStateOn = itemData.Cast<ChickenData>().isCollectableStateOn;

                    if (isCollectableStateOn)
                    {
                        var ticksNow = KukouriTime.Get().Ticks;

                        __result = Globals.world.DoesPlayerHaveRightToModifyMapPoint(bubble.GetMapPoint(), Globals.playerData.playerId, false, blockType, Globals.playerData, false);


                        if (ticksNow >= availTicks)
                        {
                            if (__result)
                            {
                                Image image = BaseMenuUI.FindComponent<Image>(bubble.GetBaseObject().transform, "Bubble/Button");
                                Image icon = BaseMenuUI.FindComponent<Image>(bubble.GetBaseObject().transform, "Bubble/Icon");
                                image.sprite = __instance.bonusBoxButtonImage;
                                icon.gameObject.SetActive(false);
                                bubble.SetMessage(null, active: false, WorldButtonBubbleVisualLookType.Default);
                            }
                        }
                        else
                        {
                            if (__result)
                            {
                                var availTime = new Il2CppSystem.DateTime(availTicks);
                                bubble.SetMessage(Functions.GetStringFromTimeSpan(availTime.Subtract(KukouriTime.Get()), 2), active: true, WorldButtonBubbleVisualLookType.Default);
                                Image icon = BaseMenuUI.FindComponent<Image>(bubble.GetBaseObject().transform, "Bubble/Icon");
                                icon.gameObject.SetActive(false);
                            }
                        }
                    }
                    else
                    {
                        int seed = (int)(availTicks << sizeof(int));
                        var rng = new System.Random(seed);
                        bubble.SetMessage($"Wants {rng.Next(20, 200)} {AnimalScript.GetFoodBlockType(blockType)}", active: true, WorldButtonBubbleVisualLookType.Default);
                        __result = Globals.world.DoesPlayerHaveRightToModifyMapPoint(bubble.GetMapPoint(), Globals.playerData.playerId, false, blockType, Globals.playerData, false);

                        if (__result)
                        {
                            Image image = BaseMenuUI.FindComponent<Image>(bubble.GetBaseObject().transform, "Bubble/Button");
                            Image icon = BaseMenuUI.FindComponent<Image>(bubble.GetBaseObject().transform, "Bubble/Icon");
                            image.sprite = __instance.questButtonImage;
                            icon.gameObject.SetActive(false);
                        }
                    }

                    return false;
                }

                return true;
            }
        }


        [HarmonyPatch(typeof(WorldButtonsUI), nameof(WorldButtonsUI.Process))]

        private static class WB_ProcessPrefix
        {
            private static bool Prefix(WorldButtonsUI __instance, ref bool __result, Vector2i mapPoint)
            {
                var blockType = Globals.world.GetBlockType(mapPoint);

                if (blockType == World.BlockType.SellOMat)
                {
                    var itemData = Globals.world.GetWorldItemData(mapPoint);
                    if (itemData == null || itemData.blockType != blockType) return true;
                    var sellomat = itemData.Cast<SellOMatData>();

                    if (sellomat.isItemsToSell)
                    {
                        string owner = Globals.world.GetOwnerOfTheMapPointPlayerID(mapPoint);
                        if (string.IsNullOrEmpty(owner) || Globals.world.DoesPlayerHaveRightToModifyMapPoint(mapPoint, Globals.playerData.playerId, false, blockType, Globals.playerData, false))
                        {
                            int price = SellOMatDataExtensions.GetPrice(sellomat);
                            int amount = SellOMatDataExtensions.GetAmount(sellomat);
                            var item = SellOMatDataExtensions.GetItem(sellomat);

                            int pickResult = Globals.playerData.HowMuchCanPlayerPick(item);
                            int invCount = Globals.playerData.GetCount(item);

                            string title = "Edit Stock";
                            string destination = "INVENTORY".Localize();
                            string source = TextManager.GetBlockTypeName(World.BlockType.SellOMat);
                            string body = $"{string.Format("INV_MODIFY".Localize(), TextManager.GetBlockTypeName(World.BlockType.SellOMat))}\n{amount} {TextManager.GetBlockTypeOrSeedName(item)} 1/{TextManager.SeparateThousandsWithSpaces(price)}\n{destination}: {invCount}.";
                            int minAmount = SellOMatScript.CalculateAdjustableMinAmount(amount, pickResult);
                            int maxAmount = SellOMatScript.CalculateAdjustableMaxAmount(amount, invCount);
                            if (maxAmount < 1)
                            {
                                PatchedUtils.ShowBluePopupMessage("NOT_ENOUGH_ROOM".Localize(), "INSTRUCTION_INVENTORY_DESC".Localize());
                                __result = true;
                                return false;
                            }


                            SliderUI.SetSliderForCustom(item, minAmount, maxAmount, title, body, source, source, new Action<PlayerData.InventoryKey, int>((ik, amt) => SellOMatScript.SetupForAdjust(mapPoint, ik, amt)),
                                new Action(() => OutgoingMessages.ReleaseWorldItem()), useInventory: false, initialAmount: amount);

                            SliderUI.currentActionVerb = ItemActionVerb.Store;

                            Globals.rootUI.OnOrOffMenu(Of<SliderUI>());
                        }
                        else
                        {
                            int price = SellOMatDataExtensions.GetPrice(sellomat);
                            int amount = SellOMatDataExtensions.GetAmount(sellomat);
                            var item = SellOMatDataExtensions.GetItem(sellomat);

                            string title = "SELECT_AMOUNT_TO_ORDER".Localize();
                            string body = $"{string.Format("INV_PICK".Localize(), TextManager.GetBlockTypeName(World.BlockType.SellOMat))}\n{amount} {TextManager.GetBlockTypeOrSeedName(item)} 1/{TextManager.SeparateThousandsWithSpaces(price)}";
                            string source = TextManager.GetBlockTypeName(World.BlockType.SellOMat);
                            string destination = "INVENTORY".Localize();
                            short pickResult = Globals.playerData.HowMuchCanPlayerPick(item);
                            int minAmount = pickResult > 0 ? 1 : 0;
                            int maxAmount = Math.Min(pickResult, SellOMatScript.HowMuchCanPlayerAffordWithByteCoins(Globals.playerData, price, amount));

                            if (minAmount == 0) body += $"\n<#FF0000>{string.Format("INVENTORY_FULL_LONG_SLOTS".Localize(), "1")}</color>";

                            SliderUI.SetSliderForCustom(item, minAmount, maxAmount, title, body, source, destination, new Action<PlayerData.InventoryKey, int>((ik, amt) => SellOMatScript.SetupForPurchase(mapPoint, ik, amt, price)),
                                new Action(() => OutgoingMessages.ReleaseWorldItem()), false, initialAmount: minAmount);

                            SliderUI.currentActionVerb = ItemActionVerb.Trade;
                            Globals.rootUI.OnOrOffMenu(Of<SliderUI>());
                        }
                        __result = true;
                    }
                    else
                    {
                        string owner = Globals.world.GetOwnerOfTheMapPointPlayerID(mapPoint);
                        if (string.IsNullOrEmpty(owner))
                        {
                            PatchedUtils.ShowBluePopupMessage("OOPS".Localize(), "Items can only be added inside a locked area.");
                        }
                        else if (!Globals.world.DoesPlayerHaveRightToModifyMapPoint(mapPoint, Globals.playerData.playerId, false, blockType, Globals.playerData, false))
                        {
                            PatchedUtils.ShowBluePopupMessage("NO_ITEMS".Localize(), "Sell-O-Mat is currently empty.");
                        }
                        else
                        {
                            SelectItemFromInventoryUI.SetupForAuctionHouseSale("SELECT_ITEM_TO_SELL".Localize(), new Action<PlayerData.InventoryKey, InventoryItemBase, int>((ik, data, amount) =>
                            {
                                if (amount > 0)
                                {
                                    SellOMatScript.SetupForSell(mapPoint, ik, amount);
                                    ControllerHelper.rootUI.SwapToMenu(ControllerHelper.rootUI.GetTopMostMenuItem(), Of<AuctionHousePopupUI>());
                                }
                            }));
                            ControllerHelper.rootUI.OnOrOffMenu(Of<SelectItemFromInventoryUI>());
                        }
                        __result = true;
                    }

                    return false;
                }

                return true;
            }
        }

        [HarmonyPatch(typeof(SliderUI), nameof(SliderUI.VerifyAmounts))]
        private static class SliderUI_VerifyAmountsPrefix
        {
            private static bool Prefix()
            {
                return SliderUI.topic != "Edit Stock";
            }
        }
    }
}
