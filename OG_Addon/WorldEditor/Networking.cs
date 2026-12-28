using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Il2CppBasicTypes;
using Il2Cpp;
using OG_Addon;
using Il2CppKernys.Bson;
using OG_Addon.Extensions;
using static OG_Addon.Globals;
using static MelonLoader.MelonLogger;

namespace OG_Addon.WorldEditor
{
    public class Networking
    {
        public static void SendEditorState(bool enabled)
        {
            OutgoingMessages.AddOneMessageToList(new BSONObject()
            {
                ["ID"] = "EditorOpened",
                ["ack"] = true,
                ["E"] = enabled
            });
        }

        /// <param name="tile">Item to place or GetNoneBlockKey()</param>
        /// <param name="mapPoint0">Area start point</param>
        /// <param name="mapPoint">Area end point</param>
        public static void FillAreaWithTiles(PlayerData.InventoryKey tile, Vector2i mapPoint0, Vector2i mapPoint, bool isWiringLayer)
        {
            OutgoingMessages.AddOneMessageToList(new BSONObject()
            {
                ["ID"] = "EdiFA",
                ["x0"] = mapPoint0.x,
                ["y0"] = mapPoint0.y,
                ["x"] = mapPoint.x,
                ["y"] = mapPoint.y,
                [NetStrings.InventoryKey] = tile.ToInt(),
                ["Wi"] = isWiringLayer
            });
        }

        public static void FillAreaWithStructure(Vector2i mapPoint0, byte[] snapshotCompressed, bool saveHistory, Vector2i? source = null, bool cut = false, bool allowOverride = true, int turns = 0, bool mirrorX = false)
        {
            var packet = new BSONObject()
            {
                ["ID"] = "EdiFS",
                ["SH"] = saveHistory,
                ["x0"] = mapPoint0.x,
                ["y0"] = mapPoint0.y,
                ["W"] = new BSONValue(snapshotCompressed),
                ["CO"] = allowOverride
            };
            if (source.HasValue)
            {
                packet["srcX"] = source.Value.x;
                packet["srcY"] = source.Value.y;
                packet["cut"] = cut;
                if (turns != 0) packet["rot"] = turns;
                if (mirrorX) packet["mirrorX"] = true;
            }
            OutgoingMessages.AddOneMessageToList(packet);
        }

        public static void SendSelectionRect(Vector2i start, Vector2i end)
        {
            OutgoingMessages.AddOneMessageToList(new BSONObject()
            {
                ["ID"] = "EdiSSR", ["E"] = true,
                ["x0"] = start.x, ["y0"] = start.y,
                ["x"] = end.x, ["y"] = end.y
            });
        }

        public static void SendMouseCursorPosition(Vector2i point)
        {
            var packet = new BSONObject { ["ID"] = "EdiCP", ["E"] = true };
            point.StoreToBSON(packet);
            OutgoingMessages.AddOneMessageToList(packet);
        }

        public static void HidePresence(bool selectionOnly)
        {
            OutgoingMessages.AddOneMessageToList(new BSONObject
            {
                ["ID"] = selectionOnly ? "EdiSSR" : "EdiCP", ["E"] = false
            });
        }
    }
}
