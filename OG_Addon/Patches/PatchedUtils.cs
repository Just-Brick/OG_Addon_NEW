using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Il2Cpp;
using Il2CppKernys.Bson;

namespace OG_Addon.Patches
{
    internal static class PatchedUtils
    {
        public static void EmulateSteamInAppPurchase(MainMenuShopLogic mainMenuShopLogic)
        {
            ShopNode shopNode = mainMenuShopLogic.FindShopNodeById(mainMenuShopLogic.shopDataRootNode, mainMenuShopLogic.shopItemUserWasBuying);
            if (shopNode != null)
            {
                int idWithProductId = IapItems.GetIdWithProductId(shopNode.GetProductID());
                if (idWithProductId > 0)
                {
                    OutgoingMessages.AddIfDoesNotContain(new BSONObject()
                    {
                        ["ID"] = "SteamInAppRequest",
                        ["SteamIapID"] = idWithProductId
                    });
                }
            }
        }

        public static string ParseCents(string input)
        {
            string numericString = new string(input.Where(c => char.IsDigit(c) || c == '.').ToArray());

            if (decimal.TryParse(numericString, NumberStyles.Currency, CultureInfo.InvariantCulture, out decimal amount))
            {
                return TextManager.SeparateThousandsWithSpaces((int)(amount * 100)).ToString();
            }

            return "Error";
        }

        public static void ShowBluePopupMessage(string topic, string body, PopupMode popupMode = PopupMode.JustClose,  PopupEvent positiveAction = null, PopupEvent negativeAction = null)
        {
            if (ControllerHelper.rootUI != null)
            {
                BluePopupUI.SetPopupValue(popupMode, string.Empty, topic, body, TextManager.GetLocalizedText("OKAY"), TextManager.GetLocalizedText("CLOSE"), positiveAction, negativeAction);
                ControllerHelper.rootUI.OnOrOffMenu(Il2CppInterop.Runtime.Il2CppType.Of<BluePopupUI>());
            }
        }
    }
}
