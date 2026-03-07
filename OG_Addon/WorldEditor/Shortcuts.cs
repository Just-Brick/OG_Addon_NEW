using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Il2Cpp;
using UnityEngine;
using Il2CppInterop.Runtime;
using static OG_Addon.Globals;
using static UnityEngine.Object;
using OG_Addon.Extensions;

namespace OG_Addon.WorldEditor
{
    public class Shortcuts
    {
        public static bool AltPressed => ShortcutHandler.AltPressed;

        public static bool CtrlPressed => ShortcutHandler.CtrlPressed;

        public static bool ShiftPressed => ShortcutHandler.ShiftPressed;

        public static readonly Il2CppSystem.Type type_gameplayUI = Il2CppType.Of<GameplayUI>();
        public static readonly Il2CppSystem.Type type_placeOrder = Il2CppType.Of<AuctionHousePlaceOrderUI>();
       
        public static bool TryHandle() // Returns true whenever any other shortcuts should not be handled at the same frame
        {
            if (CtrlPressed && ShiftPressed && Input.GetKeyDown(KeyCode.E))
            {
                if (player != null && rootUI != null && playerData.IsPlayerCurrentlyAdmin())
                {
                    audioManager.PlaySFX(AudioManager.SoundType.CardGameSelectCard);
                    if (EditorLogic.IsRunning())
                    {
                        EditorLogic.QuitEditor();
                    }
                    else
                    {
                        EditorLogic.RunEditor();
                    }
                    return true;
                }
            }
            if (EditorLogic.IsRunning() && rootUI != null)
            {
                if (rootUI.GetTopMostMenuItem() == type_gameplayUI)
                {
                    Vector3 newPosition;
                    if (Input.GetKey(ConfigData.jumpButtonKeyCode))
                    {
                        newPosition = kukouriCamera.myTransform.position + kukouriCamera.myTransform.up * Config.GetFreecamSpeed() * Time.deltaTime;
                        if (newPosition.y > world.worldBoundsTopY)
                            newPosition.y = world.worldBoundsTopY;
                        kukouriCamera.myTransform.position = newPosition;
                    }
                    else if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S))
                    {
                        newPosition = kukouriCamera.myTransform.position - kukouriCamera.myTransform.up * Config.GetFreecamSpeed() * Time.deltaTime;
                        if (newPosition.y < world.worldBoundsBottomY)
                            newPosition.y = world.worldBoundsBottomY;
                        kukouriCamera.myTransform.position = newPosition;
                    }

                    if (Input.GetKey(ConfigData.leftButtonKeyCode))
                    {
                        newPosition = kukouriCamera.myTransform.position - kukouriCamera.myTransform.right * Config.GetFreecamSpeed() * Time.deltaTime;
                        if (newPosition.x < world.worldBoundsLeftX)
                            newPosition.x = world.worldBoundsLeftX;
                        kukouriCamera.myTransform.position = newPosition;
                    }
                    else if (Input.GetKey(ConfigData.rightButtonKeyCode))
                    {
                        newPosition = kukouriCamera.myTransform.position + kukouriCamera.myTransform.right * Config.GetFreecamSpeed() * Time.deltaTime;
                        if (newPosition.x > world.worldBoundsRightX)
                            newPosition.x = world.worldBoundsRightX;
                        kukouriCamera.myTransform.position = newPosition;
                    }
                    else if (CtrlPressed && !ShiftPressed && !AltPressed && Input.GetKeyDown(KeyCode.Z))
                    {
                        EditorLogic.Undo();
                    }
                    else if (CtrlPressed && !ShiftPressed && !AltPressed && Input.GetKeyDown(KeyCode.Y))
                    {
                        EditorLogic.Redo();
                    }

                    // UI
                    if (CtrlPressed)
                    {
                        if (Input.GetKeyDown(KeyCode.E))
                        {
                            rootUI.OnOrOffMenu(Il2CppType.Of<AuctionHousePlaceOrderUI>());
                        }
                        if (ShiftPressed && Input.GetMouseButtonDown(2))
                        {
                            var targetMP = ControllerHelper.mainCamera.ScreenToWorldPoint(Input.mousePosition).ToMapPoint();
                            var blockType = world.GetBlockType(targetMP);
                            if (blockType != World.BlockType.None)
                            {
                                PlayerData.InventoryKey ik = new PlayerData.InventoryKey(blockType);
                                if (!playerData.IsItemAvailable(ik))
                                    playerData.AddItemToInventory(ik, InventoryDataFactory.SpawnDataClassForEnum(ik.blockType));
                                EditorLogic.SelectBeltItem(ik, validateInventory: false);
                                notificationController.MakeNotification(NotificationController.NotificationType.ItemTaken, targetMP);
                            }
                        }
                    }
                    else if (Input.GetKeyDown(ConfigData.belt1ButtonKeyCode))
                    {
                        ControllerHelper.beltControl.ToolSlotButtonPressed(BeltControl.BeltToolSelection.Fist);
                    }
                    else if (Input.GetKeyDown(ConfigData.belt2ButtonKeyCode))
                    {
                        ControllerHelper.beltControl.ToolSlotButtonPressed(BeltControl.BeltToolSelection.Wrench);
                    }
                    else if (Input.GetKeyDown(ConfigData.belt3ButtonKeyCode))
                    {
                        ControllerHelper.beltControl.BeltSlotButtonPressed();
                    }
                    else if (Input.GetKeyDown(ConfigData.belt4ButtonKeyCode) && playerData.IsItemAvailable(World.BlockType.WeaponWiringTool, PlayerData.InventoryItemType.Weapon))
                    {
                        ControllerHelper.beltControl.EquipAndSelectWiringTool();
                    }

                    EditorLogic.OnMouse();
                }
            }


            return false;
        }

        private static bool isPanning = false;
        private static Vector3 lastMousePosition;

        public static void HandleCameraPanning()
        {
            if (Input.GetMouseButtonDown(2))
            {
                isPanning = true;
                lastMousePosition = Input.mousePosition;
            }

            if (Input.GetMouseButtonUp(2))
            {
                isPanning = false;
            }

            if (isPanning)
            {
                Vector3 mouseDelta = Input.mousePosition - lastMousePosition;
                Vector3 move = new Vector3(-mouseDelta.x, -mouseDelta.y, 0f) * Config.mcSpeed * Time.deltaTime;
                Vector3 newPosition = kukouriCamera.myTransform.position + move;

                newPosition.x = Mathf.Clamp(newPosition.x, world.worldBoundsLeftX, world.worldBoundsRightX);
                newPosition.y = Mathf.Clamp(newPosition.y, world.worldBoundsBottomY, world.worldBoundsTopY);

                kukouriCamera.myTransform.position = newPosition;

                lastMousePosition = Input.mousePosition;
            }
        }

    }
}
