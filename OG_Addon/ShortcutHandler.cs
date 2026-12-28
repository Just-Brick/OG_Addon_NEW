using Il2Cpp;
using Il2CppBasicTypes;
using Il2CppInterop.Runtime;
using Il2CppKernys.Bson;
using Il2CppSystem.IO;
using Il2CppSystem.Security.Util;
using Il2CppTMPro;
using MelonLoader;
using OG_Addon.Patches;
using OG_Addon.UI;
using System;
using System.IO;
using UnityEngine;
using static OG_Addon.Globals;

namespace OG_Addon
{
    public class ShortcutHandler : MonoBehaviour
    {
        public static bool AltPressed => Input.GetKey((KeyCode)308) || Input.GetKey((KeyCode)307);

        public static bool CtrlPressed => Input.GetKey((KeyCode)306) || Input.GetKey((KeyCode)305);

        public static bool ShiftPressed => Input.GetKey((KeyCode)304) || Input.GetKey((KeyCode)303);

        public static void ScortcutUpdate()
        {
#if DEBUG
            if (CtrlPressed && ShiftPressed && Input.GetKeyDown(KeyCode.P))
            {
                if ((AsynchronousClient.serverAddress is null) || AsynchronousClient.serverAddress == BuildHelper.developmentEndpoint)
                    AsynchronousClient.serverAddress = BuildHelper.productionEndpoint;
                else
                    AsynchronousClient.serverAddress = BuildHelper.developmentEndpoint;
                ControllerHelper.networkClient?.DoHardReconnect(HardReconnectReason.None);
                MelonLoader.MelonLogger.Msg($"Reconnecting on : {AsynchronousClient.serverAddress}");
            }

            if (Input.GetKeyDown(KeyCode.F12))
            {
            }
#endif
            if (Input.GetKeyDown((KeyCode)289) && world != null)
            {
                switch (world.worldType)
                {
                    case WorldType.Tutorial:
                    case WorldType.Tutorial2:
                    case WorldType.HalloweenTower:
                    case WorldType.NetherWorld:
                    case WorldType.DeepNether:
                    case WorldType.SecretBaseLaboratory:
                    case WorldType.LoreWorld:
                    case WorldType.LoreWorld2:
                    case WorldType.GeneratedMine:
                        ControllerHelper.notificationController?.DoNotification((NotificationController.NotificationType)59, player?.currentPlayerMapPoint ?? new Vector2i());
                        return;
                    default:
                        SceneLoader.GoFromWorldToMainMenu();
                        return;
                }
            }
            if (ShiftPressed && Input.GetKeyDown(KeyCode.F9))
            {
                if (world != null && player != null)
                {
                    switch (world.worldType)
                    {
                        case WorldType.Tutorial:
                        case WorldType.Tutorial2:
                        case WorldType.HalloweenTower:
                        case WorldType.NetherWorld:
                        case WorldType.DeepNether:
                        case WorldType.SecretBaseLaboratory:
                        case WorldType.LoreWorld:
                        case WorldType.LoreWorld2:
                        case WorldType.GeneratedMine:
                            ControllerHelper.notificationController?.DoNotification((NotificationController.NotificationType)59, player?.currentPlayerMapPoint ?? new Vector2i());
                            return;
                    }
                }
                ControllerHelper.networkClient.DoHardReconnect(HardReconnectReason.Unknown);
                return;
            }
            if (Input.GetKeyDown(KeyCode.F11))
            {
                LoadingScreenController.HideLoading();
            }

            // Chat History
            else if (Input.GetKeyDown(KeyCode.UpArrow) && chatUI != null)
            {
                if (msgHistory.Count > 0)
                {
                    var component = chatUI.gameObject.transform.FindChild("ChatInputFieldPrefab(Clone)").transform.FindChild("InputBG").transform.FindChild("InputField").GetComponent<TMP_InputField>();
                    int idx = msgHistory.IndexOf(component.text);
                    if (idx != -1)
                    {
                        if (idx < msgHistory.Count - 1)
                            component.text = msgHistory[idx + 1];
                    }
                    else
                    {
                        component.text = msgHistory[0];
                    }
                    component.stringPosition = component.text.Length;
                }
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) && chatUI != null && msgHistory.Count > 0)
            {
                var component2 = chatUI.gameObject.transform.FindChild("ChatInputFieldPrefab(Clone)").transform.FindChild("InputBG").transform.FindChild("InputField").GetComponent<TMP_InputField>();
                int idx = msgHistory.IndexOf(component2.text);
                if (idx != -1)
                {
                    component2.text = msgHistory[(idx != 0) ? (idx - 1) : 0];
                }
                else
                {
                    component2.text = msgHistory[0];
                }
                component2.stringPosition = component2.text.Length;
            }

            // Trash
            else if (CtrlPressed && gameplayUI != null && Input.GetKeyDown(KeyCode.T) && (int)gameplayUI.inventoryControl.GetCurrentSelection().blockType > 0)
            {
                PlayerData.InventoryKey item = gameplayUI.inventoryControl.GetCurrentSelection();
                short amt = playerData.GetCount(item);
                gameplayUI.inventoryControl.currentTapAndHoldSelectionNumber = gameplayUI.inventoryControl.FindFromInventory(item);
                string text = "Are you sure you want to trash \n" + amt + " " + TextManager.GetBlockTypeOrSeedName(item) + ((amt == 1) ? "?\n It " : "s?\n They ") + "will be gone forever!";
                PopupUI.SetPopupValue((PopupMode)4, TextManager.GetLocalizedText("TRASH_ITEMS"), text, TextManager.GetLocalizedText("TRASH"), TextManager.GetLocalizedText("NO"), new Action(() =>
                {
                    gameplayUI.inventoryControl.ActualTrashOrRecycleAction(item, amt);
                }), null, 0);
                rootUI.OnOrOffMenu(Il2CppType.Of<PopupUI>());
            }

            // Drop
            else if (CtrlPressed && gameplayUI != null && Input.GetKeyDown(KeyCode.G) && (int)gameplayUI.inventoryControl.GetCurrentSelection().blockType > 0)
            {
                PlayerData.InventoryKey item = gameplayUI.inventoryControl.GetCurrentSelection();
                if (ConfigData.IsBlockUntradeable(item.blockType))
                {
                    notificationController.DoNotification(NotificationController.NotificationType.DroppingUntradeableIsNotAllowed, player.currentPlayerMapPoint);
                    return;
                }

                short amt = playerData.GetCount(item);
                gameplayUI.inventoryControl.currentTapAndHoldSelectionNumber = gameplayUI.inventoryControl.FindFromInventory(item);
                string text = "Are you sure you want to drop \n" + amt + " " + TextManager.GetBlockTypeOrSeedName(item) + ((amt == 1) ? "?" : "s?");
                PopupUI.SetPopupValue((PopupMode)4, TextManager.GetLocalizedText("DROP_ITEMS"), text, TextManager.GetLocalizedText("DROP"), TextManager.GetLocalizedText("NO"), new Action(() =>
                {
                    gameplayUI.inventoryControl.ActualDropButtonAction(item, amt);
                }), null, 0);
                rootUI.OnOrOffMenu(Il2CppType.Of<PopupUI>());
            }

            // Holo and PWE Scroll
            else if (Input.GetKeyDown((KeyCode)274) || Input.GetKeyDown((KeyCode)115))
            {
                WorldHologramUI holo = FindObjectOfType<WorldHologramUI>();
                if (holo != null)
                {
                    holo.NextPageButtonPressed();
                }
                AuctionHouseUI pwe = FindObjectOfType<AuctionHouseUI>();
                if (pwe != null && !pwe.searchField.isFocused)
                {
                    pwe.NextPageButtonPressed();
                }
                AuctionHousePlaceOrderUI orders = FindObjectOfType<AuctionHousePlaceOrderUI>();
                if (orders != null && !orders.searchField.isFocused)
                {
                    orders.NextPageButtonPressed();
                }
            }
            else if (Input.GetKeyDown((KeyCode)273) || Input.GetKeyDown((KeyCode)119))
            {
                WorldHologramUI holo = FindObjectOfType<WorldHologramUI>();
                if (holo != null)
                {
                    holo.PreviousPageButtonPressed();
                }
                AuctionHouseUI pwe = FindObjectOfType<AuctionHouseUI>();
                if (pwe != null && !pwe.searchField.isFocused)
                {
                    pwe.PreviousPageButtonPressed();
                }
                AuctionHousePlaceOrderUI orders = FindObjectOfType<AuctionHousePlaceOrderUI>();
                if (orders != null && !orders.searchField.isFocused)
                {
                    orders.PreviousPageButtonPressed();
                }
            }
            // Let Space reach the editor unless the item pack window is actually open.
            else if ((Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) &&
                     FindObjectOfType<OpenItemPackUI>() is OpenItemPackUI pack)
            {
                if (!LoadingScreenController.instance.IsLoading())
                    pack.ReBuy();
            }

            // Editor
            else if (WorldEditor.Shortcuts.TryHandle())
                return;
        }
    }
}
