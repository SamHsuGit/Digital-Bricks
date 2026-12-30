using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using System.Diagnostics;
using Unity.Profiling;
using System.IO.Compression;

public class World : MonoBehaviour
{
    // PUBLIC VARIABLES
    [Header("Shown For Debug")]
    public int playerCount = 0;
    public WorldData worldData;
    public bool multithreading = false;
    public bool setSpawnPos = false;

    [Header("Public Referenced By Others")]
    // Procedural World Generation Values
    [HideInInspector] public int dimensionID;
    [HideInInspector] public int seed;
    [HideInInspector] public int worldSizeInChunks;
    [HideInInspector] public bool isOverworld;
    
    // Cached Perlin Noise Map Values (10 2D perlin noise, 1 3D perlin noise, minecraft 1.18 uses 3 2D (continentalness, erosion, weirdness) and 3 3D (temp/humid/caves))
    [HideInInspector] public float continentalness = 0; // continentalness, defines distance from ocean
    [HideInInspector] public float erosion = 0; // erosion, defines how mountainous the terrain is
    [HideInInspector] public float peaksAndValleys = 0; // peaks and valleys
    [HideInInspector] public float weirdness = 0; // weirdness
    [HideInInspector] public float weirdnessLarge = 0; // weirdness large
    [HideInInspector] public float temperature = 0; // temperature, defines biome
    [HideInInspector] public float humidity = 0; // humidity, defines biome + cloud threshold
    [HideInInspector] public bool isAir = false; // used for 3D Perlin Noise pass
    [HideInInspector] public float continentalnessFactor = 0;
    [HideInInspector] public float erosionFactor = 0;
    [HideInInspector] public float peaksAndValleysFactor = 0;

    // eventually derive these values from original perlin noise samples
    private int terrainHeight = 32; // defines height of terrain in voxels (eventually derive from depth + peaks and valleys = terrainHeight like minecraft?)
    private float terrainHeightPercentChunk; // defines height of terrain as percentage of total chunkHeight

    [HideInInspector] public float fertility = 0; // defines structure size
    [HideInInspector] public float percolation = 0; // defines clouds?
    [HideInInspector] public int surfaceObType = 0; // based on fertility and structure size noise maps

    // Other Values
    [HideInInspector] public bool worldLoaded = false;
    [HideInInspector] public string preWorldLoadTime;
    [HideInInspector] public string worldLoadTime;
    [HideInInspector] public string debugTimer;
    [HideInInspector] public string chunkDrawTime;
    [HideInInspector] public string baseObString;
    [HideInInspector][NonSerialized] public List<Player> players = new List<Player>();
    [HideInInspector] public List<GameObject> baseObPieces = new List<GameObject>();
    [HideInInspector] public Biome biome;
    [HideInInspector] public Dimension dim;
    [HideInInspector] public int biomeID;
    [HideInInspector] public GameObject baseOb;
    [HideInInspector][NonSerialized] public object ChunkUpdateThreadLock = new object();
    [HideInInspector][NonSerialized] public object ChunkLoadThreadLock = new object();
    [HideInInspector][NonSerialized] public object ChunkListThreadLock = new object();
    [HideInInspector] public Material blockMaterial;

    [Range(0f, 1f)]
    public float globalLightLevel;
    public Color day;
    public Color night;

    [Header("Public References")]
    public GameObject mainCameraGameObject;
    public Lighting globalLighting;
    public GameObject loadingText;
    public GameObject loadingBackground;
    public CustomNetworkManager customNetworkManager;
    public Dimension[] dimensions;
    public GameObject worldPlayer;
    public Material blockMaterialLit;
    public Material blockMaterialUnlit;
    public Material blockMaterialTransparent;
    public PhysicsMaterial physicMaterial;
    public BlockType[] blockTypes;
    public GameObject[] voxelPrefabs;
    public GameObject[] voxelBitPrefabs;
    public PlacedBrick[] placedBricks;
    public AudioSource chunkLoadSound;
    public bool singleChunk = true;
    public bool drawVBO = false;

    // public chunk update lists, dictionaries, queues used by Chunk script
    [HideInInspector][NonSerialized] public Dictionary<ChunkCoord, Chunk> chunksDict = new Dictionary<ChunkCoord, Chunk>();
    [HideInInspector] public List<ChunkCoord> activeChunks = new List<ChunkCoord>();
    [HideInInspector] public List<Chunk> chunksToUpdate = new List<Chunk>();
    [HideInInspector][NonSerialized] public Queue<Chunk> chunksToDraw = new Queue<Chunk>();
    [HideInInspector] public static World Instance { get { return _instance; } }

    // PRIVATE VARIABLES
    private float biomeScale;
    private float biomeOffset;
    private float step;
    //private int upperWorldLimit;
    //private int lowerWorldLimit;
    private float cloudHeightPercent;
    private int upperTerrainHeight;
    private int undergroundTerrainHeight;
    private int numberOfBiomes;
    private int blockIDprocGen = 1; // leftover, was 11, now set as barrier
    private int blockIDbase = 12;
    private bool applyingModifications;
    private int loadDistance;
    private bool undrawVBO = true;
    private bool undrawVoxels = true;
    private bool farlandsDetected = false;

    private bool useBiomes = true;
    private bool drawLodes = true;
    private bool drawSurfaceObjects = true;

    private int viewDistance;
    private int undrawDistance;
    private int VBORenderDistanceInChunks; // acts as a radius like drawDistance

    private Biome[] biomes;
    private Chunk[,] chunks;
    private List<ChunkCoord> previouslyActiveChunks = new List<ChunkCoord>();
    private List<ChunkCoord> activeChunksVBOList = new List<ChunkCoord>();
    private List<ChunkCoord> activeChunksVBOListCopy = new List<ChunkCoord>();

    private List<ChunkCoord> playerChunkCoords = new List<ChunkCoord>();
    private List<ChunkCoord> playerChunkCoordsCopy = new List<ChunkCoord>();
    private List<ChunkCoord> playerLastChunkCoords = new List<ChunkCoord>();
    private List<ChunkCoord> playerLastChunkCoordsCopy = new List<ChunkCoord>();

    private Dictionary<Player, GameObject> playerGameObjects = new Dictionary<Player, GameObject>();
    private List<Player> playersCopy = new List<Player>();
    [NonSerialized] public Queue<Queue<VoxelMod>> modifications = new Queue<Queue<VoxelMod>>();
    private Dictionary<Vector3, GameObject> objectDictionary = new Dictionary<Vector3, GameObject>();

    private Thread ChunkUpdateThread;
    private Camera mainCamera;
    private Stopwatch worldLoadStopWatch;
    private Stopwatch chunkDrawStopWatch;
    private Stopwatch debugStopWatch;
    private Vector3 defaultSpawnPosition;

    // use spline points to define terrain shape like in https://www.youtube.com/watch?v=CSa5O6knuwI&t=1198s
    private Vector2[] continentalnessSplinePoints;
    private Vector2[] erosionSplinePoints;
    private Vector2[] peaksAndValleysSplinePoints;
    private Vector2[] weirdnessSplinePoints;
    private Vector2[] biomeSplinePoints;
    private Vector2[] continentSizeSplinePoints;

    // hard coded values
    //private const int airBorderInChunks = 2;
    private const float seaLevelThresholdSplinePoints = 0.5f;
    private const float seaLevelPercentChunk = 0.24f;
    private const float mainlandElevationPercent = 0.05f;
    private const float plateauElevationPercent = 0.25f;
    private const float continentalnessAmplitudeA = 0.4f; // heights of peaks (higher = higher)
    private float continentalnessFrequencyB = 0.03f; // size of islands (higher value = smaller island) varies with worldcoord from 0.01 to 0.1
    private const float continentalnessOffset = 64f;
    private const float UpperTerrainHeightPercent = 0.5f;

    //private const int LOD0threshold = 1;

    private static readonly ProfilerMarker s_PreparePerfMarker = new ProfilerMarker("MySystem.Prepare");
    private static readonly ProfilerMarker s_SimulatePerfMarker = new ProfilerMarker(ProfilerCategory.Ai, "MySystem.Simulate");

    private static World _instance;

    private void Awake()
    {
        step = 1f / VoxelData.ChunkHeight;
        worldSizeInChunks = VoxelData.WorldSizeInChunks;
        //upperWorldLimit = worldSizeInChunks - airBorderInChunks - 1;
        //lowerWorldLimit = airBorderInChunks + 1;
        upperTerrainHeight = Mathf.FloorToInt(UpperTerrainHeightPercent * VoxelData.ChunkHeight);

        singleChunk = true;
        drawVBO = false;

        if (Settings.WebGL) // settings for WebGL compatibility
        {
            useBiomes = true;
            drawLodes = true;
            drawSurfaceObjects = true;
            viewDistance = 3;
            undrawDistance = viewDistance * 4;
            multithreading = false;
        }
        else //get from settings file
        {
            viewDistance = SettingsStatic.LoadedSettings.viewDistance;
            undrawDistance = SettingsStatic.LoadedSettings.viewDistance * 4;
        }
        debugTimer = "notMeasured";

        if(Settings.WebGL)
            blockMaterial = blockMaterialLit;
        else if (SettingsStatic.LoadedSettings.graphicsQuality == 0)
            blockMaterial = blockMaterialUnlit;
        else
            blockMaterial = blockMaterialLit;

        worldLoadStopWatch = new Stopwatch();
        chunkDrawStopWatch = new Stopwatch();
        debugStopWatch = new Stopwatch();
        worldLoadStopWatch.Start();
        chunks = new Chunk[worldSizeInChunks, worldSizeInChunks]; // set size of array from saved value
        defaultSpawnPosition = Settings.DefaultSpawnPosition;
        mainCamera = mainCameraGameObject.GetComponent<Camera>();
        UnityEngine.Random.InitState(seed);

        // initialized, try to reset when players join
        SetUndrawVoxels();

        playerCount = 0;
        if (useBiomes)
            biomeScale = 0.04f; // smaller value = larger biomes
        biomeOffset = SettingsStatic.LoadedSettings.seed;

        // lowest acceptable drawDistance is 1
        if (!Settings.WebGL && SettingsStatic.LoadedSettings.viewDistance < 1)
            SettingsStatic.LoadedSettings.viewDistance = 1;

        VBORenderDistanceInChunks = SettingsStatic.LoadedSettings.viewDistance - 1; // keep studs render distance lower than viewDistance to avoid errors.

        // If the instance value is not null and not *this*, we've somehow ended up with more than one World component.
        // Since another one has already been assigned, delete this one.
        if (_instance != null && _instance != this)
            Destroy(gameObject);
        // Else set this to the instance.
        else
            _instance = this;
        
        // define spline points to define terrain shape like in https://www.youtube.com/watch?v=CSa5O6knuwI&t=1198s
        // guide: keep at least 0.02 between shelves to create stark contrast, jumping height too fast stretches terrain
        continentalnessSplinePoints = new Vector2[] // low continentalness = ocean
        {
            // rules: leave 0.2 between shelves, do not increase more than 0.3 between shelves
            // for aesthetic gameplay purposes make 50% of world ocean
            // use noise to vary scale of continentalness to make large continents or small islands
            new Vector2(0.000f, seaLevelPercentChunk - 0.20f), // deep ocean
            new Vector2(seaLevelThresholdSplinePoints - 0.500f, seaLevelPercentChunk - 0.18f), // deep ocean
            new Vector2(seaLevelThresholdSplinePoints - 0.490f, seaLevelPercentChunk - 0.06f), // ocean
            new Vector2(seaLevelThresholdSplinePoints - 0.010f, seaLevelPercentChunk - 0.05f), // ocean
            new Vector2(seaLevelThresholdSplinePoints, seaLevelPercentChunk), // mainland height
            new Vector2(seaLevelThresholdSplinePoints + 0.099f, seaLevelPercentChunk + step * 4),
            new Vector2(seaLevelThresholdSplinePoints + 0.100f, seaLevelPercentChunk + plateauElevationPercent), // plateau
            new Vector2(1.000f, seaLevelPercentChunk + plateauElevationPercent + step),
        };

        // badlands, eroded badlands -  controlled by erosion
        // river - controlled by erosion
        erosionSplinePoints = new Vector2[] // high erosion = lowers terrain height to create rivers
        {
            new Vector2(0.00f, 0.00f),
            new Vector2(0.49f, 0.00f),
            new Vector2(0.50f, step * 5f),
            new Vector2(1.00f, step * 10f),
        };

        // jagged peaks - controlled by peaks and valleys
        peaksAndValleysSplinePoints = new Vector2[] // adds peaks
        {
            new Vector2(0.00f, 0.10f), // little hills
            new Vector2(0.05f, 0.00f),
            new Vector2(0.59f, 0.00f),
            new Vector2(0.60f, 0.05f),
            new Vector2(0.80f, 0.10f),
            new Vector2(0.85f, 0.50f),// peaks
            new Vector2(1.00f, 0.70f), // peaks
        };

        // weirdness - exposes 3d noise above terrain elevation
        weirdnessSplinePoints = new Vector2[]
        {
            new Vector2(0.00f, 0.00f),
            new Vector2(0.75f, 0.35f),
            new Vector2(0.76f, 0.99f),
            new Vector2(1.00f, 0.99f),
        };

        biomeSplinePoints = new Vector2[] // determines biome from input float (used to modify distribution)
        {
            new Vector2(0.10f, 0.10f), // 
            new Vector2(0.20f, 0.20f), // 
            new Vector2(0.30f, 0.30f), // 
            new Vector2(0.40f, 0.40f), // 
            new Vector2(0.50f, 0.50f), // 
            new Vector2(0.60f, 0.60f), // 
            new Vector2(0.70f, 0.70f), // 
            new Vector2(0.80f, 0.80f), // 
            new Vector2(0.90f, 0.90f), // 
        };

        // not used with old terrain Gen, only used for islands which was commented out due to predictable nature of islands
        continentSizeSplinePoints = new Vector2[]
        {
            // used for worldSize of 20
            // new Vector2(0.00f, 0.2f),
            // new Vector2(0.05f, 0.2f),
            // new Vector2(0.06f, 0.07f),
            // new Vector2(0.10f, 0.07f),
            // new Vector2(0.11f, 0.02f),
            // new Vector2(1.00f, 0.009f),

            // // used for testing
            new Vector2(0.00f, 0.02f),
            new Vector2(1.00f, 0.02f),
        };
    }

    private void Start()
    {

        //// Tried to set for SceneObject vs manually inputing into an array in inspector (doesn't work)
        //voxelPrefabs = new GameObject[blockTypes.Length];
        //voxelBitPrefabs = new GameObject[blockTypes.Length];
        //for (int i = 0; i < blockTypes.Length; i++)
        //{
        //    voxelPrefabs[i] = blockTypes[i].voxelPrefab;
        //    voxelBitPrefabs[i] = blockTypes[i].voxelBitPrefab;
        //}

        setSpawnPos = false;
        worldLoaded = false;

        if(!Settings.WebGL)
        {
            worldData = SaveSystem.LoadWorldData(dimensionID, seed); // sets the worldData to the value determined by planetNumber and seed which are both set in the GameManger Script
            if(dimensionID == 0)
                singleChunk = worldData.singleChunk;
            if (worldData.dimensionID > dimensions.Length - 1 || dimensionID > dimensions.Length - 1) // out of bounds check
            {
                worldData.dimensionID = 0;
                dimensionID = 0;
            }
                
        }
        SetWorldData(dimensionID);

        if (worldData.dimensionID == 0) // cache result for use in GetVoxel
            isOverworld = true;
        else
            isOverworld = false;

        if (Settings.Platform == 2 || Settings.WebGL)
            blockTypes[blockIDbase].voxelBoundObject = null;
        else
        {
            //LoadSpawnedPiecesOnlinePlay(); // broken for online play, commented out

            blockTypes[blockIDbase].voxelBoundObject = baseOb;

            if (Settings.OnlinePlay)
            {
                customNetworkManager.spawnPrefabs.Add(LDrawImportRuntime.Instance.baseOb);
                customNetworkManager.spawnPrefabs.Add(LDrawImportRuntime.Instance.projectileOb);
            }
        }

        Shader.SetGlobalFloat("minGlobalLightLevel", VoxelData.minLightLevel);
        Shader.SetGlobalFloat("maxGlobalLightLevel", VoxelData.maxLightLevel);

        LoadWorldChunks();

        SetGlobalLightValue();
        SaveSystem.SaveWorldDataToFile(worldData, this);
        worldPlayer.transform.position = defaultSpawnPosition;

        JoinPlayer(worldPlayer); // needed to load world before player joins?

        if (multithreading)
        {
            ChunkUpdateThread = new Thread(new ThreadStart(ThreadedUpdate));
            ChunkUpdateThread.Start();
        }

        globalLighting.gameObject.SetActive(true);

        if (Settings.OnlinePlay)
        {
            loadingText.SetActive(false);
            loadingBackground.GetComponent<CanvasGroup>().alpha = 0;
        }

        if(Settings.Platform != 2)
            mainCamera.enabled = false;

        Settings.WorldLoaded = true;

        worldLoadStopWatch.Stop();
        TimeSpan ts = worldLoadStopWatch.Elapsed;
        worldLoadTime = String.Format("{0:00}:{1:00}:{2:00}.{3:00}", ts.Hours, ts.Minutes, ts.Seconds, ts.Milliseconds / 10);

        if (!Settings.WebGL && !worldData.singleChunk)
            drawVBO = true;
        else
            drawVBO = false;
    }

    public void LoadSpawnedPiecesOnlinePlay()
    {
        if (Settings.OnlinePlay && baseObString != null)
        {
            if(SettingsStatic.LoadedSettings.loadLdrawBaseFile)
            {
                baseOb = LDrawImportRuntime.Instance.ImportLDrawOnline("baseNew", baseObString, LDrawImportRuntime.Instance.importPosition, true); // needs to have unique name (not base) for multiplayer
                LDrawImportRuntime.Instance.baseOb = baseOb;
                baseOb.transform.position = LDrawImportRuntime.Instance.importPosition;
            }
        }
    }

    public int GetGalaxy(int planetNumber)
    {
        int galaxy = Mathf.CeilToInt(planetNumber / 64.0f);
        return galaxy;
    }

    public int GetSystem(int planetNumber)
    {
        int solarSystem = Mathf.CeilToInt(planetNumber / 8.0f);
        return solarSystem;
    }

    public int GetDistToStar(int _dimensionID)
    {
        int solarSystem = Mathf.CeilToInt(_dimensionID / 8.0f);
        int distToStar = (int)(_dimensionID - 8.0f * (solarSystem - 1));
        return distToStar;
    }

    public int GetSeedFromSpaceCoords (int galaxy, int solarSystem, int distToStar)
    {
        int planetNumber = (int)((galaxy - 1) * 64.0f + (solarSystem - 1) * 8.0f + distToStar);
        return planetNumber;
    }

    public void SetWorldData(int _dimensionID)
    {
        //override worldData with planet data for specific planets in our solar system, otherwise randomize the blockIDs/colors
        int minRandBlockID = 2;
        int maxRandBlockID = 10;
        int numberofHardcodedDimensions = 18;
        int distToStar = GetDistToStar(_dimensionID);

        if (_dimensionID <= numberofHardcodedDimensions) // 8 planets + 9 solid colored planets
        {
            if (_dimensionID > dimensions.Length - 1)
                _dimensionID = 0;

            dim = dimensions[_dimensionID];
            //UnityEngine.Debug.Log("dimension id = " + _dimensionID);

            // worldData.blockIDsubsurface = dimension.blockIDsubsurface;
            // worldData.blockIDwater = dimension.blockIDwater;
            worldData.hasAtmosphere = dim.hasAtmosphere;
            worldData.biomes = dim.biomes; // controls which biomes the world has
        }
        if (_dimensionID > numberofHardcodedDimensions) // random colored planets based on proximity to star
        {
            //randomize blockIDs based on seed values
            // Default ProcGen values based on seed
            worldData.biomes[0].surfaceBlock = (byte)UnityEngine.Random.Range(minRandBlockID, maxRandBlockID);
            worldData.biomes[1].surfaceBlock = (byte)UnityEngine.Random.Range(minRandBlockID, maxRandBlockID);
            worldData.biomes[2].surfaceBlock = (byte)UnityEngine.Random.Range(minRandBlockID, maxRandBlockID);
            worldData.biomes[3].surfaceBlock = (byte)UnityEngine.Random.Range(minRandBlockID, maxRandBlockID);
            worldData.biomes[4].surfaceBlock = (byte)UnityEngine.Random.Range(minRandBlockID, maxRandBlockID);
            worldData.biomes[5].surfaceBlock = (byte)UnityEngine.Random.Range(minRandBlockID, maxRandBlockID);
            worldData.biomes[6].surfaceBlock = (byte)UnityEngine.Random.Range(minRandBlockID, maxRandBlockID);
            worldData.biomes[7].surfaceBlock = (byte)UnityEngine.Random.Range(minRandBlockID, maxRandBlockID);
            worldData.biomes[8].surfaceBlock = (byte)UnityEngine.Random.Range(minRandBlockID, maxRandBlockID);
            if (distToStar < 2 || distToStar > 5) // if distToStar is too close or far (too hot/cold)
            {
                worldData.hasAtmosphere = false; // world has no atmosphere
            }
            else
            {
                worldData.hasAtmosphere = true; // world has atmosphere
            }
            worldData.biomes = new Biome[9]; // controls which biomes the world has
            for(int i = 0; i < worldData.biomes.Length; i++)
                worldData.biomes[i] = new Biome();
        }
        biomes = worldData.biomes;
        numberOfBiomes = biomes.Length;
    }

    public void LoadWorldChunks()
    {
        // loadDistance must always be greater than viewDistance, the larger the multiplier, the less frequent load times but takes time to pre-compute
        if (!Settings.WebGL && worldSizeInChunks < 100)
            loadDistance = SettingsStatic.LoadedSettings.viewDistance;
        else if (!Settings.WebGL)
            loadDistance = Mathf.CeilToInt(SettingsStatic.LoadedSettings.viewDistance * 1.333f); // optimal loadDistance provides enough world to hide edges with low load time (7 sec)
        else
            loadDistance = Mathf.CeilToInt(viewDistance * 1.333f * 1);

        if (!SettingsStatic.LoadedSettings.developerMode)
            loadDistance = Mathf.CeilToInt(viewDistance * 1); // larger load distance for regular mode allows chunks to be pre-computed for better performance

        for (int x = (worldSizeInChunks / 2) - loadDistance; x < (worldSizeInChunks / 2) + loadDistance; x++)
        {
            for (int z = (worldSizeInChunks / 2) - loadDistance; z < (worldSizeInChunks / 2) + loadDistance; z++)
                worldData.LoadChunkFromFile(new Vector2Int(x, z));
        }
    }

    public void JoinPlayer(GameObject playerGameObject)
    {
        Player player;

        if (playerGameObject == worldPlayer)
        {
            player = new Player(playerGameObject, "WorldPlayer"); // world player is needed to generate the world before the player is added
            players.Add(player);
        }
        else if(Settings.WebGL)
        {
            player = playerGameObject.GetComponent<Controller>().player;
            players.Add(player);
        }
        else if (Settings.Platform != 2) // if platform != mobile
        {
            player = playerGameObject.GetComponent<Controller>().player;
            players.Add(player);
        }
        else // must be mobile (VR)
        {
            player = new Player(playerGameObject, "VR Player");
            players.Add(player);
        }

        playerGameObjects.Add(player, player.playerGameObject);

        // Set player position from save file
        if (Settings.Platform != 2 && IsGlobalPosInsideBorder(player.spawnPosition)) // if the player position is in world border move to default spawn position
        {
            CharacterController charController = playerGameObject.GetComponent<CharacterController>();
            bool playerCharControllerActive = charController.enabled; // save active state of player character controller to reset to old value after teleport
            charController.enabled = false; // disable character controller since this prevents teleporting to saved locations
            playerGameObject.transform.position = player.spawnPosition; // teleport player to saved location OR default spawn position
            charController.enabled = playerCharControllerActive; // reset character controller to previous state we saved earlier
        }
        else // if player pos is not in world
        {
            playerGameObject.transform.position = defaultSpawnPosition; // spawn at world spawn point
        }
            

        ChunkCoord coord = GetChunkCoordFromVector3(playerGameObject.transform.position);
        playerChunkCoords.Add(coord);
        playerLastChunkCoords.Add(playerChunkCoords[playerCount]);

        int firstLoadDrawDistance;

        if (playerCount < 1 && playerGameObject.transform.position == defaultSpawnPosition) // for world player
            firstLoadDrawDistance = loadDistance; // SettingsStatic.LoadedSettings.drawDistance; // first load distance is just large enough to render world for world player
        else
            firstLoadDrawDistance = loadDistance; // consider making same to ensure older PCs can still perform this

        if (firstLoadDrawDistance < loadDistance) // checks to ensure that firstLoadDrawDistance is at least as large as loadDistance
            firstLoadDrawDistance = loadDistance;


        FirstCheckViewDistance(firstLoadDrawDistance); // draw the default spawn chunk

        playerCount++;

        SetUndrawVoxels();
    }

    public void SetUndrawVoxels()
    {
        undrawVoxels = true;
        if ((!Settings.OnlinePlay && playerCount > 2)) // cannot undraw voxels in local splitscreen with more than 1 player regardless of graphics settings
            undrawVoxels = false;
        else if (!Settings.WebGL && SettingsStatic.LoadedSettings.graphicsQuality == 3) // if local splitscreen (singleplayer) or online and graphics settings are set to ultra
            undrawVoxels = false;
        undrawVBO = undrawVoxels; // set same as undrawVoxels
    }

    public void SetGlobalLightValue () {

        Shader.SetGlobalFloat("GlobalLightLevel", globalLightLevel);
        Camera.main.backgroundColor = Color.Lerp(night, day, globalLightLevel);
    }

    private void Update()
    {
        //SetGlobalLightValue(); // for testing

        if (!Settings.WebGL && !worldLoaded) // don't continue with main loop if world has not been loaded.
            return;

        if(drawVBO)
            activeChunksVBOListCopy = new List<ChunkCoord>(activeChunksVBOList);
        if (drawVBO)
            activeChunksVBOList.Clear();

        // create copies of the lists to use so the original lists can be modified during the update loop (was causing errors)
        playersCopy = players;
        playerChunkCoordsCopy = playerChunkCoords; // playerChunkCoords is a placeholder so new players can join while playerChunkCoordsCopy is used in update loop
        playerLastChunkCoordsCopy = playerLastChunkCoords;

        for (int i = 0; i < playersCopy.Count; i++) // for all players (need to include worldplayer here since we do not know if the world player was added first or not, later check if worldplayer)
        {
            // if the player disconnected, remove their gameobject from the dictionary and go to the next dictionary value
            if (playersCopy[i] == null)
            {
                playersCopy.RemoveAt(i);
                playerChunkCoordsCopy.RemoveAt(i);
                playerLastChunkCoordsCopy.RemoveAt(i);
                continue;
            }

            // if the player is not the worldPlayer (checks for null players if the client disconnects before host). Also ensures that the chunk coords and players have same number of indices
            if (playersCopy[i].playerGameObject != worldPlayer && playersCopy[i].playerGameObject != null && playersCopy.Count == playerChunkCoordsCopy.Count)
            {
                playerChunkCoordsCopy[i] = GetChunkCoordFromVector3(playerGameObjects[playersCopy[i]].transform.position); // get the current chunkCoords for given player camera

                // Only update the chunks if the player has moved from the chunk they were previously on.
                if (!playerChunkCoordsCopy[i].Equals(playerLastChunkCoordsCopy[i]))
                {

                    CheckViewDistance(playerChunkCoordsCopy[i], i); // re-draw chunks
                    if (drawVBO)
                        CheckVBODrawDist(playerChunkCoordsCopy[i], i); // re-draw studs
                }
            }
        }

        if (!multithreading)
        {
            if (!applyingModifications)
                ApplyModifications();

            if (chunksToUpdate.Count > 0)
                UpdateChunks();
        }

        if (chunksToDraw.Count > 0)
        {
            {
                chunkDrawStopWatch.Start();

                if (chunksToDraw.Peek().isEditable)
                    chunksToDraw.Dequeue().CreateMesh();

                chunkDrawStopWatch.Stop();
                TimeSpan ts = chunkDrawStopWatch.Elapsed;
                chunkDrawTime = String.Format("{0:00}:{1:00}:{2:00}.{3:00}", ts.Hours, ts.Minutes, ts.Seconds, ts.Milliseconds / 10);
            }
        }

        if (drawVBO)
        {
            foreach (Player p in players)
            {
                foreach (ChunkCoord c in p.chunksToAddVBO)
                {
                    if (!activeChunksVBOList.Contains(c))
                        activeChunksVBOList.Add(c); // complile master list of chunks to draw objects
                }
            }
        }

        if (drawVBO)
        {
            foreach (ChunkCoord c in activeChunksVBOList)
            {
                AddVBOToChunk(c); // add voxel bound objects in chunksToDrawVBOList
            }
        }

        if (drawVBO)
        {
            foreach (ChunkCoord c in activeChunksVBOList)
            {
                if (activeChunksVBOListCopy.Contains(c))
                    activeChunksVBOListCopy.Remove(c);
            }
        }

        if (drawVBO && undrawVBO)
        {
            foreach (ChunkCoord c in activeChunksVBOListCopy)
            {
                RemoveVBOFromChunk(c); // remove voxel bound objects in previousChunksToDrawVBOList
            }
        }

        using (s_SimulatePerfMarker.Auto())
        {

        }
    }

    public void AddChunkToUpdate(Chunk chunk) // used to force a chunk to update, maybe like when growing a tree?
    {
        AddChunkToUpdate(chunk, false);
    }

    public void AddChunkToUpdate(Chunk chunk, bool insert)
    {
        // Lock list to ensure only one thing is using the list at a time.
        lock (ChunkUpdateThreadLock)
        {
            // Make sure update list doesn't already contain chunk.
            if (!chunksToUpdate.Contains(chunk))
            {
                // If insert is true, chunk gets inserted at the top of the list.
                if (insert)
                    chunksToUpdate.Insert(0, chunk);
                else
                    chunksToUpdate.Add(chunk);
            }
        }
    }

    void CheckVBODrawDist(ChunkCoord playerChunkCoord, int player)
    {
        if (drawVBO)
        {
            players[player].chunksToAddVBO.Clear();

            // Loop through all chunks currently within view distance of the player.
            for (int x = playerChunkCoord.x - VBORenderDistanceInChunks; x < playerChunkCoord.x + VBORenderDistanceInChunks; x++)
            {
                for (int z = playerChunkCoord.z - VBORenderDistanceInChunks; z < playerChunkCoord.z + VBORenderDistanceInChunks; z++)
                {
                    ChunkCoord thisChunkCoord = new ChunkCoord(x, z);

                    // If the current chunk is in the world...
                    if (IsChunkInWorld(thisChunkCoord))
                    {
                        if (!players[player].chunksToAddVBO.Contains(thisChunkCoord)) // if the list doesn't already contain this value
                            players[player].chunksToAddVBO.Add(thisChunkCoord); // mark chunk to draw objects
                    }
                }
            }
        }
    }

    void CheckViewDistance(ChunkCoord playerChunkCoord, int player)
    {
        playerLastChunkCoords[player] = playerChunkCoord;

        // if toggled, delete unused chunks to save memory
        if (undrawVoxels)
        {
            previouslyActiveChunks = new List<ChunkCoord>(activeChunks);
            activeChunks.Clear();
        }

        // Loop through all chunks currently within view distance of the player.
        for (int x = playerChunkCoord.x - viewDistance; x < playerChunkCoord.x + viewDistance; x++)
        {
            for (int z = playerChunkCoord.z - viewDistance; z < playerChunkCoord.z + viewDistance; z++)
            {
                ChunkCoord thisChunkCoord = new ChunkCoord(x, z);

                // If the current chunk is in the world...
                if (IsChunkInWorld(thisChunkCoord))
                {
                    // Check if its in view distance, if not, mark it to be re-drawn.
                    if (chunks[x, z] == null) // if the chunks array is empty at thisChunkCoord
                        chunks[x, z] = new Chunk(thisChunkCoord); // adds this chunk to the array at this position - CREATING NEW CHUNKS TAKES UP 90% OF CPU TIME WHEN PROFILING WHEN RUNNING THE POPULATE > GET VOXEL FUNCTION (Profiling get voxel runs out of memory)

                    if(!singleChunk)
                        chunks[x, z].isActive = true;
                    activeChunks.Add(thisChunkCoord); // marks chunk to be re-drawn by thread
                }

                // if this chunk coord is in the previous list, remove it so it doesn't get undrawn
                for (int i = 0; i < previouslyActiveChunks.Count; i++)
                {
                    if (previouslyActiveChunks[i].Equals(thisChunkCoord))
                        previouslyActiveChunks.RemoveAt(i);
                }
            }
        }

        // Any chunks left in the previousActiveChunks list are no longer in the player's view distance, so loop through and disable them (i.e. mark to un-draw them).
        foreach (ChunkCoord c in previouslyActiveChunks)
            chunks[c.x, c.z].isActive = false; // marks chunks to be un-drawn

        // for all loaded chunks in the world (regardless of previouslyActiveChunks list)
        foreach (Chunk c in chunks)
        {
            if (c != null)
            {
                // if the current active chunk is within the undraw distance
                if (c.coord.x < playerChunkCoord.x + undrawDistance && c.coord.x > playerChunkCoord.x - undrawDistance && c.coord.z < playerChunkCoord.z + undrawDistance && c.coord.z > playerChunkCoord.z - undrawDistance)
                    chunks[c.coord.x, c.coord.z].isActive = true;
                else
                {
                    chunks[c.coord.x, c.coord.z].isActive = false;
                    //Destroy(chunks[c.coord.x, c.coord.z].chunkObject); // doesn't properly remove object
                }
            }
        }
    }

    void ThreadedUpdate()
    {
        // the loop where the chunk draw occurs, this operation is on a separate thread from the main thread
        // main thread does things like take input and move character, so we move this off the main thread to keep things smooth

        while (true) // infinite loop
        {
            if (!applyingModifications)
                ApplyModifications();

            if (chunksToUpdate.Count > 0)
            {
                UpdateChunks();
            }
        }
    }

    // called during the threaded chunk draw and world update
    void UpdateChunks()
    {
        lock (ChunkUpdateThreadLock)
        {
            chunksToUpdate[0].UpdateChunk(); // Update Chunk (draw previous chunks)

            if (!activeChunks.Contains(chunksToUpdate[0].coord)) // if the activeChunks does not contain the chunksToUpdate
                activeChunks.Add(chunksToUpdate[0].coord); // add it to activeChunks at end of list
            chunksToUpdate.RemoveAt(0); // remove previously drawn chunk from start of list
        }
    }

    void FirstCheckViewDistance(int firstDrawDistance) // load first chunks independent of player join
    {
        ChunkCoord _spawnChunkCoord = GetChunkCoordFromVector3(Settings.DefaultSpawnPosition);

        //playerLastChunkCoords[playerIndex] = playerChunkCoord;

        for (int x = _spawnChunkCoord.x - firstDrawDistance; x < _spawnChunkCoord.x + firstDrawDistance; x++)
        {
            for (int z = _spawnChunkCoord.z - firstDrawDistance; z < _spawnChunkCoord.z + firstDrawDistance; z++)
            {
                ChunkCoord thisChunkCoord = new ChunkCoord(x, z);

                // If the current chunk is in the world...
                if (IsChunkInWorld(thisChunkCoord))
                {
                    // Check if its in view distance, if not, mark it to be re-drawn.
                    if (chunks[x, z] == null) // if the chunks array is empty at thisChunkCoord
                    {
                        chunks[x, z] = new Chunk(thisChunkCoord); // adds this chunk to the array at this position
                    }
                    activeChunks.Add(thisChunkCoord); // sends chunks to thread to be re-drawn
                }
            }
        }

        for(int i = 0; i < chunksToUpdate.Count; i++)
            chunksToUpdate[i].UpdateChunk(); // draw previous chunks during first world draw

        worldLoaded = true;
    }

    byte TerrainGenAlgorithm02Grid(Vector3Int globalPos, byte _blockID)
    {
        farlandsDetected = true;
        byte voxelValue = 0;

        int dist = 8;
        if (globalPos.x % dist == 0 && globalPos.y % dist == 0)
            voxelValue = _blockID;
        else if (globalPos.z % dist == 0 && globalPos.y % dist == 0)
            voxelValue = _blockID;
        else if (globalPos.x % dist == 0 && globalPos.z % dist == 0)
            voxelValue = _blockID;

        return voxelValue;
    }

    byte TerrainGenAlgorithm03Points(Vector3Int globalPos, byte _blockID)
    {
        farlandsDetected = true;
        byte voxelValue = 0;

        int dist = 8;
        if (globalPos.x % dist == 0 && globalPos.y % dist == 0 && globalPos.z % dist == 0)
            voxelValue = _blockID;

        return voxelValue;
    }

    byte TerrainGenAlgorithm01Noise3D(Vector3Int globalPos)
    {
        farlandsDetected = true;
        byte voxelValue = 0;

        // 3D noise aka swiss cheese top and bottom only
        //if(globalPos.y > VoxelData.ChunkHeight * 0.5f && globalPos.y < VoxelData.ChunkHeight * 0.7f)
        //    voxelValue = 0;
        //else
        //{
        //    if(Noise.Get3DPerlin(globalPos, 0, 0.1f, 0.5f))
        //    voxelValue = 13;
        //    else
        //        voxelValue = 0;
        //}

        if (Noise.Get3DPerlin(globalPos, 12f, 0.1f, 0.45f))
            return 0;
        else
        {
            terrainHeight = globalPos.y;
            voxelValue = biome.surfaceBlock;
        }

        return voxelValue;
    }

    byte TerrainGenAlgorithm04Farlands(Vector3Int globalPos)
    {
        farlandsDetected = true;
        byte voxelValue = 13; // grass dirt as default, would be overridden later

        Vector3Int newPos = new Vector3Int(globalPos.x, globalPos.y, 12);
        if (Noise.Get3DPerlin(newPos, 0, 0.1f, 0.5f))
            voxelValue = 0;

        return voxelValue;
    }

    public byte GetVoxel(Vector3Int globalPos)
    {
        //if (globalPos.y >= VoxelData.ChunkHeight)
        //    return 0; // air at top of chunk to avoid rendering bug (doesn't work)

        // The main algorithm used in the procedural world generation
        // used to determine voxelID at each position in a chunk if not previously calculated.
        // Runs whenever voxel ids need to be calculated (only modified voxels are saved to the serialized file).
        // optimize to try to determine blockID in the fastest way possible
        // try to calculate the most common block type first to minimize the # of checked conditions we run for each global position.
        // run the CalculateTerrainHeight first to separate code into above terrain height and below terrain height

        // TERRAIN GEN ALGORITHM FOLLOWS THIS GENERAL ORDER (IN ORDER OF MOST COMMON FIRST)
        // DETERMINE IF BLOCK IS ABOVE/BELOW TERRAIN HEIGHT
        // DETERMINE BIOME (used for clouds, caves, surface)
        // IF ABOVE TERRAIN HEIGHT (60% of voxels)
            // CLOUDS, ISLANDS
        // IF BELOW TERRAIN HEIGHT (30% of voxels)
            // 3D NOISE PASS (Air, Block, Water)
            // CAVES (carve out air)
            // LODES (carve out ores)
            // BEDROCK, STRATA LAYERS
        // IF AT TERRAIN HEIGHT (10% of voxels)
            // SURFACE BLOCKS, STRUCTURES
        // WATER

        int yGlobalPos = Mathf.FloorToInt(globalPos.y); //cached for later
        Vector2 xzCoords = new Vector2(Mathf.FloorToInt(globalPos.x), Mathf.FloorToInt(globalPos.z)); // cached for later
        byte voxelValue = 0; // init
        bool convertedFromAirToWater = false; // init

        /* IMMUTABLE PASS */

        // // testing shows for even simple terrain algorithms, only so many voxels can be processed at once...
        // if(yGlobalPos < VoxelData.ChunkHeight * 0.25f)
        //     return 3;
        // else
        //     return 0;

        // // Air border (testing) for small worlds only
        // if (globalPos.x > upperWorldLimit * VoxelData.ChunkWidth)
        //     return 0;
        // else if (globalPos.x < lowerWorldLimit * VoxelData.ChunkWidth)
        //     return 0;
        // else if (globalPos.z > upperWorldLimit * VoxelData.ChunkWidth)
        //     return 0;
        // else if (globalPos.z < lowerWorldLimit * VoxelData.ChunkWidth)
        //     return 0;

        // reserve space for imported base file
        if (SettingsStatic.LoadedSettings.loadLdrawBaseFile && !Settings.WebGL && CheckMakeBase(globalPos))
            return 0;

        /* BIOME SELECTION PASS */
        // Calculates biome (determines surface and subsurface blocktypes), must occur after temperature and humidity calculations
        temperature = Noise.Get2DPerlin(xzCoords, biomeOffset, biomeScale); // determines biome
        
        int chunkXCoord = Mathf.FloorToInt((globalPos.x - defaultSpawnPosition.x) / VoxelData.ChunkWidth * -0.375f); //scale factor controls biome sizes
        if (!Settings.WebGL && SettingsStatic.LoadedSettings.biomeOverride != 12)
           biome = biomes[SettingsStatic.LoadedSettings.biomeOverride];
        else if (!useBiomes)
           biome = biomes[0];
        else
        {
            humidity = Noise.Get2DPerlin(xzCoords, 1, biomeScale); // needed for GetBiome function
            biomeID = GetBiome();
            //biomeID = CalcBiome(); // cache for later to influence terrain shaping specific to certain biomes
            biome = biomes[biomeID];
        }

        // highest and lowest levels, not much calculation needed
        if (yGlobalPos == VoxelData.ChunkHeight - 2 && biome.highestLevelBlockID != 0)
            return biome.highestLevelBlockID; // ceiling

        if (yGlobalPos == 0)
            return biome.lowestLevelBlockID; // floor

        if (yGlobalPos == 1)
            return biome.coreLavaBlockID; // lava level

        if(dimensionID != 0) // weird dimension custom code
            return WeirdTerrainGen(globalPos, yGlobalPos, xzCoords, terrainHeight, dimensionID);

        ///* FARLANDS PASS */
        // uses player transform coordinates (0 to 3200 for world size of 200)
        farlandsDetected = false;
        if (globalPos.x > Mathf.FloorToInt(worldSizeInChunks * 0.875f) * VoxelData.ChunkWidth)
           return TerrainGenAlgorithm02Grid(globalPos, 13);
        else if (globalPos.x < Mathf.FloorToInt(worldSizeInChunks * 0.125f) * VoxelData.ChunkWidth)
           return TerrainGenAlgorithm03Points(globalPos, 13);
        else if (globalPos.z > Mathf.FloorToInt(worldSizeInChunks * 0.875f) * VoxelData.ChunkWidth)
           return TerrainGenAlgorithm01Noise3D(globalPos);
        else if (globalPos.z < Mathf.FloorToInt(worldSizeInChunks * 0.125f) * VoxelData.ChunkWidth)
        {
           voxelValue = TerrainGenAlgorithm04Farlands(globalPos);
           if (voxelValue == 0)
               return voxelValue;
        }

        /* TERRAIN HEIGHT CALC */
        // USE 2D PERLIN NOISE AND SPLINE POINTS TO CALCULATE TERRAINHEIGHT
        // Separates code to more efficiently process voxels
        if (farlandsDetected)
            terrainHeight = VoxelData.ChunkHeight - 1;
        else
            terrainHeight = CalcTerrainHeight(xzCoords);
        
        // Re-Calc upper terrainHeight
        upperTerrainHeight = Mathf.FloorToInt(terrainHeight * 0.5f) + Mathf.FloorToInt(UpperTerrainHeightPercent * VoxelData.ChunkHeight);

        float ravinesNoise1 = Noise.Get2DPerlin(xzCoords, 215315, 0.4f);
        float ravinesNoise2 = Noise.Get2DPerlin(xzCoords, 1423, 0.4f);
        // ravines (threshhold is size, perlin noise scale controls frequency)
        if (yGlobalPos >= Mathf.FloorToInt(seaLevelPercentChunk * VoxelData.ChunkHeight) && continentalness > 0.6f && ravinesNoise1 > biome.ravinesThreshhold && ravinesNoise2 > biome.ravinesThreshhold)
        {
            terrainHeight = Mathf.FloorToInt(seaLevelPercentChunk * VoxelData.ChunkHeight);
            upperTerrainHeight = terrainHeight;
        }

        ///* ABOVE TERRAINHEIGHT *///
        if (yGlobalPos > terrainHeight && yGlobalPos < VoxelData.ChunkHeight)
        {
            voxelValue = 0; // air above terrain

            //bool inBox = false;
            //if (yGlobalPos == VoxelData.ChunkHeight - 5)
            //{
            //    if (globalPos.x == defaultSpawnPosition.x - 8 && globalPos.z == defaultSpawnPosition.z - 8) // fill entire first chunk
            //        modifications.Enqueue(Structure.GenerateSurfaceOb(24, globalPos, 1, 4, 1, 15, fertility, isEarth, 4)); // test area
            //    if (globalPos.x > 0 && globalPos.x < 16 && globalPos.z > 0 && globalPos.z < 16)
            //        inBox = true;
            //}

            //// Attempt to calculate all air blocks as voxelValue 0 since there are a lot of these and we want to return these quickly
            /* CLOUD PASS */
            percolation = Noise.Get2DPerlin(xzCoords, 2315, .9f); // determines cloud density and surface ob type
            if (continentalness < 0.5f)
                cloudHeightPercent = 0.60f; // large clouds over ocean
            else
                cloudHeightPercent = 0.85f; // small clouds over land

            if (biome.generateClouds && yGlobalPos >= cloudHeightPercent * VoxelData.ChunkHeight && yGlobalPos < VoxelData.ChunkHeight - 4) // && !inBox) // determines cloud altitude
            {
                if (percolation < 0.5f && Noise.Get3DPerlin(globalPos, 0, 0.1f, 0.5f))
                    return biome.cloudBlockID;
                else
                    return 0;
            }
            if (biome.generateClouds && yGlobalPos == VoxelData.ChunkHeight / 2 - 2 && continentalness > 0.5f) // smaller clouds
            {
                if (Noise.Get2DPerlin(xzCoords, 2315, 4f) < 0.30f)
                    return biome.cloudBlockID;
                else
                    return 0;
            }

            // UPPER TERRAIN HEIGHT PASS
            if (biome.generateUpperLevelTerrain && yGlobalPos <= upperTerrainHeight + 5 && continentalness > 0.6f)
            {
                if (Noise.Get3DPerlin(globalPos, 12f, 0.04f, 0.5f))
                    voxelValue = UpperTerrainHeightGen(globalPos, yGlobalPos, xzCoords, upperTerrainHeight, biome);
                else
                    voxelValue = 0; // carve out air using 3D perlin noise
            }
            if (voxelValue == 0 && continentalness < seaLevelThresholdSplinePoints)
            {
                if (yGlobalPos == Mathf.FloorToInt(seaLevelPercentChunk * VoxelData.ChunkHeight)) // Generate water at sealevel
                    return dim.waterBlockID; // water
            }
        }
        else // BELOW OR AT TERRAIN HEIGHT
        {
            fertility = Noise.Get2DPerlin(xzCoords, 1111, .9f); // calculate for plants and structure determination
            //fertility = Noise.Get2DPerlin(xzCoords, 234252, 1f); // calculate for plants and structure determination to overlay areas of dense and sparse vegetation

            isAir = GetIsAir(globalPos); // base terrain generation used to determine how much 3d noise should be used to carve out terrain (higher density at lower elevations)
            if (isAir && yGlobalPos < terrainHeight - 10)
                voxelValue = 0;

            ///* BELOW TERRAIN HEIGHT *///
            if (yGlobalPos < terrainHeight && yGlobalPos > 0)
            {
                undergroundTerrainHeight = 2;
                if (yGlobalPos == undergroundTerrainHeight && yGlobalPos > 0)
                {
                    if (drawSurfaceObjects)
                        UndergroundStructures(globalPos, yGlobalPos, xzCoords); // underground crystals and mushrooms
                }

                byte bottomCaveBlockID = biome.caveBlockID3; // use special caves
                if (yGlobalPos == 2)
                {
                    if (Noise.Get2DPerlin(xzCoords, 1234, 0.8f) > 0.3f)
                        return bottomCaveBlockID;
                    else
                        return 0; // air
                }

                if (isAir)
                    return 0;

                // subsurface block pass (50% of blocks underground)
                voxelValue = biome.subsurfaceBlockID;
                if(yGlobalPos > terrainHeight - 20)
                    voxelValue = biome.caveBlockID2;
                if(yGlobalPos > terrainHeight - 10)
                    voxelValue = biome.caveBlockID1;
                if(yGlobalPos >= terrainHeight - 3)
                    voxelValue = biome.soilBlock;

                if (voxelValue == 0 && yGlobalPos <= Mathf.FloorToInt(seaLevelPercentChunk * VoxelData.ChunkHeight))
                    convertedFromAirToWater = true;

                /* CAVE PASS */// (20% of blocks underground?)
                //3D noise used for caves
                // weirdness varies size of caves
                if (yGlobalPos < terrainHeight - 10 && peaksAndValleys < 0.5f) // checks to keep caves underground to keep caves dark and keep mountains solid
                {
                    // STRATA PASS // (25% of blocks underground)
                    //if (yGlobalPos < Mathf.FloorToInt(terrainHeight / 2))
                    //    voxelValue = 31; // dark grey core for all worlds
                    if (yGlobalPos < Mathf.FloorToInt(terrainHeight / 3))
                        voxelValue = bottomCaveBlockID; // fill with dark grey stone as default (isAir carves first, then these caves)

                    if (yGlobalPos < 10 && Noise.Get3DPerlin(globalPos, 30, 0.04f, 0.6f + 0.1f * weirdness)) // large cave (rare)
                        voxelValue = 0;
                    if (yGlobalPos < terrainHeight - 20 && Noise.Get3DPerlin(globalPos, 40, 0.05f, 0.55f + 0.1f * weirdness)) // medium cave (somewhat rare)
                        voxelValue = 0;
                    if (Noise.Get3DPerlin(globalPos, 50, 0.06f, 0.5f + 0.1f * weirdness)) // small cave (common)
                        voxelValue = 0;
                }

                /* LODE PASS */ // (1% of blocks underground)
                //add ores and underground caves
                // if object is below terrain, do not bother running code for surface objects
                // lodes should not appear above terrainHeight, must mine for them
                if (drawLodes && voxelValue != 0 && !convertedFromAirToWater)
                {
                    //voxelValue = Lodes(globalPos, yGlobalPos);
                    foreach (Lode lode in biome.lodes) // cannot move into own function, glitches terrain when running this multiple times
                    {
                        if (yGlobalPos > lode.minHeight && yGlobalPos < lode.maxHeight) // if position is within allowable lode range
                            if (Noise.Get3DPerlin(globalPos, lode.noiseOffset, lode.scale, lode.threshold)) // look into spawning more ores if air block to sides
                                voxelValue = lode.blockID;
                    }
                }
            }
            ///* AT TERRAIN HEIGHT *///
            else if (yGlobalPos == terrainHeight)
            {
                //if (isAir)
                //    return 0; // commented out to keep caves darker

                if (yGlobalPos >= Mathf.RoundToInt(seaLevelPercentChunk * VoxelData.ChunkHeight) - 1)
                    voxelValue = biome.surfaceBlock; // dirt

                /* SURFACE OBJECTS PASS */
                // Need to order small then overwrite with large so that smaller items do not overwrite larger items
                // Uses perlin noise (pseudo random) to generate same pattern of objects every time even if values are not saved to file (only modified chunks saved to file?)
                // Larger items take priority and so are ordered last
                // add structures like monoliths and flora like trees and plants and mushrooms
                // uses the tallest object height to limit the altitude at which objects can spawn
                if (terrainHeightPercentChunk < seaLevelPercentChunk)
                    voxelValue = biome.sandBlockID; // sand block for underwater at terrainHeight

                if(drawSurfaceObjects)
                {
                    if (terrainHeightPercentChunk > seaLevelPercentChunk)
                        SurfaceStructures(globalPos, yGlobalPos, xzCoords);
                    else
                        UnderWaterStructures(globalPos, yGlobalPos, xzCoords);
                }
            }
        }
        
        return voxelValue;
    }

    public byte UpperTerrainHeightGen(Vector3Int _globalPos, int _yGlobalPos, Vector2 _xzCoords, int _upperTerrainHeight, Biome _biome)
    {
        // using voxel values allows ores to generate
         byte _voxelValue = 3; // stone as default
                        // ABOVE UPPER TERRAIN HEIGHT
        if (_yGlobalPos > _upperTerrainHeight)
            _voxelValue = 0; // air above terrain height

        //AT UPPER TERRAIN HEIGHT
        if (_yGlobalPos == _upperTerrainHeight)
        {
            _voxelValue = _biome.surfaceBlock;
            //terrainHeight = upperTerrainHeight;
            SurfaceStructures(_globalPos, _yGlobalPos, _xzCoords);
        }


        // BELOW UPPER TERRAIN HEIGHT
        else if (_yGlobalPos < _upperTerrainHeight)
        {
            isAir = GetIsAir(_globalPos); // base terrain generation used to determine how much 3d noise should be used to carve out terrain (higher density at lower elevations)
            if (isAir && _yGlobalPos < _upperTerrainHeight - 10)
                _voxelValue = 0;
            else if (_yGlobalPos < _upperTerrainHeight - 3)
                _voxelValue = _biome.subsurfaceBlockID;
            else
                _voxelValue = _biome.soilBlock;

            /* CAVE PASS */// (20% of blocks underground?)
            //3D noise used for caves
            // weirdness varies size of caves
            if (_yGlobalPos < _upperTerrainHeight - 10 && peaksAndValleys < 0.5f) // checks to keep caves underground to keep caves dark and keep mountains solid
            {
                // STRATA PASS // (25% of blocks underground)
                //if (yGlobalPos < Mathf.FloorToInt(terrainHeight / 2))
                //    voxelValue = 31; // dark grey core for all worlds
                //if (yGlobalPos < Mathf.FloorToInt(upperTerrainHeight / 3))
                //    voxelValue = 31; // fill with dark grey stone as default (isAir carves first, then these caves)

                //if (yGlobalPos < 10 && Noise.Get3DPerlin(globalPos, 30, 0.04f, 0.6f + 0.1f * weirdness)) // large cave (rare)
                //    voxelValue = 0;
                //if (yGlobalPos < upperTerrainHeight - 20 && Noise.Get3DPerlin(globalPos, 40, 0.05f, 0.55f + 0.1f * weirdness)) // medium cave (somewhat rare)
                //    voxelValue = 0;
                if (Noise.Get3DPerlin(_globalPos, 30, 0.06f, 0.5f + 0.1f * weirdness)) // small cave (common)
                    _voxelValue = 0;
            }

            if (drawLodes && _voxelValue != 0)
            {
                //voxelValue = Lodes(globalPos, yGlobalPos);
                foreach (Lode lode in _biome.lodes) // cannot move into own function, glitches terrain when running this multiple times
                {
                    if (_yGlobalPos > lode.minHeight && _yGlobalPos < lode.maxHeight) // if position is within allowable lode range
                        if (Noise.Get3DPerlin(_globalPos, lode.noiseOffset, lode.scale, lode.threshold)) // look into spawning more ores if air block to sides
                            _voxelValue = lode.blockID;
                }
            }
        }
        return _voxelValue;
    }

    public byte WeirdTerrainGen(Vector3Int _globalPos, int _yGlobalPos, Vector2 _xzCoords, int _terrainHeight, int _dimensionID)
    {
        byte _voxelValue = 3;
        if(biome.terrainGenAlgorithm < 0 || biome.terrainGenAlgorithm > dimensions.Length)
            return 0; // no match

        switch (biome.terrainGenAlgorithm)
            {
                case 1:
                    {
                        _voxelValue = TerrainGenAlgorithm01Noise3D(_globalPos); // 3D Noise
                        break;
                    }
                case 2:
                    {
                        return TerrainGenAlgorithm02Grid(_globalPos, biome.surfaceBlock); // Grid
                    }
                case 3:
                    {
                        for (int i = 2; i < blockTypes.Length; i++)
                        {
                            if (Mathf.FloorToInt(Noise.Get2DPerlin(_xzCoords, 2413, 1f) * blockTypes.Length) < i)
                                return TerrainGenAlgorithm03Points(_globalPos, (byte)i); // Points
                        }
                        return 0; // no match
                    }
            }
        //if(_dimensionID == 1)
        //    _voxelValue = FarlandsPosZ(_globalPos); // 3D Noise
        //else if(_dimensionID == 2)
        //    return FarlandsPosX(_globalPos, biome.surfaceBlock); // Grid
        //else if (_dimensionID == 3)
        //{
        //    for(int i = 2; i < blockTypes.Length; i++)
        //    {
        //        if(Mathf.FloorToInt(Noise.Get2DPerlin(_xzCoords, 2413, 1f) * blockTypes.Length) < i)
        //            return FarlandsNegX(_globalPos, (byte)i); // Points
        //    }
        //    return 0; // no match
        //}

        fertility = Noise.Get2DPerlin(_xzCoords, 1111, .9f); // calculate for plants and structure determination
        
        isAir = GetIsAir(_globalPos); // base terrain generation used to determine how much 3d noise should be used to carve out terrain (higher density at lower elevations)
        if (isAir && _yGlobalPos < _terrainHeight - 10)
            _voxelValue = 0;

        ///* BELOW TERRAIN HEIGHT *///
        if (_yGlobalPos < _terrainHeight && _yGlobalPos > 0)
        {

            undergroundTerrainHeight = 2;
            if (_yGlobalPos == undergroundTerrainHeight && _yGlobalPos > 0)
            {
                if (drawSurfaceObjects)
                    UndergroundStructures(_globalPos, _yGlobalPos, _xzCoords); // underground crystals and mushrooms
            }

            byte bottomCaveBlockID = biome.caveBlockID3; // use special caves
            if (_yGlobalPos == 2)
            {
                if (Noise.Get2DPerlin(_xzCoords, 1234, 0.8f) > 0.3f)
                    return bottomCaveBlockID;
                else
                    return 0; // air
            }

            if (drawLodes && _voxelValue != 0)
                {
                    //voxelValue = Lodes(globalPos, yGlobalPos);
                    foreach (Lode lode in biome.lodes) // cannot move into own function, glitches terrain when running this multiple times
                    {
                        if (_yGlobalPos > lode.minHeight && _yGlobalPos < lode.maxHeight) // if position is within allowable lode range
                            if (Noise.Get3DPerlin(_globalPos, lode.noiseOffset, lode.scale, lode.threshold)) // look into spawning more ores if air block to sides
                                _voxelValue = lode.blockID;
                    }
                }
        }

        return _voxelValue;
    }

    public void UndergroundStructures(Vector3Int globalPos, int yGlobalPos, Vector2 xzCoords)
    {
        if (fertility > 0 && fertility <= 0.25f)
        {
            int i = 0; // crystal growths (rare)
            if (Noise.Get2DPerlin(xzCoords, biome.undergroundStructures[i].placementOffset, biome.undergroundStructures[i].floraPlacementScale) > biome.undergroundStructures[i].floraPlacementThreshold)
            {
                if (biome.undergroundStructures[i].minHeight + yGlobalPos < VoxelData.ChunkHeight)
                {
                    modifications.Enqueue(Structure.GenerateSurfaceOb(biome.undergroundStructures[i].floraIndex, globalPos, biome.undergroundStructures[i].minHeight, +
                                        biome.undergroundStructures[i].maxHeight, biome.undergroundStructures[i].minRadius, biome.undergroundStructures[i].maxRadius, fertility, isOverworld, biome.undergroundStructures[i].blockID));
                }
            }
        }
        if (fertility > 0.25f && fertility <= 0.5f)
        {
            int i = 1; // crystal light sources
            if (Noise.Get2DPerlin(xzCoords, biome.undergroundStructures[i].placementOffset, biome.undergroundStructures[i].floraPlacementScale) > biome.undergroundStructures[i].floraPlacementThreshold)
            {
                if (biome.undergroundStructures[i].minHeight + yGlobalPos < VoxelData.ChunkHeight)
                {
                    modifications.Enqueue(Structure.GenerateSurfaceOb(biome.undergroundStructures[i].floraIndex, globalPos, biome.undergroundStructures[i].minHeight, +
                                        biome.undergroundStructures[i].maxHeight, biome.undergroundStructures[i].minRadius, biome.undergroundStructures[i].maxRadius, fertility, isOverworld, biome.undergroundStructures[i].blockID));
                }
            }
        }
        if(fertility > 0.5f)
        {
            int i = 2; // dungeons (rare)
            if (Noise.Get2DPerlin(xzCoords, biome.undergroundStructures[i].placementOffset, biome.undergroundStructures[i].floraPlacementScale) > biome.undergroundStructures[i].floraPlacementThreshold)
            {
                if (biome.undergroundStructures[i].minHeight + yGlobalPos < VoxelData.ChunkHeight)
                {
                    modifications.Enqueue(Structure.GenerateSurfaceOb(biome.undergroundStructures[i].floraIndex, globalPos, biome.undergroundStructures[i].minHeight, +
                                        biome.undergroundStructures[i].maxHeight, biome.undergroundStructures[i].minRadius, biome.undergroundStructures[i].maxRadius, fertility, isOverworld, biome.undergroundStructures[i].blockID));
                }
            }
        }
    }

    public void UnderWaterStructures(Vector3Int globalPos, int yGlobalPos, Vector2 xzCoords)
    {
        for (int i = 0; i < biome.underwaterStructures.Length; i++) // for all underwaterStructures (rare game element for looting structure)
        {
            if (biome.underwaterStructures[i].minHeight + yGlobalPos < VoxelData.ChunkHeight)
            {
                if (Noise.Get2DPerlin(xzCoords, biome.underwaterStructures[i].placementOffset, biome.underwaterStructures[i].floraPlacementScale) > biome.underwaterStructures[i].floraPlacementThreshold)
                {
                    modifications.Enqueue(Structure.GenerateSurfaceOb(biome.underwaterStructures[i].floraIndex, globalPos, biome.underwaterStructures[i].minHeight, +
                        biome.underwaterStructures[i].maxHeight, biome.underwaterStructures[i].minRadius, biome.underwaterStructures[i].maxRadius, fertility, isOverworld, biome.underwaterStructures[i].blockID));
                }
            }
        }
    }

    public void SurfaceStructures(Vector3Int globalPos, int yGlobalPos, Vector2 xzCoords)
    {
        if(fertility > 0 && fertility <= 0.5f)
        {
            for (int i = 0; i < biome.smallFlora.Length; i++) // for all smallFlora
            {
                if (biome.smallFlora[i].minHeight + yGlobalPos < VoxelData.ChunkHeight)
                {
                    if (Noise.Get2DPerlin(xzCoords, biome.smallFlora[i].placementOffset, biome.smallFlora[i].floraPlacementScale) > biome.smallFlora[i].floraPlacementThreshold)
                    {
                        modifications.Enqueue(Structure.GenerateSurfaceOb(biome.smallFlora[i].floraIndex, globalPos, biome.smallFlora[i].minHeight, +
                            biome.smallFlora[i].maxHeight, biome.smallFlora[i].minRadius, biome.smallFlora[i].maxRadius, fertility, isOverworld, biome.smallFlora[i].blockID));
                    }
                }
            }
        }
        else
        {
            for (int i = 0; i < biome.largeFlora.Length; i++) // for all largeFlora
            {
                int minHeight = biome.largeFlora[i].minHeight;
                int maxHeight = biome.largeFlora[i].maxHeight;
                if (yGlobalPos > VoxelData.ChunkHeight - 30)
                {
                    minHeight = 5;
                    maxHeight = 5;
                }
                if (maxHeight + yGlobalPos < VoxelData.ChunkHeight - 5)
                {
                    //float largeFloraThreshold = biome.largeFlora[i].floraPlacementThreshold; // doesn't look as good with sparse trees

                    if (Noise.Get2DPerlin(xzCoords, biome.largeFlora[i].placementOffset, biome.largeFlora[i].floraPlacementScale) > biome.largeFlora[i].floraPlacementThreshold)
                    {
                        modifications.Enqueue(Structure.GenerateSurfaceOb(biome.largeFlora[i].floraIndex, globalPos, minHeight, +
                            maxHeight, biome.largeFlora[i].minRadius, biome.largeFlora[i].maxRadius, fertility, isOverworld, biome.largeFlora[i].blockID));
                    }
                }
            }
        }
    }

    public bool CheckMakeBase(Vector3Int globalPos)
    {
        int baseTerrainHeight = terrainHeight;
        if(continentalness < 0.5f)
            baseTerrainHeight = Mathf.FloorToInt(seaLevelPercentChunk * VoxelData.ChunkHeight + 2f); // put base above ocean if at ocean

        if (Settings.Platform != 2 && globalPos.y == baseTerrainHeight && globalPos.x == Mathf.FloorToInt(worldSizeInChunks * VoxelData.ChunkWidth / 2 + VoxelData.ChunkWidth / 2) && globalPos.z == Mathf.FloorToInt(worldSizeInChunks * VoxelData.ChunkWidth / 2 + VoxelData.ChunkWidth / 2))
        {
            modifications.Enqueue(Structure.GenerateSurfaceOb(0, globalPos, 0, 0, 0, 0, 0, isOverworld, 0)); // make base at center of first chunk at terrain height
            return true;
        }
        else
            return false;
    }

    public int CalcTerrainHeight(Vector2 xzCoords)
    {
        //float continentScaleFactor;

        //continentScaleFactor = Noise.Get2DPerlin(xzCoords, 4, 0.01f) * 0.1f; // scale of noise is 0.01 to sample large patches, determines continent size (large or islands) - was not used as screwed up terrain beaches
        // use math operation to change continentScaleFactor from value between 0 and 1 to value between 0.08 and 0.0

        // 3 different Perlin Noise maps create 3 distinct modifiers that can interact when the noise is overlayed

        //float perlinScaleModifier = Noise.Get2DPerlin(xzCoords, 0, 0.08f) * 0.1f; // value that modifies perlin scales (0 to 0.1f) not used as these values have been refined to not stretch terrain

        // ORIGINAL WORLD TERRAIN GEN (used for more variation in terrain, not guaranteed islands)
        //continentalness = Noise.Get2DPerlin(xzCoords, 0, 0.08f) * biome.continentalnessMultiplier; // how far from coast, spline points scaled for 0.08f noise scale

        // TEST ISLAND TERRAIN GEN (commented out due to predictable nature of terrain gen started looking too similar)
        // continentalness = 0 (low land), dips below sea level
        // continentalness = 1 (high land)
        // want to create high continentalness near x = 0, z = 0 but perlin noise does not guarantee this. Want to use something more regular like sinusoid as a function of both x and z coords
        // as distance from spawn increases continentalness decreases aka more ocean and then goes back up again in sinusoid
        //continentalnessFrequencyB = GetValueFromSplinePoints(Noise.Get2DPerlin(xzCoords, 0, 0.08f), continentSizeSplinePoints);

        float continentalnessMinimum = 0.001f;
        bool insideBorder = false;
        if (xzCoords.x > Mathf.FloorToInt(worldSizeInChunks * 0.48f) * VoxelData.ChunkWidth && xzCoords.x < Mathf.FloorToInt(worldSizeInChunks * 0.52f) * VoxelData.ChunkWidth 
            && xzCoords.y > Mathf.FloorToInt(worldSizeInChunks * 0.48f) * VoxelData.ChunkWidth && xzCoords.y < Mathf.FloorToInt(worldSizeInChunks * 0.52f) * VoxelData.ChunkWidth)
            insideBorder = true;

        if (insideBorder)
        {
            continentalness = Mathf.Clamp(continentalnessAmplitudeA * (Mathf.Sin((xzCoords.x - continentalnessOffset) * continentalnessFrequencyB)
                + Mathf.Sin((xzCoords.y - continentalnessOffset) * continentalnessFrequencyB)), continentalnessMinimum, 1f);
        }
        else
            continentalness = continentalnessMinimum;

        //erosion = Noise.Get2DPerlin(xzCoords, 1, 0.1f); // how flat or mountainous (reduced values near coast) // broken
        if (insideBorder && continentalness > seaLevelThresholdSplinePoints)
            peaksAndValleys = Noise.Get2DPerlin(xzCoords, 2, 0.5f);// + perlinScaleModifier);
        else
            peaksAndValleys = 0f;

        // use spline points to determine terrainHeight for each component
        // from example https://www.youtube.com/watch?v=CSa5O6knuwI&t=1360s
        continentalnessFactor = GetValueFromSplinePoints(continentalness, continentalnessSplinePoints); // erosion pushes down terrain height
        //erosionFactor = GetValueFromSplinePoints(erosion + continentalness, erosionSplinePoints); // broken
        peaksAndValleysFactor = GetValueFromSplinePoints(peaksAndValleys + continentalnessFactor * 0.125f, peaksAndValleysSplinePoints); // high continentalness tends to have larger peaks and valleys
        peaksAndValleysFactor *= biome.peaksAndValleysMultiplier; // biome affects peaks and valleys Factor

        // larger values expose weird 3D noise terrain (larger noise gives larger patches of values)
        weirdness = GetValueFromSplinePoints(Noise.Get2DPerlin(xzCoords, 2492, 0.5f), weirdnessSplinePoints); // affects how much 3D noise is shown (carves caves into surface and underground)

        // EXAMPLE: modification of terrain Shaping based on cached biomeID (not actual desired result so commented out)
        // if(biomeID == 1)
        //     erosionFactor += 0.2f; // increased erosion for mesa

        // for testing to individually visualize the effects of the spline points
        //terrainHeightPercentChunk = continentalnessFactor;
        //terrainHeightPercentChunk = erosionFactor;
        //terrainHeightPercentChunk = peaksAndValleysFactor;

        // THE TERRAIN GEN ALGORITHM (combines all factors)
        //terrainHeightPercentChunk = Mathf.Clamp(Mathf.Abs(continentalnessFactor + peaksAndValleysFactor - erosionFactor), 0, 0.99f); // erosion factor broken
        terrainHeightPercentChunk = Mathf.Clamp(Mathf.Abs(continentalnessFactor + peaksAndValleysFactor), 0, 0.99f);
        //terrainHeightPercentChunk = Mathf.Clamp(Mathf.Abs(continentalnessFactor), 0, 0.99f); // for testing
        int _terrainHeightVoxels;
        // multiplies by number of voxels to get height in voxels
        int maxHeight = VoxelData.ChunkHeight - 2;
        _terrainHeightVoxels = Mathf.Clamp(Mathf.FloorToInt(maxHeight * terrainHeightPercentChunk - 0), 0, maxHeight);

        return _terrainHeightVoxels;
    }

    public bool GetIsAir(Vector3 globalPos)
    {
        // Broken, eventually turn this into a single function for terrainHeight using 3D Perlin Noise and (3) other 2D Perlin Noise maps to determine height and squashing?
        // based on https://youtu.be/CSa5O6knuwI
        // chance of block is a function of height:
        // chance of block (density) gradually decreased to 0 at top
        // chance of block (density) gradually increased to 1 at bottom
        // squashing factor hides the 3D noise by reducing the amount the density was changed
        // terrainHeight controls the base height of the terrain

        // high density is block, low density is air
        float density = 1f; // initialize

        if(weirdness < 0.2f * biome.weirdnessMultiplier || continentalness < 0.5f)
            return false;

        // density is inversly proportional to height (smaller density at higher elevations)
        // input elevation, output density (cannot be negative)
        //density = GetValueBetweenPoints(new Vector2(x1, y1), new Vector2(x2, y2), globalPos.y);
        float yOffset = 0.4f + (1 - continentalness) * 0.25f; // y offset moves entire function up/down, high continentalness leads to lowering overall density aka more large caves where there is room under mountains
        density = -(1/VoxelData.ChunkHeight) * globalPos.y + yOffset; // linear density function
        density = Mathf.Clamp(Mathf.Abs(density), 0, 1); // must be positive value between 0 and 1

        // input 3d position, output true = air or false = block, high factor/threshold means more likely to be a block
        return Noise.Get3DPerlin(globalPos, 0, 0.1f, density);
                //.Get3DPerlin(globalPos, offset, scale, threshold)
    }

    public float GetValueBetweenPoints(Vector2 first, Vector2 last, float x)
    {
        // for a given input x, return the corresponding value from the linear function built from 2 given points

        // solve for slope using the two given points
        // m = y2-y1/x2-x1
        float m = (first.y - last.y) / (first.x - last.x);

        // solve for y-intercept using one of the given points
        // b = y - mx
        float b = first.y - m * first.x;

        // use slope intercept form to return a y-value for given x value
        float y = m * x + b;
        return y;
    }

    public float GetValueFromSplinePoints(float value, Vector2[] splinePoints)
    {
        float _returnValue = 0f;

        // figure out which spline points the continentalness is between
        for (int i = 0; i < splinePoints.Length - 1; i++)
        {
            if (value > splinePoints[i].x && value < splinePoints[i + 1].x)
                _returnValue = GetValueBetweenPoints(splinePoints[i], splinePoints[i + 1], value);
        }

        return _returnValue;
    }

    public int CalcBiome()
    {
        // Use 2D noise functions that input an x and y and returns a float, the float determines what biome is selected (procedural, so same every time but unique to a given seed)
        // dial in the scale factors to match island heights
        // based off temperature, use spline points to split up which biome gets selected

        int biomeIndex = 3; // default value
        //biomeIndex = Mathf.FloorToInt(temperature * numberOfBiomes); // even chance for all biomes, is not perfectly sized for islands
        biomeIndex = Mathf.FloorToInt(GetValueFromSplinePoints(temperature, biomeSplinePoints) * numberOfBiomes); // uses biomeSpline Points for more rare biomes

        //if(continentalness > 0.6f)
        //{
        //    if (temperature < 0.5f)
        //        biomeIndex = 0;
        //    else
        //        biomeIndex = 1;
        //}
        //else
        //{
        //    if (temperature <= 0.25f)
        //        biomeIndex = 2;
        //    if (temperature > 0.25f && temperature < 0.5f)
        //        biomeIndex = 3;
        //    if (temperature > 0.5f && temperature < 0.75f)
        //        biomeIndex = 4;
        //    else
        //        biomeIndex = 5;
        //}

        //// ERROR: the problem with this is the sinusoidal functions do not give even-biome distributions (long flat peaks)
        //// make biome map a 2D function of x and z coordinate with same size as continentalness so each island is its own biome
        //// each island should have an even chance of generating a procedurally picked biome out of the list
        //// use a cosine function similar to continentalness calculation (larger period) to generate a biomeIndex that is separated by ranges, each seed gives an offset to randomize the first biome
        //// use a cosine curve with period exactly (biomes.Length) times longer than continentalness cosine curve so that each peak has a different biome range that scales with # of biomes loaded
        //int offsetFactor = 0; //biomeOffset;
        //int x = Mathf.FloorToInt(_xzCoords.x) + offsetFactor;
        //int y = Mathf.FloorToInt(_xzCoords.y) + offsetFactor;
        //int numberOfBiomes = biomes.Length;
        //int biomeScaleFactor = 6;
        //float frequency = continentalnessFrequencyB / biomeScaleFactor;
        //float biomeValue = Mathf.Clamp(0.5f * (Mathf.Cos(x * frequency) + 0.5f + Mathf.Cos(y * frequency) + 0.5f), 0f, 1f);
        //biomeIndex = Mathf.FloorToInt(GetValueFromSplinePoints(biomeValue, biomeSplinePoints) * numberOfBiomes);

        //// continenalness calculation shown here as reference
        //float continentalnessAmplitudeA = 0.40f; // heights of peaks (higher = higher)
        //float continentalnessFrequencyB = 0.02f; // size of islands (higher value = smaller island)
        //continentalness = Mathf.Clamp(continentalnessAmplitudeA * (Mathf.Cos(xzCoords.x * continentalnessFrequencyB) + Mathf.Cos(xzCoords.y * continentalnessFrequencyB)), 0f, 1f);

        // out of bounds checking
        if (biomeIndex > biomes.Length - 1)
            biomeIndex = biomes.Length - 1;
        else if (biomeIndex < 0)
            biomeIndex = 0;

        return biomeIndex;


    }

    public int GetBiome()
    {
        // OLD CODE but has best biome distribution
        // computes based on previously calculated humidity and temperature perlin noise maps

        // based on https://minecraft.fandom.com/wiki/Biome
        // From https://minecraft.fandom.com/wiki/Anvil_file_format
        // Minecraft Biomes are saved per X,Z column, rather than being calculated on the fly, which means they can be altered by tools
        // This is useful for map makers. It also prevents bugs where features don't match the biome after changing the terrain algorithm. (Also known as "Biome Shifting").
        // Each Minecraft chunk has a 16×16 byte array with biome IDs called "Biomes".
        // If this array is missing it is filled when the game starts, as well any - 1 values in the array.
        // The converter source provided for developers doesn't include any biome sources, however.

        // // OLD ALGORITHM: Based on Minecraft, used temp and humidity from cloud calc....
        // 10 biomes

        int biomeIndex = 4; // default value

        // // for testing
        //if (temperature < 0.35f) // freezing
        //    biomeIndex = 2; // snow
        //else if (temperature >= 0.35f && temperature < 0.5f) // cold
        //    biomeIndex = 5; // alpine
        //else if (temperature >= 0.5f && temperature < 0.65f) // warm
        //    biomeIndex = 4; // grassland
        //else if (temperature >= 0.65f) // hot
        //    biomeIndex = 3; // mesa

        if (humidity > 0 && humidity <= 0.35f) // dry
        {
            if (temperature < 0.5f) // warm
                biomeIndex = 0; // desert
            else if (temperature >= 0.5f) // hot
                biomeIndex = 1; // mesa
        }
        else if (humidity >= 0.35f && humidity < 0.5f) // temperate (common biomes)
        {
            biomeIndex = 3; // grassland
        }
        else if (humidity >= 0.5f && humidity < 0.65f) // temperate (common biomes)
        {
            if (temperature < 0.5f) // freezing
                biomeIndex = 2; // alpine
            else if (temperature >= 0.5f) // cold
                biomeIndex = 4; // tiaga
        }
        else if (humidity >= 0.65f) // wet (small biomes)
        {
            if (temperature < 0.5f) // freezing
                biomeIndex = 5; // swamp
            else if (temperature >= 0.5f) // hot
                biomeIndex = 6; // volcano
        }

        // out of bounds checking
        if (biomeIndex > biomes.Length - 1)
            biomeIndex = biomes.Length - 1;
        else if (biomeIndex < 0)
            biomeIndex = 0;

        return biomeIndex;
    }

    public void AddVBOToChunk(ChunkCoord chunkCoord)
    {
        // for all voxels in chunk
        for (int y = 0; y < VoxelData.ChunkHeight - 1; y++)
        {
            for (int x = 0; x < VoxelData.ChunkWidth; x++)
            {
                for (int z = 0; z < VoxelData.ChunkWidth; z++)
                {
                    Vector3 globalPosition = new Vector3(chunkCoord.x * VoxelData.ChunkWidth + x, y, chunkCoord.z * VoxelData.ChunkWidth + z);
                    Vector3 globalPositionAbove = new Vector3(chunkCoord.x * VoxelData.ChunkWidth + x, y + 1, chunkCoord.z * VoxelData.ChunkWidth + z);

                    byte blockID = chunks[chunkCoord.x, chunkCoord.z].chunkData.map[x, y, z].id;

                    // if voxel has an object defined
                    if (blockTypes[blockID].voxelBoundObject != null)
                    {
                        // if objects don't already exist
                        if (!objectDictionary.TryGetValue(globalPosition, out _))
                        {
                            //Add VBO to voxel
                            Vector3 VBOPosition = globalPosition;
                            Quaternion VBOorientation = Quaternion.identity;
                            if (blockID == blockIDprocGen || blockID == blockIDbase)
                            {
                                VBOPosition = new Vector3(globalPosition.x + 0.5f, globalPosition.y, globalPosition.z + 0.5f); // make center of the VBO center of the voxel (voxel origin is corner)
                                VBOorientation.eulerAngles = new Vector3(180, 0, 0); // if VBOImport then flip right side up
                            }
                            GameObject VBO;
                            if (blockID == blockIDprocGen && Settings.Platform != 2 && blockTypes[blockID].voxelBoundObject != null)
                            {
                                baseOb = blockTypes[blockID].voxelBoundObject;
                                if (Settings.OnlinePlay)
                                {
                                    if (baseOb.GetComponent<NetworkIdentity>() == null)
                                        baseOb.AddComponent<NetworkIdentity>();
                                }
                                baseOb = Instantiate(blockTypes[blockID].voxelBoundObject, VBOPosition, VBOorientation);
                                baseOb.GetComponent<BoxCollider>().enabled = false; // disable large VBO Box collider used to add placeholder voxels for world procGen
                                AddToBaseChildren(baseOb);
                                VBO = baseOb;
                            }
                            else
                                VBO = Instantiate(blockTypes[blockID].voxelBoundObject, VBOPosition, VBOorientation);
                            objectDictionary.Add(globalPosition, VBO);
                        }
                    }
                }
            }
        }
    }

    public void AddToBaseChildren(GameObject go)
    {
        BoxCollider[] childObs = go.GetComponentsInChildren<BoxCollider>();
        for(int i = 0; i < childObs.Length; i++)
        {
            if(childObs[i].gameObject.layer == 10) // if layer is LegoPiece
            {
                GameObject ob = childObs[i].gameObject;

                ob.transform.parent = null; // unparent as separate objects from base parent object
                if (Settings.OnlinePlay)
                {
                    if (ob.GetComponent<NetworkIdentity>() == null)
                        ob.AddComponent<NetworkIdentity>();
                    customNetworkManager.GetComponent<CustomNetworkManager>().spawnPrefabs.Add(ob); // if not already registered, register child gameObject
                }

                ob.tag = "BaseObPiece";
                baseObPieces.Add(ob);

                ob.GetComponent<BoxCollider>().material = physicMaterial;
            }

        }
    }

    public void AddVBOToVoxel(Vector3 pos, byte id)
    {
        // if voxel has an object defined, then add object to voxel
        if (blockTypes[id].voxelBoundObject != null)
            objectDictionary.Add(pos, Instantiate(blockTypes[id].voxelBoundObject, pos, Quaternion.identity));
    }

    public void RemoveVBOFromChunk(ChunkCoord chunkCoord)
    {
        // for all voxels in chunk
        for (int y = 0; y < VoxelData.ChunkHeight; y++)
        {
            for (int x = 0; x < VoxelData.ChunkWidth; x++)
            {
                for (int z = 0; z < VoxelData.ChunkWidth; z++)
                {
                    Vector3 globalPosition = new Vector3(chunkCoord.x * VoxelData.ChunkWidth + x, y, chunkCoord.z * VoxelData.ChunkWidth + z);
                    Vector3 globalPositionAbove = new Vector3(chunkCoord.x * VoxelData.ChunkWidth + x, y + 1, chunkCoord.z * VoxelData.ChunkWidth + z);

                    // Destroy any gameObject associated with the global position or global position above
                    byte blockID = chunks[chunkCoord.x, chunkCoord.z].chunkData.map[x, y, z].id;

                    if (objectDictionary.TryGetValue(globalPosition, out _) && blockID != blockIDprocGen && blockID != blockIDbase) // voxelBoundObjects but not base or procGen.ldr
                    {
                        Destroy(objectDictionary[globalPosition]);
                        objectDictionary.Remove(globalPosition);
                        //Debug.Log("Removed Object at " + globalPosition.x + ", " + globalPosition.z);
                    }
                    else
                    {
                        //Debug.Log("No entry found in dictionary for: " + globalPositionAbove.x + "," + globalPositionAbove.y + "," + globalPositionAbove.z);
                    }
                }
            }
        }
    }

    public void RemoveVBOFromVoxel(Vector3 pos)
    {
        // for voxel specified
        Vector3 positionAbove = new Vector3(pos.x, pos.y + 1, pos.z);

        // Destroy each gameObject created
        if (objectDictionary.TryGetValue(pos, out _)) // else if voxelBoundObject is stored within voxel coord (all non-stud objects)
        {
            Destroy(objectDictionary[pos]);
            objectDictionary.Remove(pos);
        }
        else
        {
            //Debug.Log("No entry found in dictionary for: " + positionAbove.x + "," + positionAbove.y + "," + positionAbove.z);
        }
    }

    private void OnDisable()
    {
        if (gameObject.activeSelf)
        {
            if (multithreading)
            {
                ChunkUpdateThread.Abort();
            }
        }
    }

    private void ApplyModifications()
    {
        applyingModifications = true;

        while (modifications.Count > 0)
        {
            Queue<VoxelMod> queue = modifications.Dequeue();

            while (queue.Count > 0)
            {
                VoxelMod v = queue.Dequeue();

                worldData.SetVoxel(v.position, v.id, 1); // block orientation set to 1 by default, can determine orientation if generating directional blocks as modifications
            }
        }
        applyingModifications = false;
    }

    public ChunkCoord GetChunkCoordFromVector3(Vector3 pos)
    {
        int x = Mathf.FloorToInt(pos.x / VoxelData.ChunkWidth);
        int z = Mathf.FloorToInt(pos.z / VoxelData.ChunkWidth);
        return new ChunkCoord(x, z);
    }

    public Chunk GetChunkFromVector3(Vector3 pos)
    {
        int x = Mathf.FloorToInt(pos.x / VoxelData.ChunkWidth);
        int z = Mathf.FloorToInt(pos.z / VoxelData.ChunkWidth);
        return chunks[x, z];
    }

    // FUTURE: use to check if block is solid for collisions
    public bool CheckForVoxel(Vector3 pos, bool forCollisionCheck)
    {
        VoxelState voxel = worldData.GetVoxel(pos); // gets the voxel state from saved worldData

        if (voxel == null)
            return false;

        if (voxel.id == blockIDprocGen || voxel.id == blockIDbase)
            return true; // VBO placeholder to prevent player from replacing with a voxel

        if(forCollisionCheck && blockTypes[voxel.id].blockProperties.isWater) // a special case for water
            return false;

        if (blockTypes[voxel.id].blockProperties.isSolid) // gives error if the player starts outside of the world
            return true;
        else
            return false;
    }

    public VoxelState GetVoxelState (Vector3 pos)
    {
        return worldData.GetVoxel(pos);
    }

    public bool IsChunkInWorld(ChunkCoord coord)
    {
        if (coord.x > 0 && coord.x < worldSizeInChunks - 1 && coord.z > 0 && coord.z < worldSizeInChunks - 1)
            return true;
        else
            return false;
    }

    public bool IsGlobalPosInWorld(Vector3 pos)
    {
        if (pos.x >= 0 && pos.x < worldSizeInChunks * VoxelData.ChunkWidth && pos.y >= 0 && pos.y < VoxelData.ChunkHeight - 1 && pos.z >= 0 && pos.z < worldSizeInChunks * VoxelData.ChunkWidth)
            return true;
        else
            return false;
    }

    public bool IsGlobalPosInsideBorder(Vector3 pos)
    {
        // IMPORTANT: has to use SettingsStatic.LoadedSettings.worldSizeInChunks for world size instead of private local variable to put char at correct position (script timing issues?)
        ChunkCoord _newChunkCoord = GetChunkCoordFromVector3(pos);
        if (_newChunkCoord.x > 0 && _newChunkCoord.x < VoxelData.WorldSizeInChunks - 1 && _newChunkCoord.z > 0 && _newChunkCoord.z < VoxelData.WorldSizeInChunks - 1)
            return true;
        else
            return false;
    }

    public bool IsGlobalPosInsideFirstChunk(Vector3 pos)
    {
        // IMPORTANT: has to use SettingsStatic.LoadedSettings.worldSizeInChunks for world size instead of private local variable to put char at correct position (script timing issues?)
        ChunkCoord _newChunkCoord = GetChunkCoordFromVector3(pos);
        int worldSizeInChunksHalf = Mathf.FloorToInt(VoxelData.WorldSizeInChunks / 2);
        if (_newChunkCoord.x == worldSizeInChunksHalf && _newChunkCoord.z == worldSizeInChunksHalf) // set chunk coord to middle chunk based on world size
            return true;
        else
            return false;
    }

    public void StartDebugTimer()
    {
        debugStopWatch.Reset();
        debugStopWatch.Restart();
    }

    public void StopDebugTimer()
    {
        debugStopWatch.Stop();
        TimeSpan ts = debugStopWatch.Elapsed;
        debugTimer = String.Format("{0:00}:{1:00}:{2:00}.{3:00}", ts.Hours, ts.Minutes, ts.Seconds, ts.Milliseconds / 10);
    }

    public void StartProfileMarker()
    {
        s_PreparePerfMarker.Begin();
    }

    public void StopProfileMarker()
    {
        s_PreparePerfMarker.End();
    }
}


public class VoxelMod
{
    public Vector3 position;
    public byte id;

    public VoxelMod()
    {
        position = new Vector3();
        id = 0;
    }

    public VoxelMod(Vector3 position, byte id)
    {
        this.position = position;
        this.id = id;
    }
}