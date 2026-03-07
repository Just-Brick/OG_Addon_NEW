using Il2Cpp;
using MelonLoader;
using OG_Addon.Patches;
using System;
using Il2CppKernys.Bson;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Il2CppInterop.Runtime.Il2CppType;
using Il2CppBasicTypes;
using OG_Addon.Extensions;
using static OG_Addon.Globals;
using UnityEngine;

namespace OG_Addon
{
    internal static class SellOMatScript
    {
        public const int MAX_STOCK_AMOUNT = 5000;

        public static int HowMuchCanPlayerAffordWithByteCoins(PlayerData playerData, int unitPrice, int stock)
        {
            if (stock < 1) return 0;
            if (unitPrice <= 0) return stock;

            int myCoins = playerData.GetByteCoinAmount();
            if (myCoins <= 0) return 0;

            int canAfford = myCoins / unitPrice;
            return Math.Min(canAfford, stock);
        }

        public static int CalculateAdjustableMinAmount(int stock, int howMuchCanPlayerPick)
        {
            int maxPick = Math.Min(stock, howMuchCanPlayerPick);
            int remainingAfterPick = stock - maxPick;
            return Math.Max(0, remainingAfterPick);
        }

        public static int CalculateAdjustableMaxAmount(int stock, int howMuchCanPlayerAdd)
        {
            int freeSpace = MAX_STOCK_AMOUNT - stock;
            int canAdd = Math.Min(howMuchCanPlayerAdd, freeSpace);
            return stock + canAdd;
        }

        public static void ShowErrorPopup(string body)
        {
            PatchedUtils.ShowBluePopupMessage(TextManager.GetLocalizedText("OOPS"), body);
        }

        public static void SetupForPurchase(Vector2i mp, PlayerData.InventoryKey ik, int amount, int unitPrice)
        {
            int sum = amount * unitPrice;
            string sumText = TextManager.SeparateThousandsWithSpaces(sum);
            string title = $"BUY_THIS_FOR {sumText}";
            string body = "";

            if (amount > 1)
            {
                body = $"Are you sure you want to buy <b>{amount}</b> {TextManager.GetBlockTypeOrSeedName(ik)}s. You will pay <b>{sumText}</b> Bytecoins.";
            }
            else
            {
                body = $"Are you sure you want to buy {TextManager.GetBlockTypeOrSeedName(ik)}. You will pay <b>{sumText}</b> Bytecoins.";
            }
            AuctionHousePopupUI.SetValuesForBuyItem(ik, null, amount, sum,
                new Action(() =>
                {
                    var worldItemBase = world?.GetWorldItemData(mp);
                    if (worldItemBase == null)
                    {
                        ShowErrorPopup("Sell-O-Mat is not there anymore.");
                        return;
                    }
                    OutgoingMessages.AddOneMessageToList(new BSONObject()
                    {
                        ["ID"] = "SOMBuy",
                        [NetStrings.WorldItemBase] = worldItemBase.GetAsBSON(),
                        [NetStrings.InventoryKey] = ik.ToInt(),
                        [NetStrings.Amount] = amount,
                        [NetStrings.ByteCoinAmount] = unitPrice
                    });
                    LoadingScreenController.ShowLoading("PURCHASING".Localize());
                }),
                new Action(() =>
                {
                    OutgoingMessages.ReleaseWorldItem();
                    LoadingScreenController.HideLoading();
                }));
            ControllerHelper.rootUI.OnOrOffMenu(Of<AuctionHousePopupUI>());
        }


        public static void SetupForSell(Vector2i mp, PlayerData.InventoryKey ik, int amount/*, int unitPrice*/)
        {
            AuctionHousePopupUI.SetValuesForSellItem(ik, null, amount, new Action<PlayerData.InventoryKey, short, int>((ik, amt, price) => ProcessPlaceItem(mp, ik, amt, price)),
                new Action(() =>
                {
                    OutgoingMessages.ReleaseWorldItem();
                    LoadingScreenController.HideLoading();
                    ControllerHelper.rootUI.HideBlackVeilAndIgnoreUI(true, 1);
                }));
        }

        public static void SetupForAdjust(Vector2i mp, PlayerData.InventoryKey ik, int amount)
        {
            var worldItemBase = world?.GetWorldItemData(mp);
            if (worldItemBase == null)
            {
                ShowErrorPopup("Sell-O-Mat is not there anymore.");
                return;
            }
            var stock = SellOMatDataExtensions.GetAmount(worldItemBase.Cast<SellOMatData>());
            if (amount == stock)
            {
                PatchedUtils.ShowBluePopupMessage("INVALID_AMOUNT".Localize(), "New amount must be different from actual stock amount.");
                return;
            }
            OutgoingMessages.AddOneMessageToList(new BSONObject()
            {
                ["ID"] = "SOMAdjust",
                [NetStrings.WorldItemBase] = worldItemBase.GetAsBSON(),
                [NetStrings.InventoryKey] = ik.ToInt(),
                [NetStrings.Amount] = amount
            });
            LoadingScreenController.ShowLoading("PURCHASING".Localize());
        }

        private static void ProcessPlaceItem(Vector2i mp, PlayerData.InventoryKey ik, short amount, int price)
        {
            if (price == 0) return; 
            int unitPrice = price / amount;

            if (price % amount == 0)
                ConfirmPlaceItem(mp, ik, amount, price);
            else
            {
                PatchedUtils.ShowBluePopupMessage("ARE_YOU_SURE".Localize(),
                    "Floating price will change:\n" +
                    $"Unit: {TextManager.SeparateThousandsWithSpaces((float)Math.Round((double)price / amount, 2), true)} to {TextManager.SeparateThousandsWithSpaces(unitPrice)}\n" +
                    $"Total: {TextManager.SeparateThousandsWithSpaces(price)} to {TextManager.SeparateThousandsWithSpaces(unitPrice * amount)}",
                    PopupMode.OkAndCancelAndClose, new Action(() => ConfirmPlaceItem(mp, ik, amount, price)), new Action(() => rootUI.HideBlackVeil(true, 1)));
            }
        }

        private static void ConfirmPlaceItem(Vector2i mp, PlayerData.InventoryKey ik, short amount, int price)
        {
            var worldItemBase = world?.GetWorldItemData(mp);
            if (worldItemBase == null)
            {
                ShowErrorPopup("Sell-O-Mat is not there anymore.");
                return;
            }
            OutgoingMessages.AddOneMessageToList(new BSONObject()
            {
                ["ID"] = "SOMPlace",
                [NetStrings.WorldItemBase] = worldItemBase.GetAsBSON(),
                [NetStrings.InventoryKey] = ik.ToInt(),
                [NetStrings.Amount] = amount,
                [NetStrings.ByteCoinAmount] = price
            });
            LoadingScreenController.ShowLoading("LOADING".Localize());
        }

        public static void HandleItemBought(bool success, CollectableData item = null)
        {
            if (ControllerHelper.rootUI.GetTopMostMenuItem() == Of<AuctionHousePopupUI>())
            {
                ControllerHelper.rootUI.GetUIElementOfType<AuctionHousePopupUI>().DoFinalBuyActionBasedOnResult(success);
            }

            if (item != null)
            {
                playerData?.AddItemToInventory(item.GetInventoryKey(), item.amount, item.inventoryData);
            }
        }

        public static void DoSellOMatBlock(Vector2i mapPoint)
        {
            var worldItemBase = world.GetWorldItemData(mapPoint);
            SellOMatData sellOMat = worldItemBase.Cast<SellOMatData>();

            if (sellOMat.isItemsToSell)
            {
                var ik = SellOMatDataExtensions.GetItem(sellOMat);
                WorldStorage.UpdateSellOMatVisual(mapPoint, ik);
            }
            else
            {
                WorldStorage.ClearSellOMatVisual(mapPoint);
            }
        }
    }
}
