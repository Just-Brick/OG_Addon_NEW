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
                if (player != null && rootUI != null)
                {
                    audioManager.PlaySFX(AudioManager.SoundType.CardGameSelectCard);
                    if (EditorLogic.IsRunning())
                    {
                        EditorLogic.QuitEditor();
                    }
                    else
                    {
                        EditorLogic.RequestEditor();
                    }
                    return true;
                }
            }
            if (EditorLogic.IsRunning() && rootUI != null)
            {
                if (rootUI.GetTopMostMenuItem() == type_gameplayUI)
                {
                    if (CtrlPressed && !ShiftPressed && !AltPressed && Input.GetKeyDown(KeyCode.Z))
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
                                var result = EditorLogic.TrySelectBeltItem(ik)
                                    ? NotificationController.NotificationType.ItemTaken
                                    : NotificationController.NotificationType.InventoryFull;
                                notificationController.MakeNotification(result, targetMP);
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

                    if (CtrlPressed && !ShiftPressed && !AltPressed && EditorLogic.IsSelecting())
                    {
                        bool cut = Input.GetKeyDown(KeyCode.X);
                        if (cut || Input.GetKeyDown(KeyCode.C))
                        {
                            EditorLogic.BeginPlacement(cut);
                            return true;
                        }
                    }

                    EditorLogic.OnMouse();
                }
            }


            return false;
        }

        private static bool helpShownThisSession;
        private static bool isPanning;
        private static Vector3 lastMousePosition;

        // Run every frame, even when a global shortcut consumes a movement key.
        internal static void UpdateCameraAndHelp()
        {
            if (EditorHelp.IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.Escape)) EditorHelp.Close();
                return;
            }

            if (!EditorLogic.IsRunning() || rootUI == null || world == null || kukouriCamera == null ||
                rootUI.GetTopMostMenuItem() != type_gameplayUI)
            {
                isPanning = false;
                return;
            }

            if (!helpShownThisSession || Input.GetKeyDown(KeyCode.F1))
            {
                isPanning = false;
                EditorHelp.Show();
                helpShownThisSession = true;
                return;
            }

            var camera = kukouriCamera.myTransform;
            bool up = Input.GetKey(ConfigData.jumpButtonKeyCode) &&
                !(ConfigData.jumpButtonKeyCode == KeyCode.Space && EditorLogic.IsSelecting());
            bool down = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
            int x = (Input.GetKey(ConfigData.rightButtonKeyCode) ? 1 : 0)
                - (Input.GetKey(ConfigData.leftButtonKeyCode) ? 1 : 0);
            int y = (up ? 1 : 0) - (down ? 1 : 0);
            Vector3 move = Vector3.zero;
            if (x != 0 || y != 0)
            {
                float speed = EditorConfig.CameraSpeed * (ShiftPressed ? EditorConfig.FastMultiplier : 1f);
                move = (camera.right * x + camera.up * y).normalized * (speed * Time.unscaledDeltaTime);
            }

            if (Input.GetMouseButtonDown(2) && !CtrlPressed &&
                (EditorLogic.IsPlacing || !Input.GetMouseButton(0)))
            {
                isPanning = true;
                lastMousePosition = Input.mousePosition;
            }
            if (isPanning)
            {
                var mouse = Input.mousePosition;
                // Pixel displacement already accounts for elapsed time.
                move += (lastMousePosition - mouse) * EditorConfig.PanUnitsPerPixel;
                lastMousePosition = mouse;
                isPanning = Input.GetMouseButton(2);
            }

            if (move.x == 0f && move.y == 0f) return;
            var position = camera.position;
            position.x = Mathf.Clamp(position.x + move.x, world.worldBoundsLeftX, world.worldBoundsRightX);
            position.y = Mathf.Clamp(position.y + move.y, world.worldBoundsBottomY, world.worldBoundsTopY);
            camera.position = position;
        }
    }
}
