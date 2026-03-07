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
        public static void SendAdminOpenedEditor(bool enabled)
        {
            OutgoingMessages.AddOneMessageToList(new BSONObject()
            {
                ["ID"] = "EditorOpened",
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

        public static void FillAreaWithStructure(Vector2i mapPoint0, byte[] snapshotCompressed)
        {
            OutgoingMessages.AddOneMessageToList(new BSONObject()
            {
                ["ID"] = "EdiFS",
                ["x0"] = mapPoint0.x,
                ["y0"] = mapPoint0.y,
                ["W"] = new BSONValue(snapshotCompressed),
                ["CO"] = true // can overwrite blocks
            });
        }

        public static void SendSelectionRect(World.BlockType tile, Vector2i mapPoint0, Vector2i mapPoint)
        {
            OutgoingMessages.AddIfDoesNotContain(new BSONObject()
            {
                ["ID"] = "EdiSSR",
                ["x0"] = mapPoint0.x,
                ["y0"] = mapPoint0.y,
                ["x"] = mapPoint.x,
                ["y"] = mapPoint.y,
                [NetStrings.BlockType] = (int)tile
            });
        }

        public static void SendMouseCursorPosition(Vector2i mapPoint) // for the future (co-op editing)
        {
            BSONObject bson = new BSONObject() { ["ID"] = "EdiCP" };
            mapPoint.StoreToBSON(bson);
            OutgoingMessages.AddOneMessageToList(bson);
        }
    }
}
