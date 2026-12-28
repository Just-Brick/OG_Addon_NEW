using System.Collections.Generic;
using Il2Cpp;
using Il2CppBasicTypes;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using SpriteKey = System.ValueTuple<Il2Cpp.World.BlockType, Il2Cpp.BlockDirection, bool, Il2Cpp.World.BlockType>;
using BlockType = Il2Cpp.World.BlockType;

namespace OG_Addon.WorldEditor
{
    internal sealed class PlacementPreview
    {
        private readonly PregeneratedStructure structure;
        private readonly Vector2i source;
        private readonly bool cut;
        // The generated GUI wrapper uses initobj on a boxed IL2CPP value type.
        // Construct the box explicitly and reuse it for all atlas regions.
        private readonly Internal_DrawTextureArguments drawArgs = new Internal_DrawTextureArguments
        {
            leftBorder = 0, rightBorder = 0, topBorder = 0, bottomBorder = 0,
            borderWidths = default, cornerRadiuses = default, smoothCorners = false, pass = 0,
            leftBorderColor = Color.white, rightBorderColor = Color.white,
            topBorderColor = Color.white, bottomBorderColor = Color.white
        };

        private const float Opacity = 0.58f;
        private struct Frame
        {
            public Texture2D Texture;
            public Rect UV;
            public Rect LocalRect;
            public Color Tint;
        }

        private readonly float tileWidth = ConfigData.tileSizeX;
        private readonly float tileHeight = ConfigData.tileSizeY;
        private int overhang;
        private readonly Frame[] backgrounds, blocks, water, wiring;
        private readonly Dictionary<SpriteKey, Frame> fallback = new Dictionary<SpriteKey, Frame>();

        internal PlacementPreview(PregeneratedStructure structure, Vector2i source, bool cut)
        {
            this.structure = structure;
            this.source = source;
            this.cut = cut;

            var controller = Globals.worldController;
            if (controller == null) return;

            // GetValue(params int[]) would allocate a native array for every cell.
            var indices = new Il2CppStructArray<int>(2);
            var atlas = new Dictionary<int, Frame>();
            backgrounds = Capture(controller.blockBackgroundSpriteRenderers, t => t.BackgroundType);
            blocks = Capture(controller.blockSpriteRenderers, t => t.BlockType);
            water = Capture(controller.blockWaterSpriteRenderers, t => t.WaterType);
            wiring = Capture(controller.blockWiringSpriteRenderers, t => t.WiringType);

            Frame[] Capture(Il2CppObjectBase raw, System.Func<PregeneratedStructure.StoredTileData, BlockType> layer)
            {
                Frame[] frames = null;
                try
                {
                    var array = raw?.TryCast<Il2CppSystem.Array>();
                    if (array == null || array.Rank != 2) return null;
                    int width = Mathf.Min(structure.Width, array.GetLength(0) - source.x);
                    int height = Mathf.Min(structure.Height, array.GetLength(1) - source.y);
                    for (int x = 0; x < width; x++)
                    {
                        indices[0] = source.x + x;
                        for (int y = 0; y < height; y++)
                        {
                            if (layer(structure.TileData[x][y]) == BlockType.None) continue;
                            indices[1] = source.y + y;
                            var renderer = array.GetValue(indices)?.TryCast<SpriteRenderer>();
                            if (renderer == null) continue;
                            var sprite = renderer.sprite;
                            if (sprite == null) continue;
                            int id = sprite.GetInstanceID();
                            if (!atlas.TryGetValue(id, out var frame))
                                atlas[id] = frame = FromSprite(sprite);

                            // World bounds include the renderer's offset, pivot, flip and scale.
                            var bounds = renderer.bounds;
                            frame.LocalRect = RelativeRect(bounds, (source.x + x) * tileWidth,
                                (source.y + y) * tileHeight);

                            // Flip the copy, never the cached atlas region.
                            frame.Tint = renderer.color;
                            if (frame.Tint.a <= 0f) continue;
                            frame.Tint.a *= Opacity;
                            if (renderer.flipX)
                            {
                                frame.UV.x += frame.UV.width;
                                frame.UV.width = -frame.UV.width;
                            }
                            if (renderer.flipY)
                            {
                                frame.UV.y += frame.UV.height;
                                frame.UV.height = -frame.UV.height;
                            }
                            frames ??= new Frame[structure.Width * structure.Height];
                            frames[x * structure.Height + y] = frame;
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    MelonLoader.MelonLogger.Warning($"Editor preview using fallback sprites: {ex.Message}");
                }
                return frames;
            }
        }

        // Store GUI coordinates in tile units so zooming never changes the proportions.
        private Rect RelativeRect(Bounds bounds, float originX, float originY)
        {
            var size = bounds.size;
            if (size.x <= 0f || size.y <= 0f) return new Rect(0f, 0f, 1f, 1f);
            var center = bounds.center;
            float w = size.x / tileWidth, h = size.y / tileHeight;
            float dx = (center.x - originX) / tileWidth;
            float dy = (center.y - originY) / tileHeight;
            float extent = Mathf.Max(Mathf.Abs(dx) + w * 0.5f, Mathf.Abs(dy) + h * 0.5f);
            overhang = Mathf.Max(overhang, Mathf.CeilToInt(extent - 0.5f));
            return new Rect((1f - w) * 0.5f + dx, (1f - h) * 0.5f - dy, w, h);
        }

        private static Frame FromSprite(Sprite sprite)
        {
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            return new Frame
            {
                Texture = sprite.texture,
                UV = Rect.MinMaxRect(uv.x, uv.y, uv.z, uv.w),
                Tint = new Color(1f, 1f, 1f, Opacity)
            };
        }

        internal void Draw(World world, Rect bounds, Vector2i start, bool noOverwrite, int turns, bool mirrorX)
        {
            var storage = ControllerHelper.genericStorage;
            bool swap = (turns & 1) != 0;
            int width = swap ? structure.Height : structure.Width;
            int height = swap ? structure.Width : structure.Height;
            float w = bounds.width / width;
            float h = bounds.height / height;
            if (w <= 0 || h <= 0) return;

            // Map coordinates grow upwards, GUI coordinates downwards. Cull off-screen cells.
            int firstX = Mathf.Max(0, Mathf.FloorToInt(-bounds.xMin / w) - overhang);
            int lastX = Mathf.Min(width, Mathf.CeilToInt((Screen.width - bounds.xMin) / w) + overhang);
            int firstY = Mathf.Max(0, Mathf.FloorToInt((bounds.yMax - Screen.height) / h) - overhang);
            int lastY = Mathf.Min(height, Mathf.CeilToInt(bounds.yMax / h) + overhang);
            drawArgs.mat = GUI.blendMaterial;
            for (int x = firstX; x < lastX; x++)
            for (int y = firstY; y < lastY; y++)
            {
                // Inverse mapping keeps captured frames and item data in source order.
                var (sx, sy) = turns switch
                {
                    1 => (structure.Width - 1 - y, x),
                    2 => (structure.Width - 1 - x, structure.Height - 1 - y),
                    3 => (y, structure.Height - 1 - x),
                    _ => (x, y)
                };
                if (mirrorX) sx = structure.Width - 1 - sx;
                var tile = structure.TileData[sx][sy];
                var cell = new Rect(bounds.xMin + x * w, bounds.yMax - (y + 1) * h, w, h);
                int index = sx * structure.Height + sy;
                if (tile.BackgroundType != 0 && !DrawCaptured(backgrounds, index, cell))
                    DrawFallback(storage, cell, tile.BackgroundType);
                if (tile.BlockType != 0 && !DrawCaptured(blocks, index, cell))
                    DrawFallback(storage, cell, tile.BlockType, tile.BlockBase?.blockDirection ?? BlockDirection.None,
                        tile.BlockBase?.useAnotherSprite ?? false, tile.SeedData?.blockType ?? BlockType.None);
                if (tile.WaterType != 0 && !DrawCaptured(water, index, cell))
                    DrawFallback(storage, cell, tile.WaterType);
                if (tile.WiringType != 0 && !DrawCaptured(wiring, index, cell))
                    DrawFallback(storage, cell, tile.WiringType);

                if (noOverwrite && HasConflict(world, start.x + x, start.y + y, tile))
                    UI.UI.DrawScreenRect(cell, new Color(1f, 0.06f, 0.06f, 0.62f));
            }
        }

        private bool HasConflict(World world, int x, int y, PregeneratedStructure.StoredTileData tile)
        {
            if (!world.IsMapPointInWorld(x, y)) return false;
            // Cut clears its source before writing the destination.
            if (cut && x >= source.x && x < source.x + structure.Width &&
                y >= source.y && y < source.y + structure.Height) return false;

            if (tile.BackgroundType != 0 && world.GetBlockBackgroundType(x, y) != 0) return true;
            if (tile.BlockType == 0 && tile.WaterType == 0 && tile.WiringType == 0) return false;

            var block = world.GetBlockType(x, y);
            if (tile.BlockType != 0 && block != 0) return true;
            var water = world.GetBlockWaterType(x, y);
            var wiring = world.GetBlockWiringType(x, y);
            if (tile.WaterType != 0 && water != 0 || tile.WiringType != 0 && wiring != 0) return true;

            // Alt preserves existing layers. Check compatibility across the merged layers.
            if (tile.BlockType != 0 && tile.BlockType != BlockType.Tree)
            {
                if (water != 0 && !ConfigData.CanBlockBeBehindWater(tile.BlockType)) return true;
                if (wiring != 0 && !WiringConfigData.CanBlockBeBehindWiring(tile.BlockType)) return true;
            }
            return block != 0 &&
                (tile.WaterType != 0 && !ConfigData.CanBlockBeBehindWater(block)
                || tile.WiringType != 0 && !WiringConfigData.CanBlockBeBehindWiring(block));
        }

        private bool DrawCaptured(Frame[] frames, int index, Rect cell) => frames != null && DrawFrame(frames[index], cell);

        private bool DrawFrame(Frame frame, Rect cell)
        {
            var texture = frame.Texture;
            if (texture is null || texture.WasCollected || texture == null) return false;
            drawArgs.texture = texture;
            var r = frame.LocalRect;
            drawArgs.screenRect = new Rect(cell.x + r.x * cell.width, cell.y + r.y * cell.height,
                r.width * cell.width, r.height * cell.height);
            drawArgs.sourceRect = frame.UV;
            drawArgs.color = frame.Tint;
            Graphics.Internal_DrawTexture(drawArgs);
            return true;
        }

        private void DrawFallback(GenericStorage storage, Rect cell, BlockType type, BlockDirection direction = BlockDirection.None, bool alternate = false, BlockType seed = BlockType.None)
        {
            if (storage == null) return;
            var key = (type, direction, alternate, seed);
            if (!fallback.TryGetValue(key, out var image))
            {
                Sprite sprite = null;
                if (type == BlockType.Tree && seed != BlockType.None)
                    sprite = storage.GetTreeTop(seed, 4);
                else if (alternate)
                    sprite = storage.GetBlockAnotherStateSprite(type, direction);
                if (sprite == null) sprite = storage.GetBlockSprite(type, direction);
                if (sprite == null) sprite = storage.GetBlockUISprite(type, BlockDirection.None);
                if (sprite != null)
                {
                    image = FromSprite(sprite);
                    var offset = storage.GetBlockSpriteOffset(type, direction);
                    image.LocalRect = RelativeRect(sprite.bounds, -offset.x, -offset.y);
                }
                fallback[key] = image;
            }
            if (!DrawFrame(image, cell) && !(image.Texture is null)) fallback.Remove(key);
        }
    }
}
