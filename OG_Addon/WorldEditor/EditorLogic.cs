using System;
using Il2Cpp;
using static OG_Addon.Globals;
using static MelonLoader.MelonLogger;
using UnityEngine;
using Il2CppBasicTypes;
using OG_Addon.Extensions;
using MelonLoader;
using static Il2Cpp.World;
using static Il2Cpp.PlayerData;
using System.Reflection.Emit;
using Il2CppKernys.Bson;
using System.Collections.Generic;

namespace OG_Addon.WorldEditor
{
    public static class EditorLogic
    {
        private static bool active;
        private static bool originalGhostModeState;
        private static Vector2i? mapPoint0;
        private static Vector2i mapPoint;
        private static Vector2i lastSelectedPos;
        private static PlayerData.InventoryKey SelectedTile { get => gameplayUI?.inventoryControl?.GetCurrentSelection() ?? InventoryKey.GetNoneBlockKey(); }
        private static List<InventoryKey> inventorySet = new List<InventoryKey>();
        private static DateTime lastSelectionBroadcast;

        public static bool IsRunning() => active;

        public static bool IsSelecting() => mapPoint0.HasValue;

        public static void RunEditor()
        {
            if (active || player == null) return;

            player.gameObject.SetActive(false);
            gameplayUI.battleBorder.gameObject.SetActive(true);
            active = true;
            Networking.SendAdminOpenedEditor(true);
            originalGhostModeState = playerData.IsAdminOnGhostMode();

            if (!originalGhostModeState)
            {
                playerData.SetAdminWantsToGoGhostMode(true);
                OutgoingMessages.SetAdminWantsToGoGhostMode(true);
            }

            for (int i = 0; i < inventorySet.Count; i++)    
            {
                var item = inventorySet[i];
                if (playerData.GetCurrentFreeSlotsCount() < 1)
                    break;

                if (playerData.IsItemAvailable(item))
                    inventorySet.RemoveAt(i--);
                else
                    playerData.AddItemToInventory(item, InventoryDataFactory.SpawnDataClassForEnum(item.blockType));
            }
        }

        public static void QuitEditor()
        {
            if (!active) return;

            if (player != null && kukouriCamera != null && gameplayUI != null)
            {
                player.gameObject.SetActive(true);
                kukouriCamera.myTransform.position = player.currentPlayerPosition;
                kukouriCamera.ForceUpdatePosition(true);
                kukouriCamera.CheckCameraBounds();
                gameplayUI.battleBorder.gameObject.SetActive(false);
                Networking.SendAdminOpenedEditor(false);
                mapPoint0 = null;

                if (playerData.IsAdminOnGhostMode() != originalGhostModeState)
                {
                    playerData.SetAdminWantsToGoGhostMode(false);
                    OutgoingMessages.SetAdminWantsToGoGhostMode(false);
                }
            }
            inventorySet.ForEach(item => playerData.RemoveItemFromInventory(item));

            if (rootUI.GetTopMostMenuItem() == Shortcuts.type_placeOrder)
            {
                UnityEngine.Object.FindObjectOfType<AuctionHousePlaceOrderUI>()?.HideMenu(true);
            }

            active = false;
        }

        public static void OnMouse()
        {
            if (Input.GetMouseButtonDown(0))
                HandleMouseDown();
            else if (Input.GetMouseButtonUp(0))
                HandleMouseUp();
            else if (Input.GetMouseButtonDown(1))
            {
                mapPoint0 = null;
                if (!ControllerHelper.eventSystem.IsPointerOverGameObject())
                {
                    Vector3 wPos = ControllerHelper.mainCamera.ScreenToWorldPoint(Input.mousePosition);
                    player.ToolWrenchAction(wPos, wPos.ToMapPoint());
                }
            }
            else if (Input.GetMouseButton(0))
                HandleMouseLeft();
            else
                Shortcuts.HandleCameraPanning();
        }

        private static void HandleMouseDown()
        {
            if (ControllerHelper.eventSystem.IsPointerOverGameObject())
            {
                mapPoint0 = null;
                return;
            }
            Vector2i touchMapPoint = ConvertScreenToGrid(Input.mousePosition);
            switch (worldController.selectedTool)
            {
                case WorldController.SelectedTool.Fist:
                case WorldController.SelectedTool.None:
                case WorldController.SelectedTool.SetBlockLayer:
                case WorldController.SelectedTool.SetBlockBackgroundLayer:
                case WorldController.SelectedTool.SetBlockWaterLayer:
                    {
                        mapPoint0 = touchMapPoint;
                        if (!SupportedItemType(SelectedTile.itemType))
                        {
                            //Msg($"[ERROR] {selectedTile.itemType} Not Placeable!");
                            return;
                        }

                        mapPoint0 = ConvertScreenToGrid(Input.mousePosition);
                    }
                    break;
                case WorldController.SelectedTool.ToolWrench:
                    {
                        player.wrenchTouchIsDone = true;
                        player.ToolWrenchAction(Camera.main.ScreenToWorldPoint(Input.mousePosition), touchMapPoint);
                    }
                    break;
            }
        }

        private static void HandleMouseUp()
        {
            if (!IsSelecting()) return;

            mapPoint = ConvertScreenToGrid(Input.mousePosition);
            //NormalizeSelection();

            if (!CanPlaceTiles() || !IsSupportedLayer(ConvertItemTypeToLayerType(SelectedTile.itemType)))
            {
                return;
            }

            Networking.FillAreaWithTiles(SelectedTile, mapPoint0.Value, mapPoint);
            mapPoint0 = null;
        }

        static void HandleMouseLeft()
        {
            if (!IsSelecting()) return;
            Vector2i buf = ConvertScreenToGrid(Input.mousePosition);
            
            if (lastSelectedPos != buf && DateTime.Now.Subtract(lastSelectionBroadcast).TotalSeconds > Config.SendSelectionRectCooldown)
            {
                lastSelectedPos = buf;
                lastSelectionBroadcast = DateTime.Now;
                Networking.SendSelectionRect(SelectedTile.blockType, mapPoint0.Value, buf);
            }
        }

        private static bool IsTilePlaceable(int x, int y, LayerType layer, World.BlockType blockType)
        {
            if (!world.IsMapPointInWorld(x, y))
            {
                return false;
            }
            return true;
            //return blockType == BlockType.None || IsLayerEmpty(x, y, layer) && blockType != 0;
        }

        private static bool IsLayerEmpty(int x, int y, LayerType layer)
        {
            return layer switch
            {
                LayerType.Block => world.GetBlockType(x, y) == 0,
                LayerType.Background => true,
                LayerType.Water => world.GetBlockWaterType(x, y) != 0 || ConfigData.CanBlockBeBehindWater(world.GetBlockType(x, y)),
                _ => false
            };
        }


        private static Vector2i ConvertScreenToGrid(Vector3 screenPosition)
        {
            Vector3 worldPosition = Camera.main.ScreenToWorldPoint(screenPosition);
            return Globals.worldController.ConvertWorldPointToMapPoint(worldPosition);
        }

        private static void NormalizeSelection()
        {
            int minX = Math.Min(mapPoint0.Value.x, mapPoint.x); ;
            int minY = Math.Min(mapPoint0.Value.y, mapPoint.y);
            int maxX = Math.Max(mapPoint0.Value.x, mapPoint.x);
            int maxY = Math.Max(mapPoint0.Value.y, mapPoint.y);
            mapPoint0 = new Vector2i(minX, minY);
            mapPoint = new Vector2i(maxX, maxY);
        }

        public static LayerType ConvertItemTypeToLayerType(InventoryItemType itemType) =>
        itemType switch
        {
            InventoryItemType.Block => LayerType.Block,
            InventoryItemType.BlockBackground => LayerType.Background,
            InventoryItemType.BlockWater => LayerType.Water,
            _ => LayerType.Block
        };

        private static bool CanPlaceTiles() =>
         SelectedTile != null &&
         IsTilePlaceable(mapPoint0.Value.x, mapPoint0.Value.y, ConvertItemTypeToLayerType(SelectedTile.itemType), SelectedTile.blockType);



        public static bool SupportedItemType(InventoryItemType ItemType) =>
            ItemType == InventoryItemType.Block || ItemType == InventoryItemType.BlockBackground || ItemType == InventoryItemType.BlockWater;

        private static bool IsSupportedLayer(LayerType layer) =>
            layer == LayerType.Block || layer == LayerType.Background || layer == LayerType.Water;

        public static Rect GetSelectionScreenRect()
        {
            if (!IsSelecting()) return default;

            Vector2i start = mapPoint0.Value;
            Vector3 worldEnd = ControllerHelper.mainCamera.ScreenToWorldPoint(Input.mousePosition);
            Vector2i end = worldEnd.ToMapPoint();

            return GetSelectionScreenRect(start, end);
        }

        public static Rect GetSelectionScreenRect(Vector2i start, Vector2i end)
        {
            if (!IsSelecting()) return default;

            float tileX = ConfigData.tileSizeX;
            float tileY = ConfigData.tileSizeY;
            float halfX = ConfigData.tileSizeX / 2;
            float halfY = ConfigData.tileSizeY / 2;

            // min/max mapPoints
            int minX = Mathf.Min(start.x, end.x);
            int maxX = Mathf.Max(start.x, end.x);
            int minY = Mathf.Min(start.y, end.y);
            int maxY = Mathf.Max(start.y, end.y);

            // getting exact selection borders:
            Vector3 worldBL = new Vector3(minX * tileX, minY * tileY, 0f);                // left bottom corner
            Vector3 worldTR = new Vector3((maxX + 1) * tileX, (maxY + 1) * tileY, 0f);    // right upper corner
            // normalize corners
            worldBL.x -= halfX;
            worldTR.x -= halfX;
            worldBL.y -= halfY;
            worldTR.y -= halfY;

            // to screen
            Vector3 screenBL = ControllerHelper.mainCamera.WorldToScreenPoint(worldBL);
            Vector3 screenTR = ControllerHelper.mainCamera.WorldToScreenPoint(worldTR);

            // Inverse Y for OnGui()
            float x = Mathf.Min(screenBL.x, screenTR.x);
            float y = Screen.height - Mathf.Max(screenBL.y, screenTR.y);
            float width = Mathf.Abs(screenTR.x - screenBL.x);
            float height = Mathf.Abs(screenTR.y - screenBL.y);

            return new Rect(x, y, width, height);
        }

        public static List<Vector2i> GetSelectedMapPoints()
        {
            if (!IsSelecting()) return new List<Vector2i>();

            Vector2i start = mapPoint0.Value;

            Vector3 worldEnd = ControllerHelper.mainCamera.ScreenToWorldPoint(Input.mousePosition);
            Vector2i end = worldEnd.ToMapPoint();

            int minX = Mathf.Min(start.x, end.x);
            int maxX = Mathf.Max(start.x, end.x);
            int minY = Mathf.Min(start.y, end.y);
            int maxY = Mathf.Max(start.y, end.y);

            List<Vector2i> selectedPoints = new List<Vector2i>();
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    selectedPoints.Add(new Vector2i(x, y));
                }
            }

            return selectedPoints;
        }

        public static void SelectBeltItem(InventoryKey ik, bool validateInventory)
        {
            gameplayUI.inventoryControl?.SelectFromInventory(ik);
            ControllerHelper.beltControl.SelectFromBelt(ik);
            if (!validateInventory || !playerData.IsItemAvailable(ik))
                inventorySet.AddIfNotContain(ik);
        }




    }
}
