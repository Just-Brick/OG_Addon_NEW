using Il2Cpp;
using Il2CppBasicTypes;
using Il2CppKernys.Bson;
using MelonLoader;
using OG_Addon.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Windows.Input;
using UnityEngine;
using static Il2Cpp.PlayerData;
using static Il2Cpp.World;
using static MelonLoader.MelonLogger;
using static OG_Addon.Globals;
using static OG_Addon.WorldEditor.PregeneratedStructure;

namespace OG_Addon.WorldEditor
{
    public static class EditorLogic
    {
        private static bool active;
        private static KukouriCamera editorCamera;
        private static int originalMinZoom;

        internal static bool IsFreeCamera(KukouriCamera camera) =>
            active && editorCamera != null && camera == editorCamera;
        private static bool awaitingEditor;
        private static Vector2i? mapPoint0;
        private static Vector2i mapPoint;
        private static Vector2i sourceStart, sourceEnd, cursorOffset;
        private static int placementTurns;
        private static bool mirrorSourceX;
        private static byte[] placement;
        private static PlacementPreview preview;

        internal static void DrawPlacementPreview(Rect bounds)
        {
            if (IsPlacing && mapPoint0.HasValue && world != null)
                preview?.Draw(world, bounds, mapPoint0.Value, NoOverwrite, placementTurns, mirrorSourceX);
        }
        private static bool cutting;
        public static bool IsPlacing => placement != null;
        public static bool NoOverwrite => IsPlacing && Shortcuts.AltPressed;
        public static bool IsCutting => IsPlacing && cutting;
        private static PlayerData.InventoryKey SelectedTile { get => gameplayUI?.inventoryControl?.GetCurrentSelection() ?? InventoryKey.GetNoneBlockKey(); }
        private static readonly List<InventoryKey> inventorySet = new List<InventoryKey>();
        private static readonly List<InventoryKey> grantedItems = new List<InventoryKey>();
        public sealed class RemoteEditor
        {
            public string Username { get; internal set; }
            public readonly Color SelectionColor;

            internal RemoteEditor(string id)
            {
                uint hash = 2166136261u;
                foreach (char c in id)
                    hash = unchecked((hash ^ c) * 16777619u);
                SelectionColor = Color.HSVToRGB((hash % 360) / 360f, 0.75f, 1f);
            }

            public Vector2i? Cursor;
            public Vector2i? Start;
            public Vector2i? End;
            internal float LastUpdate;
        }

        private static readonly Dictionary<string, RemoteEditor> peers = new Dictionary<string, RemoteEditor>();
        public static IReadOnlyDictionary<string, RemoteEditor> RemoteEditors => peers;
        private static readonly List<string> expired = new List<string>();
        private static Vector2i? sentCursor, sentStart, sentEnd;
        private static float nextUpdate, nextRefresh, nextExpiryCheck;

        public static void ReceivePresence(BSONObject packet)
        {
            if (!active || !packet.ContainsKey("U")) return;
            string id = packet["U"].stringValue;
            bool cursor = packet["ID"].stringValue == "EdiCP";
            if (!packet["E"].boolValue)
            {
                if (cursor) peers.Remove(id);
                else if (peers.TryGetValue(id, out var previous)) previous.Start = previous.End = null;
                return;
            }

            if (!peers.TryGetValue(id, out var peer))
                peers[id] = peer = new RemoteEditor(id);
            string name = packet.ContainsKey("UN") ? packet["UN"].stringValue : null;
            peer.Username = string.IsNullOrWhiteSpace(name) ? $"User#{id}" : name.Replace('\n', ' ').Replace('\r', ' ');
            peer.LastUpdate = Time.realtimeSinceStartup;
            if (cursor) peer.Cursor = new Vector2i(packet);
            else
            {
                peer.Start = new Vector2i(packet["x0"].int32Value, packet["y0"].int32Value);
                peer.End = new Vector2i(packet);
            }
        }

        public static void UpdatePresence()
        {
            if (!active) return;
            float now = Time.realtimeSinceStartup;
            if (now >= nextExpiryCheck)
            {
                nextExpiryCheck = now + EditorConfig.PresenceRefresh;
                expired.Clear();
                foreach (var pair in peers)
                    if (now - pair.Value.LastUpdate >= EditorConfig.PresenceTimeout) expired.Add(pair.Key);
                foreach (var id in expired) peers.Remove(id);
            }

            if (world == null || worldController == null || Camera.main == null || rootUI == null ||
                EditorHelp.IsOpen || rootUI.GetTopMostMenuItem() != Shortcuts.type_gameplayUI ||
                ControllerHelper.eventSystem.IsPointerOverGameObject())
            {
                HideCursor();
                return;
            }

            var cursor = ConvertScreenToGrid(Input.mousePosition);
            if (!world.IsMapPointInWorld(cursor.x, cursor.y))
            {
                HideCursor();
                return;
            }

            var end = IsPlacing ? mapPoint : cursor;
            bool selecting = mapPoint0.HasValue && (IsPlacing || Input.GetMouseButton(0)) &&
                InBounds(mapPoint0.Value, end);
            if (!selecting && sentStart.HasValue)
            {
                Networking.HidePresence(selectionOnly: true);
                sentStart = sentEnd = null;
            }

            if (now < nextUpdate && sentCursor.HasValue && (!selecting || sentStart.HasValue)) return;
            nextUpdate = now + EditorConfig.PresenceCooldown;
            // Periodic snapshots also synchronize editors who joined while the mouse was idle.
            bool refresh = now >= nextRefresh;
            if (refresh) nextRefresh = now + EditorConfig.PresenceRefresh;
            if (refresh || sentCursor != cursor)
            {
                Networking.SendMouseCursorPosition(cursor);
                sentCursor = cursor;
            }
            if (selecting && (refresh || sentStart != mapPoint0 || sentEnd != end))
            {
                Networking.SendSelectionRect(mapPoint0.Value, end);
                sentStart = mapPoint0;
                sentEnd = end;
            }
        }

        private static void HideCursor()
        {
            if (sentCursor.HasValue) Networking.HidePresence(selectionOnly: false);
            sentCursor = sentStart = sentEnd = null;
        }

        #region Change History

        // Change history
        internal static Stack<ICommand> undoStack = new Stack<ICommand>();
        internal static Stack<ICommand> redoStack = new Stack<ICommand>();

        internal interface ICommand
        {
            void Execute();
            void Undo();
            string Description { get; }
        }

        internal class WorldChangeCommand : ICommand
        {
            private byte[] compressedBeforeSnapshot;
            private byte[] compressedAfterSnapshot;
            private Vector2i start;
            private Vector2i end;
            private string description;

            public string Description => description;

            public WorldChangeCommand(Vector2i start, Vector2i end, byte[] compressedBefore, byte[] compressedAfter, string desc)
            {
                this.start = start;
                this.end = end;
                this.compressedBeforeSnapshot = compressedBefore;
                this.compressedAfterSnapshot = compressedAfter;
                this.description = desc;
            }

            public void Execute()
            {
                if (compressedAfterSnapshot != null)
                {
                    Networking.FillAreaWithStructure(start, compressedAfterSnapshot, saveHistory: false);
                    LoadingScreenController.ShowLoading("SAVING_TO_SERVER".Localize());
                }
            }

            public void Undo()
            {
                if (compressedBeforeSnapshot != null)
                {
                    Networking.FillAreaWithStructure(start, compressedBeforeSnapshot, saveHistory: false);
                    LoadingScreenController.ShowLoading("SAVING_TO_SERVER".Localize());
                }
            }
        }
        internal class SingleBlockChangeCommand : ICommand
        {
            private byte[] compressedBeforeSnapshot;
            private byte[] compressedAfterSnapshot;
            private Vector2i position;
            private string description;

            public string Description => description;

            public SingleBlockChangeCommand(Vector2i pos, byte[] compressedBefore, byte[] compressedAfter, string desc)
            {
                this.position = pos;
                this.compressedBeforeSnapshot = compressedBefore;
                this.compressedAfterSnapshot = compressedAfter;
                this.description = desc;
            }

            public void Execute()
            {
                if (compressedAfterSnapshot != null)
                {
                    Networking.FillAreaWithStructure(position, compressedAfterSnapshot, saveHistory: false);
                    LoadingScreenController.ShowLoading("SAVING_TO_SERVER".Localize());
                }
            }

            public void Undo()
            {
                if (compressedBeforeSnapshot != null)
                {
                    Networking.FillAreaWithStructure(position, compressedBeforeSnapshot, saveHistory: false);
                    LoadingScreenController.ShowLoading("SAVING_TO_SERVER".Localize());
                }
            }
        }

        internal const int MAX_UNDO_STEPS = 50;

        public static bool Undo()
        {
            if (undoStack.Count > 0)
            {
                var command = undoStack.Pop();
                command.Undo();
                redoStack.Push(command);

                MelonLogger.Msg($"Undo: {command.Description}");
                return true;
            }
            else
            {
                UI.UI.DoPopupNotification("UNAVAILABLE", "Nothing to Undo");
            }
            return false;
        }

        public static bool Redo()
        {
            if (redoStack.Count > 0)
            {
                var command = redoStack.Pop();
                command.Execute();
                undoStack.Push(command);

                MelonLogger.Msg($"Redo: {command.Description}");
                return true;
            }
            else
            {
                UI.UI.DoPopupNotification("UNAVAILABLE", "Nothing to Redo");
            }
            return false;
        }

        #endregion


        public static bool IsRunning() => active;

        public static bool IsSelecting() => mapPoint0.HasValue;

        internal static void RequestEditor()
        {
            if (active || player == null || kukouriCamera == null) return;
            awaitingEditor = true;
            Networking.SendEditorState(true);
        }

        internal static void OnEditorApproved()
        {
            if (!awaitingEditor || active) return;
            awaitingEditor = false;
            if (player == null || kukouriCamera == null || gameplayUI == null)
            {
                Networking.SendEditorState(false);
                return;
            }

            editorCamera = kukouriCamera;
            originalMinZoom = editorCamera.minZoom;
            editorCamera.minZoom = 1;

            player.gameObject.SetActive(false);
            gameplayUI.battleBorder.gameObject.SetActive(true);
            active = true;

            for (int i = 0; i < inventorySet.Count; i++)
            {
                var item = inventorySet[i];
                if (playerData.IsItemAvailable(item))
                    inventorySet.RemoveAt(i--);
                else if (!TryGrantBlock(item))
                    break;
            }
        }

        public static void QuitEditor(bool remote = false)
        {
            awaitingEditor = false;
            if (remote)
            {
                undoStack.Clear();
                redoStack.Clear();
            }
            if (!active) return;
            if (!remote) Networking.SendEditorState(false);
            // Release the camera before ForceUpdatePosition reattaches it to the player.
            if (editorCamera != null)
                editorCamera.minZoom = originalMinZoom;
            editorCamera = null;
            EditorHelp.ClearWorld();
            peers.Clear();
            sentCursor = sentStart = sentEnd = null;
            CancelSelection();

            if (player != null && kukouriCamera != null && gameplayUI != null)
            {
                player.gameObject.SetActive(true);
                kukouriCamera.myTransform.position = player.currentPlayerPosition;
                kukouriCamera.ForceUpdatePosition(true);
                kukouriCamera.CheckCameraBounds();
                gameplayUI.battleBorder.gameObject.SetActive(false);
            }
            if (playerData != null)
                grantedItems.ForEach(item => playerData.RemoveItemFromInventory(item));
            grantedItems.Clear();

            if (rootUI != null && rootUI.GetTopMostMenuItem() == Shortcuts.type_placeOrder)
            {
                UnityEngine.Object.FindObjectOfType<AuctionHousePlaceOrderUI>()?.HideMenu(true);
            }

            active = false;
        }

        private static void CancelSelection()
        {
            placementTurns = 0;
            mirrorSourceX = false;
            placement = null;
            preview = null;
            mapPoint0 = null;
        }

        private static bool InBounds(Vector2i start, Vector2i end) =>
            world.IsMapPointInWorld(start.x, start.y) && world.IsMapPointInWorld(end.x, end.y);

        private static void RejectPlacement()
        {
            CancelSelection();
            UI.UI.DoPopupNotification("WORLD EDITOR", "Selection exceeds world boundaries.");
        }

        public static void BeginPlacement(bool cut)
        {
            if (!IsSelecting() || IsPlacing) return;

            var cursor = ConvertScreenToGrid(Input.mousePosition);
            mapPoint = cursor;
            NormalizeSelection();
            sourceStart = mapPoint0.Value;
            sourceEnd = mapPoint;
            if (!InBounds(sourceStart, sourceEnd))
            {
                RejectPlacement();
                return;
            }
            
            cursorOffset = new Vector2i(cursor.x - sourceStart.x, cursor.y - sourceStart.y);
            cutting = cut;
            var snapshot = Capture(world, sourceStart, sourceEnd);
            placement = snapshot.GetBytesCompressed();
            preview = new PlacementPreview(snapshot, sourceStart, cut);
        }

        private static void UpdatePlacement()
        {
            if (Input.GetMouseButtonDown(1))
            {
                CancelSelection();
                return;
            }

            var cursor = ConvertScreenToGrid(Input.mousePosition);
            int spanX = sourceEnd.x - sourceStart.x;
            int spanY = sourceEnd.y - sourceStart.y;
            if ((placementTurns & 1) != 0) (spanX, spanY) = (spanY, spanX);
            if (Input.GetKeyDown(KeyCode.Space))
            {
                // In map coordinates Y increases upwards. Keep the grabbed tile under the cursor.
                cursorOffset = new Vector2i(cursorOffset.y, spanX - cursorOffset.x);
                (spanX, spanY) = (spanY, spanX);
                placementTurns = (placementTurns + 1) % 4;
            }
            if (!Shortcuts.CtrlPressed)
            {
                if (Input.GetKeyDown(KeyCode.X)) MirrorPlacement(true, spanX, spanY);
                if (Input.GetKeyDown(KeyCode.Y)) MirrorPlacement(false, spanX, spanY);
            }
            var start = new Vector2i(cursor.x - cursorOffset.x, cursor.y - cursorOffset.y);
            mapPoint0 = start;
            mapPoint = new Vector2i(start.x + spanX, start.y + spanY);
            if (!Input.GetMouseButtonDown(0) || ControllerHelper.eventSystem.IsPointerOverGameObject())
                return;

            if (!InBounds(start, mapPoint))
            {
                RejectPlacement();
                return;
            }

            if (start != sourceStart || placementTurns != 0 || mirrorSourceX)
            {
                Networking.FillAreaWithStructure(start, placement, saveHistory: true, source: sourceStart, cut: cutting, allowOverride: !NoOverwrite, turns: placementTurns, mirrorX: mirrorSourceX);
                LoadingScreenController.ShowLoading("SAVING_TO_SERVER".Localize());
            }
            CancelSelection();
        }

        private static void MirrorPlacement(bool horizontal, int spanX, int spanY)
        {
            cursorOffset = horizontal ? new Vector2i(spanX - cursorOffset.x, cursorOffset.y) : new Vector2i(cursorOffset.x, spanY - cursorOffset.y);

            // Store one source-space X reflection followed by rotation. Odd turns
            // swap screen axes, and reflecting Y equals reflecting X plus 180 degrees.
            bool swapAxes = (placementTurns & 1) != 0;
            if (horizontal == swapAxes) placementTurns = (placementTurns + 2) % 4;
            mirrorSourceX = !mirrorSourceX;
        }

        public static void OnMouse()
        {
            if (IsPlacing)
            {
                UpdatePlacement();
                return;
            }

            if (IsSelecting() && Input.GetKeyDown(KeyCode.Space) &&
                (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
            {
                var pivot = ConvertScreenToGrid(Input.mousePosition);
                var corner = mapPoint0.Value;
                mapPoint0 = new Vector2i(pivot.x + (corner.y - pivot.y), pivot.y - (corner.x - pivot.x));
            }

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
                case WorldController.SelectedTool.SetBlockWiringLayer:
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
            if (!InBounds(mapPoint0.Value, mapPoint))
            {
                RejectPlacement();
                return;
            }

            var layer = ConvertItemTypeToLayerType(SelectedTile.itemType);
            if (!CanPlaceTiles() || !IsSupportedLayer(layer))
            {
                return;
            }

            byte[] beforeSnapshot = PregeneratedStructure.SnapshotFromWorld(world, mapPoint0.Value, mapPoint);

            bool isFirstBlockWiring = world.GetBlockWiringType(mapPoint0.Value) > 0;
            bool isHoldingWiringTool = WiringConfigData.IsBlockWiringTool(player.GetTopArmBlockType());

            Networking.FillAreaWithTiles(SelectedTile, mapPoint0.Value, mapPoint, layer == LayerType.Wiring || (isFirstBlockWiring && isHoldingWiringTool));
            mapPoint0 = null;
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
            int minX = Math.Min(mapPoint0.Value.x, mapPoint.x);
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
            InventoryItemType.BlockWiring => LayerType.Wiring,
            _ => LayerType.Block
        };

        private static bool CanPlaceTiles()
        {
            LayerType layer = ConvertItemTypeToLayerType(SelectedTile.itemType);
            return SelectedTile != null && IsTilePlaceable(mapPoint0.Value.x, mapPoint0.Value.y, layer, SelectedTile.blockType);
        }
         



        public static bool SupportedItemType(InventoryItemType ItemType) =>
            ItemType == InventoryItemType.Block || ItemType == InventoryItemType.BlockBackground || ItemType == InventoryItemType.BlockWater || ItemType == InventoryItemType.BlockWiring;

        private static bool IsSupportedLayer(LayerType layer) =>
            layer == LayerType.Block || layer == LayerType.Background || layer == LayerType.Water || layer == LayerType.Wiring;

        public static Rect GetSelectionScreenRect()
        {
            if (!IsSelecting()) return default;

            Vector2i start = mapPoint0.Value;
            Vector2i end = IsPlacing ? mapPoint : ConvertScreenToGrid(Input.mousePosition);

            return GetSelectionScreenRect(start, end);
        }

        public static Rect GetSelectionScreenRect(Vector2i start, Vector2i end)
        {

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
            Vector3 worldBL = new Vector3(minX * tileX, minY * tileY, 0f); // left bottom corner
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

            Vector2i end = IsPlacing ? mapPoint : ConvertScreenToGrid(Input.mousePosition);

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

        internal static void ClearSelectedBlocks()
        {
            inventorySet.Clear();
            grantedItems.Clear();
        }

        private static bool TryGrantBlock(InventoryKey ik)
        {
            if (playerData.GetCurrentFreeSlotsCount() < 1) return false;
            playerData.AddItemToInventory(ik, InventoryDataFactory.SpawnDataClassForEnum(ik.blockType));
            if (!playerData.IsItemAvailable(ik)) return false;
            grantedItems.AddIfNotContain(ik);
            return true;
        }

        internal static bool TrySelectBeltItem(InventoryKey ik)
        {
            if (!playerData.IsItemAvailable(ik))
            {
                if (!TryGrantBlock(ik)) return false;
                inventorySet.AddIfNotContain(ik);
            }
            gameplayUI.inventoryControl?.SelectFromInventory(ik);
            ControllerHelper.beltControl.SelectFromBelt(ik);
            return true;
        }
    }
}
