using System.Collections.Generic;
using UnityEngine;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using System.Threading;
using System;
using System.Text.Json;
using System.Diagnostics;

public static class SaveSystem
{
    // bool to toggle how to encode saved data: as semi readable string (4 kb) or binary (0.5 kb)
    // binary encoding imposes limit on how many chunks can be saved (world size in chunks limited to 255) but yields far better data compression
    // chose to use binary compression and limit world size to 200 x 200 chunks

    public static void SaveWorldDataToFile(WorldData worldData, World world)
    {
        // Set our save location and make sure we have a saves folder ready to go.
        string savePath = Settings.AppSaveDataPath + "/saves/" + worldData.seed + "/" + worldData.dimensionID + "/";

        if (!Directory.Exists(savePath))
            Directory.CreateDirectory(savePath);

        if (SettingsStatic.LoadedSettings.developerMode)
            worldData.creativeMode = false; // if the world is saved in creative mode, the world is marked as non-survival forever after

        // BinaryFormatter formatter = new BinaryFormatter(); // DEPRECIATED IN .NET due to insecure deserialization vulnerability https://devblogs.microsoft.com/dotnet/binaryformatter-removed-from-dotnet-9/
        // FileStream stream = new FileStream(savePath + worldData.seed + "-" + worldData.dimensionID + ".worldData", FileMode.Create);
        // formatter.Serialize(stream, worldData);
        // stream.Close();

        string fileName = savePath + worldData.seed + "-" + worldData.dimensionID + ".worldData";
        string jsonString = EncodeWorldDataString(worldData);
        jsonString = JsonSerializer.Serialize(jsonString);
        File.WriteAllText(fileName, jsonString);
        //UnityEngine.Debug.Log("saved: " + jsonString);

        // Error when trying to do this multithreaded
        // Thread playerDataThread = new Thread(() => SavePlayerStats(world, savePath));
        // playerDataThread.Start();
        SavePlayerStats(world, savePath);

        // Sharing Violation Error caused by multiple threads accessing same chunk file?
        // Do not recall seing this error prior to 2026 commits
        Thread thread = new Thread(() => SaveChunks(worldData));
        thread.Start();
    }

    private static string EncodeWorldDataString(WorldData _worldData)
    {

        string returnValue = "";
        returnValue += _worldData.dimensionID + "-";
        returnValue += _worldData.seed + "-";
        if(_worldData.creativeMode)
            returnValue += "1-";
        else
            returnValue += "0-";
        if(_worldData.singleChunk)
            returnValue += "1-";
        else
            returnValue += "0-";
        returnValue += _worldData.blockIDsubsurface + "-";
        returnValue += _worldData.blockIDcore + "-";
        returnValue += _worldData.blockIDwater + "-";
        returnValue += _worldData.blockIDBiome00 + "-";
        returnValue += _worldData.blockIDBiome01 + "-";
        returnValue += _worldData.blockIDBiome02 + "-";
        returnValue += _worldData.blockIDBiome03 + "-";
        returnValue += _worldData.blockIDBiome04 + "-";
        returnValue += _worldData.blockIDBiome05 + "-";
        returnValue += _worldData.blockIDBiome06 + "-";
        returnValue += _worldData.blockIDBiome07 + "-";
        returnValue += _worldData.blockIDBiome08 + "-";
        returnValue += _worldData.blockIDBiome09 + "-";
        returnValue += _worldData.blockIDBiome10 + "-";
        returnValue += _worldData.blockIDBiome11 + "-";
        if(_worldData.hasAtmosphere)
            returnValue += "1-";
        else
            returnValue += "0-";
        if(_worldData.isAlive)
            returnValue += "1-";
        else
            returnValue += "0-";
        returnValue += _worldData.blockIDTreeTrunk + "-";
        returnValue += _worldData.blockIDCacti + "-";
        returnValue += _worldData.blockIDMushroomLargeCap + "-";
        returnValue += _worldData.blockIDMushroomLargeStem + "-";
        returnValue += _worldData.blockIDMonolith + "-";
        returnValue += _worldData.blockIDEvergreenTrunk + "-";
        returnValue += _worldData.blockIDHoneyComb + "-";
        returnValue += _worldData.blockIDHugeTreeTrunk + "-";
        returnValue += _worldData.blockIDColumn + "-";

        return returnValue;
    }

    private static WorldData DecodeWorldData(string _worldDataString)
    {
        WorldData _worldData = new WorldData();

        string[] strings = _worldDataString.Split("-");
        int[] values = new int[30];
        for(int i = 0; i < strings.Length - 1; i++)
        {
            if(Int32.TryParse(strings[i], out int k))
                values[i] = k;
            else
            {
                UnityEngine.Debug.Log("Could not parse string of index " + i + " and value " + strings[i] + " to int");
                values[i] = 0;
            }
            
        }

        if(values.Length != 30)
        {
            UnityEngine.Debug.Log("values.Length != 30");
            return _worldData;
        }

        _worldData.dimensionID = values[0];
        _worldData.seed = values[1];
        if(values[2] == 1)
            _worldData.creativeMode = true;
        else
            _worldData.creativeMode = false;
        if(values[3] == 1)
            _worldData.singleChunk = true;
        else
            _worldData.singleChunk = false;
        _worldData.blockIDsubsurface = (byte)values[4];
        _worldData.blockIDcore = (byte)values[5];
        _worldData.blockIDwater = (byte)values[6];
        _worldData.blockIDBiome00 = (byte)values[7];
        _worldData.blockIDBiome01 = (byte)values[8];
        _worldData.blockIDBiome02 = (byte)values[9];
        _worldData.blockIDBiome03 = (byte)values[10];
        _worldData.blockIDBiome04 = (byte)values[11];
        _worldData.blockIDBiome05 = (byte)values[12];
        _worldData.blockIDBiome06 = (byte)values[13];
        _worldData.blockIDBiome07 = (byte)values[14];
        _worldData.blockIDBiome08 = (byte)values[15];
        _worldData.blockIDBiome09 = (byte)values[16];
        _worldData.blockIDBiome10 = (byte)values[17];
        _worldData.blockIDBiome11 = (byte)values[18];
        if(values[19] == 1)
            _worldData.hasAtmosphere = true;
        else
            _worldData.hasAtmosphere = false;
        if(values[20] == 1)
            _worldData.isAlive = true;
        else
            _worldData.isAlive = false;
        _worldData.blockIDTreeTrunk = (byte)values[21];
        _worldData.blockIDCacti = (byte)values[22];
        _worldData.blockIDMushroomLargeCap = (byte)values[23];
        _worldData.blockIDMushroomLargeStem = (byte)values[24];
        _worldData.blockIDMonolith = (byte)values[25];
        _worldData.blockIDEvergreenTrunk = (byte)values[26];
        _worldData.blockIDHoneyComb = (byte)values[27];
        _worldData.blockIDHugeTreeTrunk = (byte)values[28];
        _worldData.blockIDColumn = (byte)values[29];
        
        return _worldData;
    }

    public static void SavePlayerStats(World world, string savePath)
    {
        string[] savedPlayerNames = new string[world.players.Count];

        // for all players, save player stats (splitscreen play saves only stats of last player who joined)
        for (int i = 0; i < world.players.Count; i++)
        {
            // Do not save data if client's left before host saved or if player is worldPlayer
            if (world.players[i].playerGameObject != null && world.players[i].playerGameObject != world.worldPlayer.gameObject)
            {
                GameObject playerOb = world.players[i].playerGameObject;
                string playerSaveName = playerOb.GetComponent<Controller>().playerName;
                int[] playerStats = GetPlayerStats(playerOb); // save player stats

                //BinaryFormatter formatter = new BinaryFormatter(); // DEPRECIATED IN .NET due to insecure deserialization vulnerability https://devblogs.microsoft.com/dotnet/binaryformatter-removed-from-dotnet-9/
                //FileStream stream = new FileStream(savePath + playerSaveName + ".stats", FileMode.Create);
                //formatter.Serialize(stream, playerStats);
                //stream.Close();

                string fileName = savePath + playerSaveName + ".stats";
                string jsonString = JsonSerializer.Serialize(playerStats);
                File.WriteAllText(fileName, jsonString);

                savedPlayerNames[i] = playerOb.GetComponent<Controller>().playerName;
            }
        }
    }

    public static int[] GetPlayerStats(GameObject playerGameObject)
    {
        // uses same savepath as SaveWorld
        //use serialized int array to represent byte id of block and qty for each inventory and toolbar slot
        int[] playerStats = new int[] // make playerstats int array
        {
            Mathf.FloorToInt(playerGameObject.transform.position.x),
            Mathf.FloorToInt(playerGameObject.transform.position.y + 1), // add 1 unit to ensure player is not inside ground
            Mathf.FloorToInt(playerGameObject.transform.position.z),
            Mathf.FloorToInt(playerGameObject.GetComponent<Health>().hp),
            1, // slot 1 blockID (CREATIVE SLOT)
            0, // slot 1 qty (CREATIVE SLOT)
            0, // slot 1 placedBrickID
            1, // slot 2 blockID
            0, // slot 2 qty
            0, // slot 2 placedBrickID
            1, // slot 3 blockID
            0, // slot 3 qty
            0, // slot 3 placedBrickID
            1, // slot 4 blockID
            0, // slot 4 qty
            0, // slot 4 placedBrickID
            1, // slot 5 blockID
            0, // slot 5 qty
            0, // slot 5 placedBrickID
            1, // slot 6 blockID
            0, // slot 6 qty
            0, // slot 6 placedBrickID
            1, // slot 7 blockID
            0, // slot 7 qty
            0, // slot 7 placedBrickID
            1, // slot 8 blockID
            0, // slot 8 qty
            0, // slot 8 placedBrickID
            1, // slot 9 blockID
            0, // slot 9 qty
            0, // slot 9 placedBrickID
            1, // inventory slot 01 blockID
            0, // inventory slot 01 qty
            0, // inventory slot 01 placedBrickID
            1, // inventory slot 02 blockID
            0, // inventory slot 02 qty
            0, // inventory slot 02 placedBrickID
            1, // inventory slot 03 blockID
            0, // inventory slot 03 qty
            0, // inventory slot 03 placedBrickID
            1, // inventory slot 04 blockID
            0, // inventory slot 04 qty
            0, // inventory slot 04 placedBrickID
            1, // inventory slot 05 blockID
            0, // inventory slot 05 qty
            0, // inventory slot 05 placedBrickID
            1, // inventory slot 06 blockID
            0, // inventory slot 06 qty
            0, // inventory slot 06 placedBrickID
            1, // inventory slot 07 blockID
            0, // inventory slot 07 qty
            0, // inventory slot 07 placedBrickID
            1, // inventory slot 08 blockID
            0, // inventory slot 08 qty
            0, // inventory slot 08 placedBrickID
            1, // inventory slot 09 blockID
            0, // inventory slot 09 qty
            0, // inventory slot 09 placedBrickID
            1, // inventory slot 10 blockID
            0, // inventory slot 10 qty
            0, // inventory slot 10 placedBrickID
            1, // inventory slot 11 blockID
            0, // inventory slot 11 qty
            0, // inventory slot 11 placedBrickID
            1, // inventory slot 12 blockID
            0, // inventory slot 12 qty
            0, // inventory slot 12 placedBrickID
            1, // inventory slot 13 blockID
            0, // inventory slot 13 qty
            0, // inventory slot 13 placedBrickID
            1, // inventory slot 14 blockID
            0, // inventory slot 14 qty
            0, // inventory slot 14 placedBrickID
            1, // inventory slot 15 blockID
            0, // inventory slot 15 qty
            0, // inventory slot 15 placedBrickID
            1, // inventory slot 16 blockID
            0, // inventory slot 16 qty
            0, // inventory slot 16 placedBrickID
            1, // inventory slot 17 blockID
            0, // inventory slot 17 qty
            0, // inventory slot 17 placedBrickID
            1, // inventory slot 18 blockID
            0, // inventory slot 18 qty
            0, // inventory slot 18 placedBrickID
            1, // inventory slot 19 blockID
            0, // inventory slot 19 qty
            0, // inventory slot 19 placedBrickID
            1, // inventory slot 20 blockID
            0, // inventory slot 20 qty
            0, // inventory slot 20 placedBrickID
            1, // inventory slot 21 blockID
            0, // inventory slot 21 qty
            0, // inventory slot 21 placedBrickID
            1, // inventory slot 22 blockID
            0, // inventory slot 22 qty
            0, // inventory slot 22 placedBrickID
            1, // inventory slot 23 blockID
            0, // inventory slot 23 qty
            0, // inventory slot 23 placedBrickID
            1, // inventory slot 24 blockID
            0, // inventory slot 24 qty
            0, // inventory slot 24 placedBrickID
            1, // inventory slot 25 blockID
            0, // inventory slot 25 qty
            0, // inventory slot 25 placedBrickID
            1, // inventory slot 26 blockID
            0, // inventory slot 26 qty
            0, // inventory slot 26 placedBrickID
            1, // inventory slot 27 blockID
            0, // inventory slot 27 qty
            0, // inventory slot 27 placedBrickID
        };
        int _startPos = 4;
        int _types = 3;
        if(playerGameObject != World.Instance.worldPlayer.gameObject) // do not save player stats for world player
        {
            Controller controller = playerGameObject.GetComponent<Controller>();
            Inventory inventory = controller.dragAndDropHandler.inventory;
            // overwrite zero place holders with values from player toolbar if not in creative mode
            for (int i = _startPos; i < 22; i += _types) // for toolbar slots
            {
                int _slotIndex = (i - _startPos) / _types;
                if (!SettingsStatic.LoadedSettings.developerMode && controller.toolbar.slots[_slotIndex].itemSlot.HasItem)
                {
                    playerStats[i] = controller.toolbar.slots[_slotIndex].itemSlot.stack.id;
                    playerStats[i + 1] = controller.toolbar.slots[_slotIndex].itemSlot.stack.amount;
                    playerStats[i + 2] = controller.toolbar.slots[_slotIndex].itemSlot.stack.placedBrickID;
                }
                else
                {
                    playerStats[i] = 0;
                    playerStats[i + 1] = 0;
                    playerStats[i + 2] = 0;
                }
            }
            _startPos = _startPos + 9 * _types;
            for(int i = _startPos; i < playerStats.Length; i += _types) // for Inventory slots
            {
                int _slotIndex = (i - _startPos) / _types;
                if(inventory.inventorySlots[_slotIndex].itemSlot.HasItem)
                {
                    playerStats[i] = inventory.inventorySlots[_slotIndex].itemSlot.stack.id;
                    playerStats[i + 1] = inventory.inventorySlots[_slotIndex].itemSlot.stack.amount;
                    playerStats[i + 2] = inventory.inventorySlots[_slotIndex].itemSlot.stack.placedBrickID;
                    // if(playerStats[i + 2] != 0)
                    //     Debug.Log("saved placebrick with id " + playerStats[i + 2] + " at position " + (i + 2));
                }
                else
                {
                    playerStats[i] = 0;
                    playerStats[i + 1] = 0;
                    playerStats[i + 2] = 0;
                }
            }
        }
        return playerStats;
    }

    public static int[] LoadPlayerStats(GameObject player, string playerName)
    {
        string loadPath = Settings.AppSaveDataPath + "/saves/" + SettingsStatic.LoadedSettings.seed + "/" + SettingsStatic.LoadedSettings.dimensionID + "/";
        string path = loadPath + playerName + ".stats";

        if (File.Exists(path)) // IF PLAYER STATS FOUND
        {
            //BinaryFormatter formatter = new BinaryFormatter(); // DEPRECIATED IN .NET due to insecure deserialization vulnerability https://devblogs.microsoft.com/dotnet/binaryformatter-removed-from-dotnet-9/
            //FileStream stream = new FileStream(loadPath + playerName + ".stats", FileMode.Open);
            //int[] playerStats = formatter.Deserialize(stream) as int[];
            //stream.Close();

            string jsonString = File.ReadAllText(path);
            int[] playerStats = JsonSerializer.Deserialize<int[]>(jsonString)!;

            // // Debug to show loaded values in slots for toolbar and inventory
            // for(int i = 4; i < playerStats.Length; i++)
            // {
            //     if(playerStats[i] != 1 && playerStats[i] != 0)
            //         Debug.Log("Loaded value at " + i + " = " + playerStats[i]);
            // }

            return playerStats;
        }
        else // SET PLAYER STATS TO DEFAULT VALUES
        {
            int[] playerStats = GetDefaultPlayerStats(player);
            return playerStats;
        }
    }

    public static int[] GetDefaultPlayerStats(GameObject player)
    {
        int hpMax = 10;
        if (Settings.Platform != 2)
            hpMax = player.GetComponent<Health>().hpMax;
        //Debug.Log(loadPath + playerName + ".playerStats" + " not found. Creating.");
        //use serialized int array to represent byte id of block and qty for each inventory and toolbar slot
        int[] stats = new int[]
        {
            Mathf.FloorToInt(Settings.DefaultSpawnPosition.x),
            Mathf.FloorToInt(Settings.DefaultSpawnPosition.y),
            Mathf.FloorToInt(Settings.DefaultSpawnPosition.x),
            hpMax,
            1, // slot 1 blockID (CREATIVE SLOT)
            0, // slot 1 qty (CREATIVE SLOT)
            0, // slot 1 placedBrickID
            1, // slot 2 blockID
            0, // slot 2 qty
            0, // slot 2 placedBrickID
            1, // slot 3 blockID
            0, // slot 3 qty
            0, // slot 3 placedBrickID
            1, // slot 4 blockID
            0, // slot 4 qty
            0, // slot 4 placedBrickID
            1, // slot 5 blockID
            0, // slot 5 qty
            0, // slot 5 placedBrickID
            1, // slot 6 blockID
            0, // slot 6 qty
            0, // slot 6 placedBrickID
            1, // slot 7 blockID
            0, // slot 7 qty
            0, // slot 7 placedBrickID
            1, // slot 8 blockID
            0, // slot 8 qty
            0, // slot 8 placedBrickID
            1, // slot 9 blockID
            0, // slot 9 qty
            0, // slot 9 placedBrickID
            1, // inventory slot 01 blockID
            0, // inventory slot 01 qty
            0, // inventory slot 01 placedBrickID
            1, // inventory slot 02 blockID
            0, // inventory slot 02 qty
            0, // inventory slot 02 placedBrickID
            1, // inventory slot 03 blockID
            0, // inventory slot 03 qty
            0, // inventory slot 03 placedBrickID
            1, // inventory slot 04 blockID
            0, // inventory slot 04 qty
            0, // inventory slot 04 placedBrickID
            1, // inventory slot 05 blockID
            0, // inventory slot 05 qty
            0, // inventory slot 05 placedBrickID
            1, // inventory slot 06 blockID
            0, // inventory slot 06 qty
            0, // inventory slot 06 placedBrickID
            1, // inventory slot 07 blockID
            0, // inventory slot 07 qty
            0, // inventory slot 07 placedBrickID
            1, // inventory slot 08 blockID
            0, // inventory slot 08 qty
            0, // inventory slot 08 placedBrickID
            1, // inventory slot 09 blockID
            0, // inventory slot 09 qty
            0, // inventory slot 09 placedBrickID
            1, // inventory slot 10 blockID
            0, // inventory slot 10 qty
            0, // inventory slot 10 placedBrickID
            1, // inventory slot 11 blockID
            0, // inventory slot 11 qty
            0, // inventory slot 11 placedBrickID
            1, // inventory slot 12 blockID
            0, // inventory slot 12 qty
            0, // inventory slot 12 placedBrickID
            1, // inventory slot 13 blockID
            0, // inventory slot 13 qty
            0, // inventory slot 13 placedBrickID
            1, // inventory slot 14 blockID
            0, // inventory slot 14 qty
            0, // inventory slot 14 placedBrickID
            1, // inventory slot 15 blockID
            0, // inventory slot 15 qty
            0, // inventory slot 15 placedBrickID
            1, // inventory slot 16 blockID
            0, // inventory slot 16 qty
            0, // inventory slot 16 placedBrickID
            1, // inventory slot 17 blockID
            0, // inventory slot 17 qty
            0, // inventory slot 17 placedBrickID
            1, // inventory slot 18 blockID
            0, // inventory slot 18 qty
            0, // inventory slot 18 placedBrickID
            1, // inventory slot 19 blockID
            0, // inventory slot 19 qty
            0, // inventory slot 19 placedBrickID
            1, // inventory slot 20 blockID
            0, // inventory slot 20 qty
            0, // inventory slot 20 placedBrickID
            1, // inventory slot 21 blockID
            0, // inventory slot 21 qty
            0, // inventory slot 21 placedBrickID
            1, // inventory slot 22 blockID
            0, // inventory slot 22 qty
            0, // inventory slot 22 placedBrickID
            1, // inventory slot 23 blockID
            0, // inventory slot 23 qty
            0, // inventory slot 23 placedBrickID
            1, // inventory slot 24 blockID
            0, // inventory slot 24 qty
            0, // inventory slot 24 placedBrickID
            1, // inventory slot 25 blockID
            0, // inventory slot 25 qty
            0, // inventory slot 25 placedBrickID
            1, // inventory slot 26 blockID
            0, // inventory slot 26 qty
            0, // inventory slot 26 placedBrickID
            1, // inventory slot 27 blockID
            0, // inventory slot 27 qty
            0, // inventory slot 27 placedBrickID
        };
        return stats;
    }

    public static void SaveChunks(WorldData worldData)
    {
        // Save all chunks since disk space is cheaper than compute
        //https://www.reddit.com/r/technicalminecraft/comments/1d7jds0/google_is_useless_can_someone_tell_me_what/

        //List<ChunkData> chunks = new List<ChunkData>(worldData.modifiedChunks); // save only modified chunks
        List<ChunkData> chunks = new List<ChunkData>(worldData.chunks.Values); // save ALL generated chunks

        worldData.modifiedChunks.Clear();

        int count = 0;
        foreach(ChunkData chunk in chunks)
        {
            SaveChunkToFile(chunk, worldData.dimensionID, worldData.seed);
            count++;
        }
    }

    public static void SaveChunkToFile(ChunkData chunkData, int _dimensionID, int _seed)
    {
        string chunkName = chunkData.position.x + "-" + chunkData.position.y;

        // Set our save location and make sure we have a saves folder ready to go.
        string savePath = Settings.AppSaveDataPath + "/saves/" + _seed + "/" + _dimensionID + "/chunks/";

        if (!Directory.Exists(savePath))
        {
            Directory.CreateDirectory(savePath);
        }

        // // TESTING
        // // for each block type create an array of 1 or 0 describing if that block type exists at a given position
        // // an 8-bit byte can store numbers from 0 (00000000) to 255 (11111111)
        // // each vertical slice in a world is given an 8 bit number and the number describes a 1 or zero at each of the 8 y values
        // // expand this idea to a 32 bit integer int32 and there are now 32 y levels
        // // 00000000000000000000000000000000 = 0 in 32 bit binary (int32) minimum
        // // 11111111111111111111111111111111 = 2,147,483,647 in 32 bit binary (int32) maximum
        // for(int i = 2; i < World.Instance.blockTypes.Length; i++)
        // {
        //     BinaryFormatter formatter = new BinaryFormatter(); // DEPRECIATED IN .NET due to insecure deserialization vulnerability https://devblogs.microsoft.com/dotnet/binaryformatter-removed-from-dotnet-9/
        //     FileStream stream;
        //     stream = new FileStream(savePath + chunkName + ".chunk-" + i, FileMode.Create); // overwrites any existing files by default
        //     //BinaryWriter w = new BinaryWriter(stream, System.Text.Encoding.UTF8);
        //     UInt16[] integerArray = chunkData.CreateChunkArray(chunkData, (byte)i);
        //     // test if all values are 0 then do not save
        //     formatter.Serialize(stream, integerArray); // save chunk array
        //     stream.Close();
        // }


        // saving byte array as binary file is faster than reading strings from text files
        // https://answers.unity.com/questions/1259263/fastest-way-to-read-in-data.html
        // BinaryWriter and BinaryReader are documented as safe alternatives to BinaryFormatter (insecure) https://learn.microsoft.com/en-us/dotnet/standard/serialization/binaryformatter-security-guide
        FileStream stream;
        stream = new FileStream(savePath + chunkName + ".chunk", FileMode.Create); // overwrites any existing files by default
        BinaryWriter w = new BinaryWriter(stream, System.Text.Encoding.UTF8);
        w.Write(chunkData.EncodeByteArray(chunkData));
        stream.Close();

        // // uses strings for a human readable format (slower). Kept for debugging
        // BinaryFormatter formatter = new BinaryFormatter(); // DEPRECIATED IN .NET due to insecure deserialization vulnerability https://devblogs.microsoft.com/dotnet/binaryformatter-removed-from-dotnet-9/
        // FileStream stream;
        // stream = new FileStream(savePath + chunkName + ".chunk", FileMode.Create); // overwrites any existing files by default
        // formatter.Serialize(stream, chunkData.EncodeString(chunkData));
        // stream.Close();
    }

    public static WorldData LoadWorldData(int _dimensionID, int _seed)
    {
        // loads world upon game start in world script
        string loadPath = Settings.AppSaveDataPath + "/saves/" + _seed + "/" + _dimensionID + "/";

        string path = loadPath + _seed + "-" + _dimensionID + ".worldData";
        if (File.Exists(path))
        {
            // BinaryFormatter formatter = new BinaryFormatter(); // DEPRECIATED IN .NET due to insecure deserialization vulnerability https://devblogs.microsoft.com/dotnet/binaryformatter-removed-from-dotnet-9/
            // FileStream stream = new FileStream(path, FileMode.Open);
            // WorldData worldData = formatter.Deserialize(stream) as WorldData;
            // worldData.singleChunk = false;
            // stream.Close();

            string jsonString = File.ReadAllText(path);
            jsonString = JsonSerializer.Deserialize<string>(jsonString)!;
            WorldData worldData = DecodeWorldData(jsonString);
            worldData.singleChunk = false;
            //UnityEngine.Debug.Log("loaded: " + jsonString);

            return new WorldData(worldData);
        }
        else // NO FILE FOUND CREATE NEW WORLD
        {
            WorldData worldData = new WorldData(_dimensionID, _seed);
            if (SettingsStatic.LoadedSettings.developerMode)
                worldData.creativeMode = true; // new worlds set value of creative mode from saved value
            else
                worldData.creativeMode = false;
            SettingsStatic.LoadedSettings.timeOfDay = 6.0f; // reset time of day to morning for new worlds
            FileSystemExtension.SaveSettings();

            worldData.singleChunk = true;

            return worldData;
        }
    }

    public static ChunkData LoadChunkFromFile(int _dimensionID, int _seed, Vector2Int position)
    {
        // loads chunks from file
        ChunkData chunkData = new ChunkData();

        string chunkName = position.x + "-" + position.y;

        // IMPORTANT: use SettingsStatic.LoadedSettings.worldSizeInChunks
        // worldSizeInChunks = 0, renders correctly but doesn't use saved data
        string loadPath = Settings.AppSaveDataPath + "/saves/" + _seed + "/" + _dimensionID + "/chunks/" + chunkName + ".chunk";

        // WAS FOR TESTING NEW SAVE DATA SYSTEM THAT USED 16 BIT INTEGERS, ABANDONED
        // ChunkData tempChunkData;
        // for(int i = 2; i < World.Instance.blockTypes.Length; i++)
        // {
        //     loadPath = Settings.AppSaveDataPath + "/saves/" + _seed + "-" + _worldCoord + "/chunks/" + chunkName + "-" + i + ".chunk";

        if (File.Exists(loadPath))
            {

                // // TESTING 16 BIT INTEGER SAVE DATA, ABANDONED
                // BinaryFormatter formatter = new BinaryFormatter(); // DEPRECIATED IN .NET due to insecure deserialization vulnerability https://devblogs.microsoft.com/dotnet/binaryformatter-removed-from-dotnet-9/
                // FileStream stream = new FileStream(loadPath, FileMode.Open);
                // UInt16[] intArray = formatter.Deserialize(stream) as UInt16[];
                // tempChunkData = chunkData.DecodeChunkArray(intArray);// TESTING
                // stream.Close();
                // for(int x = 0; x < VoxelData.ChunkWidth; x++)
                // {
                //     for (int z = 0; z < VoxelData.ChunkWidth; z++)
                //     {
                //         for(int y = 0; y < VoxelData.ChunkHeight; y++)
                //         {
                //             if(tempChunkData.map[x,y,z].id != 0)
                //                 chunkData.map[x,y,z].id = tempChunkData.map[x,y,z].id;
                //         }
                //     }
                // }

                // saving byte array as binary file is faster than reading strings from text files
                // https://answers.unity.com/questions/1259263/fastest-way-to-read-in-data.html
                // BinaryWriter and BinaryReader are documented as safe alternatives to BinaryFormatter (insecure) https://learn.microsoft.com/en-us/dotnet/standard/serialization/binaryformatter-security-guide
                FileStream stream;
                stream = new FileStream(loadPath, FileMode.Open, FileAccess.Read);
                BinaryReader r = new BinaryReader(stream, System.Text.Encoding.UTF8);
                int count = 2 + (VoxelData.ChunkWidth * VoxelData.ChunkWidth * VoxelData.ChunkHeight);
                byte[] byteArray = r.ReadBytes(count);
                chunkData = chunkData.DecodeByteArray(byteArray);
                stream.Close();

                // // uses strings for a human readable format (slower). Kept for debugging
                // BinaryFormatter formatter = new BinaryFormatter(); // DEPRECIATED IN .NET due to insecure deserialization vulnerability https://devblogs.microsoft.com/dotnet/binaryformatter-removed-from-dotnet-9/
                // FileStream stream = new FileStream(loadPath, FileMode.Open);
                // string str = formatter.Deserialize(stream) as string;
                // chunkData = chunkData.DecodeString(str);
                // stream.Close();
            }
            else
                chunkData = null;
        // }

        if (chunkData != null)
            return chunkData;
        else
            return null;
    }

    public static List<string> LoadChunkListFromFile(int _dimensionID, int _seed)
    {
        List<string> strArray = new List<string>();

        string path = Settings.AppSaveDataPath + "/saves/" + _seed + "/" + _dimensionID + "/chunks/";
        if(Directory.Exists(path))
        {
            foreach (string file in Directory.GetFiles(path))
            {
                //BinaryFormatter formatter = new BinaryFormatter(); // DEPRECIATED IN .NET due to insecure deserialization vulnerability https://devblogs.microsoft.com/dotnet/binaryformatter-removed-from-dotnet-9/
                //FileStream stream = new FileStream(file, FileMode.Open);
                //strArray.Add(formatter.Deserialize(stream) as string);
                //stream.Close();

                string jsonString = File.ReadAllText(file);
                strArray.Add(JsonSerializer.Deserialize<string>(jsonString)!);
            }
        }
        return strArray;
    }
}