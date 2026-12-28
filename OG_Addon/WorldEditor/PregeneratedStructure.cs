using Il2Cpp;
using Il2CppBasicTypes;
using Il2CppKernys.Bson;
using System;
using UnityEngine;
using static Il2Cpp.PlayerData;

namespace OG_Addon.WorldEditor
{
    public class PregeneratedStructure
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public StoredTileData[][] TileData { get; private set; }

        public string fileName = string.Empty;

        public PregeneratedStructure(int width, int height)
        {
            TileData = new StoredTileData[width][];
            for (int i = 0; i < width; i++)
            {
                TileData[i] = new StoredTileData[height];
            }
            this.Width = width;
            this.Height = height;
        }

        public PregeneratedStructure(byte[] buf)
        {
            var bson = SimpleBSON.Load(buf);

            Height = bson["Height"];
            Width = bson["Width"];

            TileData = new StoredTileData[Width][];
            for (int i = 0; i < Width; i++)
            {
                TileData[i] = new StoredTileData[Height];
            }

            var tileData = bson["TileData"];

            for (int i = 0; i < Width; i++)
                for (int j = 0; j < Height; j++)
                {
                    var tileBson = tileData[i][j].Cast<BSONObject>();
                    TileData[i][j] = new StoredTileData()
                    {
                        BlockType = (World.BlockType)tileBson["BlockType"].int32Value,
                        BackgroundType = (World.BlockType)tileBson["BackgroundType"].int32Value,
                        WaterType = (World.BlockType)tileBson["WaterType"].int32Value,
                        WiringType = (World.BlockType)tileBson["WiringType"].int32Value,
                        SeedData = tileBson.ContainsKey("SeedData") && tileBson["SeedData"].valueType != BSONValue.ValueType.None
                            ? new SeedData(tileBson["SeedData"].Cast<BSONObject>()) : null,
                        BlockBase = tileBson["BlockBase"].valueType == BSONValue.ValueType.None ? null : LoadWorldItemBaseFromBson(tileBson["BlockBase"].Cast<BSONObject>())
                    };
                }
        }

        public static byte[] SnapshotFromWorld(World world, Vector2i start, Vector2i end) => Capture(world, start, end).GetBytes();

        internal static PregeneratedStructure Capture(World world, Vector2i start, Vector2i end)
        {
            int minX = Math.Min(start.x, end.x);
            int minY = Math.Min(start.y, end.y);
            int maxX = Math.Max(start.x, end.x);
            int maxY = Math.Max(start.y, end.y);

            int width = maxX - minX + 1;
            int height = maxY - minY + 1;

            PregeneratedStructure structure = new PregeneratedStructure(width, height);

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    int worldX = minX + x;
                    int worldY = minY + y;
                    if (IsPositionValid(world, worldX, worldY))
                    {
                        var itemData = world.GetWorldItemData(worldX, worldY);

                        structure.TileData[x][y] = new PregeneratedStructure.StoredTileData
                        {
                            BlockType = world.GetBlockType(worldX, worldY),
                            BackgroundType = world.GetBlockBackgroundType(worldX, worldY),
                            WaterType = world.GetBlockWaterType(worldX, worldY),
                            WiringType = world.GetBlockWiringType(worldX, worldY),
                            SeedData = world.GetSeedDataAt(worldX, worldY),
                            BlockBase = itemData!
                        };
                    }
                    else
                    {
                        structure.TileData[x][y] = new StoredTileData();
                    }
                }
            }


            return structure;
        }

        public static PregeneratedStructure CreateFillStructure(World world, InventoryKey tile, Vector2i start, Vector2i end)
        {
            int minX = Mathf.Min(start.x, end.x);
            int minY = Mathf.Min(start.y, end.y);
            int maxX = Mathf.Max(start.x, end.x);
            int maxY = Mathf.Max(start.y, end.y);

            int width = maxX - minX + 1;
            int height = maxY - minY + 1;

            var structure = new PregeneratedStructure(width, height);
            var layer = EditorLogic.ConvertItemTypeToLayerType(tile.itemType);

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    var tileData = new StoredTileData();

                    switch (layer)
                    {
                        case World.LayerType.Block:
                            tileData.BlockType = tile.blockType;
                            break;
                        case World.LayerType.Background:
                            tileData.BackgroundType = tile.blockType;
                            break;
                        case World.LayerType.Water:
                            tileData.WaterType = tile.blockType;
                            break;
                        case World.LayerType.Wiring:
                            tileData.WiringType = tile.blockType;
                            break;
                    }

                    structure.TileData[x][y] = tileData;
                }
            }

            return structure;
        }

        private static bool IsPositionValid(World world, int x, int y)
        {
            return world.IsMapPointInWorld(x, y);
        }

        public BSONObject GetAsBson()
        {
            var bson = new BSONObject();
            bson["Width"] = Width;
            bson["Height"] = Height;

            var tileDataArray = new BSONArray();

            for (int i = 0; i < Width; i++)
            {
                var columnArray = new BSONArray();
                for (int j = 0; j < Height; j++)
                {
                    var tile = TileData[i][j];
                    var tileBson = new BSONObject
                    {
                        ["BlockType"] = (int)tile.BlockType,
                        ["BackgroundType"] = (int)tile.BackgroundType,
                        ["WaterType"] = (int)tile.WaterType,
                        ["WiringType"] = (int)tile.WiringType,
                        ["BlockBase"] = tile.BlockBase?.GetAsBSON() ?? new BSONValue()
                    };
                    if (tile.SeedData != null)
                        tileBson["SeedData"] = tile.SeedData.GetAsBSON();
                    columnArray.Add(tileBson);
                }
                tileDataArray.Add(columnArray);
            }

            bson["TileData"] = tileDataArray;
            return bson;
        }

        public byte[] GetBytes() => SimpleBSON.Dump(GetAsBson());
        public byte[] GetBytesCompressed() => LZMAtools.CompressByteArrayToLZMAByteArray(GetBytes(), LZMAtools.LZMADictionarySize.Dict512KiB);

        public static WorldItemBase LoadWorldItemBaseFromBson(BSONObject bson)
        {
            var blockTypeViaClass = (World.BlockType)bson[WorldItemBase.classKey].int32Value;
            WorldItemBase worldItemBase = DataFactory.SpawnDataClassForEnum(blockTypeViaClass);
            worldItemBase?.SetViaBSON(bson);
            return worldItemBase;
        }


        public class StoredTileData
        {
            public World.BlockType BlockType { get; set; } = World.BlockType.None;
            public World.BlockType BackgroundType { get; set; } = World.BlockType.None;
            public World.BlockType WaterType { get; set; } = World.BlockType.None;
            public World.BlockType WiringType { get; set; } = World.BlockType.None;
            public SeedData SeedData { get; set; } = null!;
            public WorldItemBase BlockBase { get; set; } = null!;
            public WiringItemBase WiringBase { get; set; } = null!;
        }
    }
}
