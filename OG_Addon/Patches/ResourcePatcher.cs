using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppKernys.Bson;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static Il2Cpp.UISpriteStorage;
using static MelonLoader.MelonLogger;

namespace OG_Addon.Patches
{
    internal class ResourcePatcher
    {
        private static readonly string ASSETS_PATH = Application.streamingAssetsPath + Path.AltDirectorySeparatorChar;
        private const string FILENAME_CSV = "ocsvcache.cbson";
        private static Dictionary<CSVType, string> patchedResourcesCSV;
        public static string csvResourcesVersion;
        public static bool csvResourcesRequested;
        private static readonly string[] localizationMasterAdditions = new string[]
        {
            "VENDORITEM_BYTECOINEXCHANGE_4	Exchange your §882 for Byte Coins.	Vaihda §882 Byte Coineiksi.	Wymień przedmiot §882 na bajtcoiny.	Byt ditt §882 mot ByteCoins.	Intercambia tu §882 por Byte Coins.	------------------------ ------------ ------------ --------- ------------ ------------------",
            "VENDORITEM_BYTECOINEXCHANGE_5	Exchange your §1131 for Byte Coins.	Vaihda §1131 Byte Coineiksi.	Wymień przedmiot §1131 na bajtcoiny.	Byt ditt §1131 mot ByteCoins.	Intercambia tu §1131 por Byte Coins.	------------------------ ------------ ------------ --------- ------------ ------------------",
        };
        public static bool LoadLocalResourcesCSV()
        {
            string csv_path = ASSETS_PATH + FILENAME_CSV;
#if DEBUG
            WriteLine("csv_path: " + csv_path);
#endif
            if (Path.IsPathRooted(ASSETS_PATH) && File.Exists(csv_path))
            {

                BSONObject cache;
                try
                {
                    byte[] binaryValue = File.ReadAllBytes(csv_path);
                    csvResourcesVersion = FileVersionHelper.Md5Sum(binaryValue);
                    WriteLine("CSV version: " + csvResourcesVersion);
                    binaryValue = LZMAtools.DecompressLZMAByteArrayToByteArray(binaryValue);
                    cache = SimpleBSON.Load(binaryValue);
                    string[] csv_names = Enum.GetNames(typeof(CSVType));
                    patchedResourcesCSV = new Dictionary<CSVType, string>();
                    foreach (string type in csv_names.ToList())
                    {
                        if (cache.ContainsKey(type) && cache[type].valueType == BSONValue.ValueType.String)
                        {
                            if (Enum.TryParse<CSVType>(type, out var value))
                            {
                                patchedResourcesCSV.Add(value, cache[type]);
                            }
                        }

                    }
                    return true;
                }
                catch (Exception e)
                {
                    Error(e);
                    BigError("Local CSV Resources loader", $"Access violation caused while reading {FILENAME_CSV} or it's corrupted\n");
                }
                patchedResourcesCSV = null;
                return false;
            }
            else
            {
                WriteLine("Could not find CSV cache.");
                return false;
            }
        }

        [HarmonyPatch(typeof(ConfigData), nameof(ConfigData.ParseOCSV))]
        private static class CD_ParseOCSV
        {
            private static bool Prefix(CSVType csvType)
            {
                //              CSV EXPORT
                //UnityEngine.Object obj2 = Resources.Load(EnumTools.GetOcsvResourceFolderPath(csvType));
                //TextAsset val2 = obj2.Cast<TextAsset>();
                //string @string2 = val2.text;
                //File.WriteAllText(ASSETS_PATH + csvType.ToString() + ".csv", @string2);

                if (patchedResourcesCSV != null && patchedResourcesCSV.TryGetValue(csvType, out string data))
                {
                    try
                    {
                        oCsvParser.ParseOCSV(csvType, data);
                        WriteLine("CSV patched: " + csvType);
                        return false;
                    }
                    catch (Exception e)
                    {
                        Error(e);
                        BigError("Local CSV Resources loader", string.Format("Could not parse {0}", csvType));
                        return true;
                    }
                }
                else if (csvType == CSVType.LocalizationMaster)
                {
                    UnityEngine.Object obj = Resources.Load(EnumTools.GetOcsvResourceFolderPath(csvType));
                    TextAsset val = obj.Cast<TextAsset>();
                    string @string = val.text;
                    for (int i = 0; i < localizationMasterAdditions.Length; i++)
                    {
                        @string += '\n';
                        @string += localizationMasterAdditions[i];
                    }
                    oCsvParser.ParseOCSV(csvType, @string);
                    WriteLine("LocalizationMaster additions loaded.");
                    return false;
                }
                return true;
            }
        }

        private static void WriteLine(object txt)
        {
            Msg("[ResourcePatcher] " + txt);
        }
        internal static bool ResolveDownloadCSV(BSONValue packet)
        {
            if (!packet.ContainsKey(NetStrings.CsvKey))
            {
                WriteLine($"Invalid pacekt: no {NetStrings.CsvKey} key");
                return false;
            }

            WriteLine("CSV Resources downloaded.");
            if (Path.IsPathRooted(ASSETS_PATH))
            {
                bool restartIsRequired = false;

                try
                {
                    string csv_path = ASSETS_PATH + FILENAME_CSV;
                    File.WriteAllBytes(csv_path, packet[NetStrings.CsvKey].binaryValue);
                    WriteLine("CSV Resources saved.");
                }
                catch (Exception e)
                {
                    Error(e);
                    BigError("Failed to save Local CSV Resources", $"Access violation caused while creating {FILENAME_CSV}\n");
                }

                try
                {
                    BSONObject structuredObject = SimpleBSON.Load(LZMAtools.DecompressLZMAByteArrayToByteArray(packet[NetStrings.CsvKey].binaryValue));
                    patchedResourcesCSV = new Dictionary<CSVType, string>();
                    var csv_names = Enum.GetNames(typeof(CSVType));
                    foreach (string type in csv_names.ToList())
                    {
                        if (structuredObject.ContainsKey(type) && structuredObject[type].valueType == BSONValue.ValueType.String)
                        {
                            if (Enum.TryParse<CSVType>(type, out var value))
                            {
                                if (patchedResourcesCSV.ContainsKey(value))
                                    patchedResourcesCSV[value] = structuredObject[type];
                                else
                                    patchedResourcesCSV.Add(value, structuredObject[type]);

                                // Reload CSV
                                switch (value)
                                {
                                    case CSVType.Blocks:
                                    case CSVType.CommonValues:
                                    case CSVType.DefaultsForBlocks:
                                    case CSVType.TheBestSet:
                                    case CSVType.CardGame:
                                        restartIsRequired = true;
                                        break;

                                    case CSVType.IapItems:
                                        IapItems.items?.Clear();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.ItemPacks:
                                    case CSVType.DailyBonuses:
                                    case CSVType.ProfanityFilter:
                                    case CSVType.InventorySpace:
                                    case CSVType.Blueprints:
                                    case CSVType.MagicCauldron:
                                    case CSVType.FFM:
                                    case CSVType.Familiars:
                                    case CSVType.AIEnemies:
                                    case CSVType.FishingGears:
                                    case CSVType.FishingRodUpgrades:
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.LocalizationMaster:
                                        TextManager.localizedEntries?.Clear();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.LocalizationItems:
                                        ConfigData.blockTiers?.Clear();
                                        TextManager.blockTypeNames?.Clear();
                                        TextManager.blockDescriptions?.Clear();
                                        TextManager.tierBlockTypeLists?.ToList().Clear();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.FacialExpressions:
                                        ConfigData.facialExpressionsList.Clear();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.QuestGivers:
                                        QuestGivers.questGiverList.Clear();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.DailyQuests:
                                        DailyQuestGiver.ClearDailyQuests();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.ClanQuestsPersonal:
                                        ClanQuestPersonalGiver.ClearClanQuests();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.Presents:
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.VendorNPCCatalogs:
                                        break;
                                    case CSVType.InfoGivers:
                                        InfoGivers.ClearInfoGivers();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.MiningGears:
                                        MiningGears.ClearMiningGears();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.MiningPickaxeUpgrades:
                                        MiningPickaxeUpgrades.ClearMiningPickaxeUpgrades();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    case CSVType.FlyingMounts:
                                        FlyingMounts.ClearFlyingMounts();
                                        ConfigData.ParseOCSV(value);
                                        break;
                                    default:
                                        break;
                                }
                            }
                        }
                    }

                }
                catch (Exception e)
                {
                    Error(e);
                    WriteLine("Failed to reload new resources");
                }

                var instance = UnityEngine.Object.FindObjectOfType<TitleScreenLogic>();
                if (restartIsRequired)
                {
                    if (instance != null)
                    {
                        //SceneLoader.LoadTitleScene(HardReconnectReason.None);
                        ControllerHelper.networkClient.accountCreationFailed = true;
                        PopupUI.SetPopupValue(PopupMode.JustAction, TextManager.GetLocalizedText("RESTART"), "Game resources have been updated, a game restart is required to reload them.", TextManager.GetLocalizedText("QUIT"), string.Empty, new Action(() => Application.Quit()));
                        instance.retryPopup.ShowMenu(true);
                        NetworkResolver.lagSwitch = true;
                        WriteLine("CSV Update finished");
                        return true;
                    }
                    else
                    {
                        WriteLine("Title scene not found, quit the application");
                        Application.Quit();
                    }
                }
                else
                {
                    Warning("CSV Resources were reloaded partially, Consider restarting the game befere you play!");
                    //SceneLoader.ReloadGame();
                    if (instance != null)
                    {
                        instance.RetryConnection();
                    }
                    SceneLoader.ReloadGame();
                    ConfigData.InitConfigData();
                }
            }
            else
            {
                WriteLine($"Failed. Path not rooted: {ASSETS_PATH}");
            }
            return false;
        }

        //[HarmonyPatch(typeof(GenericStorage), nameof(GenericStorage.HelperGetBlockSprite))]
        //private static class GenericStorage_HelperGetBlockSpritePrefix
        //{
        //    private static bool Prefix(ref Sprite __result, World.BlockType blockType, int frameIndex = 0)
        //    {
        //        if (blockType == World.BlockType.MiningGemStoneOpal)
        //        {
        //            __result = Globals.cachedWebSprites["stoneopal0"];
        //            return false;
        //        }
        //        return true;
        //    }
        //}



        //[HarmonyPatch(typeof(GenericStorage), nameof(GenericStorage.HelperGetBlockEffectSprites))]
        //private static class GenericStorage_HelperGetBlockEffectSpritesPrefix
        //{
        //    private static bool Prefix(ref Il2CppReferenceArray<Sprite> __result, World.BlockType blockType)
        //    {
        //        if (blockType == World.BlockType.MiningGemStoneOpal)
        //        {
        //            var newSprites = new Sprite[] { Globals.cachedWebSprites["stoneopal100"] };
        //            __result = newSprites;
        //            return false;
        //        }
        //        return true;
        //    }
        //}
    }
}