using System;
using Il2Cpp;
using MelonLoader;
using OG_Addon.WorldEditor;
using UnityEngine;
using static OG_Addon.Globals;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Il2CppKernys.Bson;

namespace OG_Addon
{
    public class Main : MelonMod
    {
        public static BSONObject sBson = null;

        public override void OnLateInitializeMelon()
        {
            UserIdent.IdentityPoolId = string.Empty;
            ConfigData.globalChatMessagePriceInGems = 1000;
            ConfigData.globalMessageExperienceLevelLimit = 10;
            //MainMenuNews.newsXMLEndpoint = "https://cdn.discordapp.com/attachments/995276845035560973/1333571582635020480/news_EN.xml?ex=679960d1&is=67980f51&hm=6f726331ea25b0a0e792db8af4152592d88765e33afd3ac1a693aa4c1f440bfd&";
            //ConfigData.loungeWorldNameShort = "WORLD";
            //ConfigData.loungeWorldExtensions[0] = string.Empty;
            BuildHelper.productionEndpoint = "prod.brickssoftportalworldsgameogps.pw";
            BuildHelper.developmentEndpoint = /*"devserver.brickssoftportalworldsgameogps.pw"*/"127.0.0.1";
            AsynchronousClient.serverAddress = "prod.brickssoftportalworldsgameogps.pw";
#if DEBUG
            MelonLogger.Warning("This is DEBUG build of mod. It supports BMod and some debugging stuff. Do not spread this :3");

            //---------  Uncomment for local server
            //AsynchronousClient.serverAddress = "127.0.0.1";
            //---------
#endif

        }

        public override void OnApplicationStart()
        {
            Patches.ResourcePatcher.LoadLocalResourcesCSV();

        }
        public static bool DEBUG_keysniffer = default;
        public override void OnUpdate()
        {
            ShortcutHandler.ScortcutUpdate();

            if (Input.GetKeyDown(KeyCode.F7))
            {

            }

            if (Input.GetKey(KeyCode.RightShift) && Input.GetKeyDown(KeyCode.F12))
            {
                DEBUG_keysniffer = !DEBUG_keysniffer; //keysniffer is not keylogger dude, its for getting BSONObject keys in Dictionary
                if (rootUI != null)
                {
                    InfoPopupUI.SetupInfoPopup("Key sniffer", $"Active: {DEBUG_keysniffer}");
                    rootUI.OnOrOffMenu(Il2CppInterop.Runtime.Il2CppType.Of<InfoPopupUI>());
                }
                //int c = 0;
                //StringBuilder text = new StringBuilder();
                //for (World.BlockType i = 0; i < World.BlockType.END_OF_THE_ENUM; i++)
                //{
                //    int points = ConfigData.GetRecycleValueForRecycler(i, 1);
                //    //text.Append(points.ToString() + ',');

                //}
                //text.Remove(text.Length - 1, 1);
                //System.IO.File.WriteAllText("recycler.txt", text.ToString());


                //Dictionary<InventorySubCategoryType, HashSet<InventoryOrderType>> dict = new Dictionary<InventorySubCategoryType, HashSet<InventoryOrderType>>();
                //for (World.BlockType i = 0; i < World.BlockType.END_OF_THE_ENUM; i++)
                //{
                //    var orderType = ConfigData.GetInventoryOrderType(i);
                //    var subCategory = ConfigData.GetInventorySubCategoryTypeByInventoryKey(i, false);
                //    if (!dict.ContainsKey(subCategory))
                //    {
                //        dict.Add(subCategory, new HashSet<InventoryOrderType> { orderType });
                //    }
                //    else if (!dict[subCategory].Contains(orderType))
                //        dict[subCategory].Add(orderType);
                //}

                //foreach (var kvp in dict)
                //{
                //    foreach (var item in kvp.Value)
                //    {
                //        Console.WriteLine($"case InventoryOrderType.{item}:");
                //    }
                //    Console.WriteLine($"\treturn InventorySubCategoryType.{kvp.Key};");
                //}
                //Console.WriteLine(c);

                //foreach (var item in RollRoulettePrize.miningPrizePools)
                //{
                //    Console.WriteLine("\n");
                //    for (int i = 0; i < item.Length; i++)
                //    {
                //        switch (item[i].category)
                //        {
                //            case RollRoulettePrize.RoulettePrizeCategory.Gem:
                //            case RollRoulettePrize.RoulettePrizeCategory.VIP:
                //            case RollRoulettePrize.RoulettePrizeCategory.ByteCoin:
                //            case RollRoulettePrize.RoulettePrizeCategory.MainPrize:
                //            case RollRoulettePrize.RoulettePrizeCategory.RandomLure:
                //            case RollRoulettePrize.RoulettePrizeCategory.RandomMiningIngredient:
                //                Console.WriteLine($"new(RoulettePrizeCategory.{item[i].category}, {item[i].amount}, ItemRollValuation.{item[i].rarity}),");
                //                break;
                //            default:
                //                Console.WriteLine($"new(new(BlockType.{item[i].ik.blockType}, InventoryItemType.{item[i].ik.itemType}), {item[i].amount}),");
                //                break;
                //        }

                //    }
                //    int col = 0;
                //    Console.WriteLine();
                //    foreach (var item in RollRoulettePrize.miningRouletteMainPrizes)
                //    {
                //        col++;
                //        Console.Write($"BlockType.{item}, ");
                //        if (col == 6)
                //        {
                //            Console.WriteLine();
                //            col = 0;
                //        }
                //    }
                //    col = 0;
                //    Console.WriteLine();
                //    Console.WriteLine();
                //    Console.WriteLine();
                //    foreach (var item in RollRoulettePrize.miningRouletteMainPrizeStartTimes)
                //    {   
                //        col++;
                //        Console.Write($"{item}, ");
                //        if (col == 6)
                //        {
                //            Console.WriteLine();
                //            col = 0;
                //        }
                //    }
                //    col = 0;
                //    Console.WriteLine();
                //    Console.WriteLine();
                //    Console.WriteLine();
                //    foreach (var item in RollRoulettePrize.miningRouletteMainPrizeEndTimes)
                //    {
                //        col++;
                //        Console.Write($"{item}, ");
                //        if (col == 6)
                //        {
                //            Console.WriteLine();
                //            col = 0;
                //        }
                //    }
                //}
            }
        }

        public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
        {
            if (sceneName == SceneLoader.worldSceneName)
            {
                if (EditorLogic.IsRunning())
                {
                    EditorLogic.QuitEditor();
                }
            }
        }

        public override void OnGUI()
        {
            if (EditorLogic.IsRunning() && EditorLogic.IsSelecting() && Input.GetMouseButton(0))
            {
                Rect rect = EditorLogic.GetSelectionScreenRect();
                UI.DrawScreenRect(rect, new Color(0.8f, 0.8f, 1f, 0.25f));
                UI.DrawScreenRectBorder(rect, 2, new Color(0.8f, 0.8f, 1f));
            }
        }
    }
}
