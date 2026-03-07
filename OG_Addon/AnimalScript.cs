using Il2Cpp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OG_Addon
{
    internal static class AnimalScript
    {
        public static World.BlockType GetFoodBlockType(World.BlockType animal)
        {
            return animal switch
            {
                World.BlockType.Cow => World.BlockType.Wheat,
                World.BlockType.Sheep => World.BlockType.Wheat, //???
                World.BlockType.Chicken => World.BlockType.Grass, //???
                _ => World.BlockType.None
            };
        }

        public static World.BlockType GetProducedBlockType(World.BlockType animal)
        {
            return animal switch
            {
                World.BlockType.Cow => World.BlockType.PotionMilk,
                World.BlockType.Sheep => 0, //???
                World.BlockType.Chicken => World.BlockType.Egg,
                _ => World.BlockType.None
            };
        }
    }
}
