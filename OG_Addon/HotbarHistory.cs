using System.Collections.Generic;
using Il2Cpp;
using OG_Addon.WorldEditor;
using UnityEngine;
using static OG_Addon.Globals;
using InventoryKey = Il2Cpp.PlayerData.InventoryKey;

namespace OG_Addon
{
    internal static class HotbarHistory
    {
        private const int Capacity = 20;
        private static readonly List<InventoryKey> blocks = new List<InventoryKey>(Capacity + 1);
        private static int cursor = -1;

        private static bool Same(InventoryKey a, InventoryKey b) =>
            a.blockType == b.blockType && a.itemType == b.itemType;

        internal static void Clear()
        {
            blocks.Clear();
            cursor = -1;
        }

        internal static void Update()
        {
            if (worldController == null || gameplayUI == null || playerData == null) return;

            // Read the actual belt slot, including choices made by the editor's picker.
            var current = playerData.beltItem1;
            bool onBlock = current.blockType != World.BlockType.None &&
                EditorLogic.SupportedItemType(current.itemType);
            if (onBlock && (cursor < 0 || !Same(blocks[cursor], current)) && playerData.GetCount(current) > 0)
            {
                for (int i = 0; i < blocks.Count; i++)
                {
                    if (!Same(blocks[i], current)) continue;
                    blocks.RemoveAt(i);
                    break;
                }
                blocks.Insert(0, current);
                if (blocks.Count > Capacity) blocks.RemoveAt(Capacity);
                cursor = 0;
            }

            int step = Input.GetMouseButtonDown(3) ? 1 : Input.GetMouseButtonDown(4) ? -1 : 0;
            if (step == 0 || cursor < 0 || rootUI == null ||
                rootUI.GetTopMostMenuItem() != Shortcuts.type_gameplayUI ||
                LoadingScreenController.instance.IsLoading() || InventoryControl.IsTradeOpen()) return;

            var inventory = gameplayUI.inventoryControl;
            var belt = ControllerHelper.beltControl;
            if (inventory == null || belt == null || inventory.IsTradeOverlayOpen() ||
                !inventory.IsBeltButtonPressAllowed()) return;

            // A seed or other non-block item is outside the block history.
            int first = !onBlock && step > 0 ? cursor : cursor + step;
            for (int i = first; i >= 0 && i < blocks.Count; i += step)
            {
                var item = blocks[i];
                if (playerData.GetCount(item) <= 0) continue;

                // Do not call TrySelectBeltItem: history must never grant missing items.
                inventory.SelectFromInventory(item);
                belt.SelectFromBelt(item);
                if (Same(playerData.beltItem1, item)) cursor = i;
                return;
            }
        }
    }
}
