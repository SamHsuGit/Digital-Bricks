using System.Collections.Generic;
using UnityEngine;
using Mirror;
public class Health : NetworkBehaviour
{
    public PhysicsMaterial physicMaterial;

    [HideInInspector] public int minPieces = 1; // chars must have at least 1 piece
    [HideInInspector] public int maxPieces = 500; // limited based on performance of min pc spec model load time
    //private int minBaseMoveSpeed = 5; // min speed
    //private int maxBaseMoveSpeed = 100; // max speed
    [HideInInspector]public int jumpHungerThreshold = 160; // Minecraft jumpHungerThreshold = 40
    [HideInInspector] public int blockHungerThreshold = 320; // Minecraft blockHungerThreshold = 320
    [SyncVar(hook = nameof(UpdateHP))] public int hp; // uses hp SyncVar hook to syncronize # pieces an object has across all online players when hp value changes
    [HideInInspector] public int hpMax;
    [HideInInspector] public float piecesRbMass = 0.0001f;
    [HideInInspector] public int jumpCounter = 0;
    [HideInInspector] public int blockCounter = 0;
    [HideInInspector] public bool isAlive = false;

    private int brickCount;
    private byte lavaBlockID = 36;
    private int damageCounter = 0;
    private int lastPlayerPos = 0;

    private Controller controller;
    private VoxelCollider voxelCollider;
    private GameObject ob;

    [HideInInspector] public List<GameObject> modelPieces;
    readonly SyncList<GameObject> modelPiecesSyncList = new SyncList<GameObject>();

    void Awake()
    {
        if (gameObject.GetComponent<Controller>() != null)
            controller = gameObject.GetComponent<Controller>();
        if(gameObject.GetComponent<VoxelCollider>() != null)
            voxelCollider = gameObject.GetComponent<VoxelCollider>();
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        if (!isAlive && modelPieces.Count != 0)
        {
            for (int i = 0; i < modelPieces.Count; i++)
                modelPiecesSyncList.Add(modelPieces[i]);
        }
    }

    private void Start()
    {
        if(!Settings.WebGL)
        {
            brickCount = 0;
            modelPieces = new List<GameObject>();
            if (gameObject.layer == 10) // if this object is a single lego Piece
                brickCount = 1;
            else if (isAlive && gameObject == controller.gameObject && controller.charObIdle != null && controller.charObRun != null)
            {
                int idle = SimpleCountCheck(controller.charObIdle);
                int run = SimpleCountCheck(controller.charObRun);
                if (idle != run)
                    ErrorMessage.Show("# pieces must be same for 'charIdle.ldr' and 'charRun.ldr'");
                AddToPiecesList(controller.charObIdle);
            }
            else
            {
                AddToPiecesList(gameObject);
            }
            hpMax = brickCount;
        }
        else
        {
            hpMax = 9;
        }
        
        hp = hpMax;

        if (isAlive)
        {
            //voxelCollider.walkSpeed = CalculateBaseMoveSpeed(hpMax); // calculate base move speed based on # pieces (already counted in health hpMax)
            controller.baseAnimRate = 9f; // animation speed is fixed regardless of # of pieces
            lastPlayerPos = Mathf.FloorToInt(gameObject.transform.position.magnitude);
        }
    }

    int SimpleCountCheck(GameObject ob)
    {
        return ob.transform.GetChild(0).childCount;
    }

    void AddToPiecesList(GameObject ob)
    {
        if (Settings.OnlinePlay)
        {
            foreach (Transform child in ob.transform)
            {
                if (!child.name.Contains("-submodel"))
                {
                    modelPieces.Add(child.gameObject);
                    brickCount++;
                }
            }
        }
        else
        {
            if (ob.transform.GetChild(0).gameObject.name.Contains("-submodel"))
            {
                GameObject submodel = ob.transform.GetChild(0).gameObject;
                foreach (Transform child in submodel.transform)
                {
                    modelPieces.Add(child.gameObject); // only adds the children of the submodel to the pieces list
                    brickCount++;
                }
            }
            else
            {
                foreach (Transform child in ob.transform)
                {
                    modelPieces.Add(child.gameObject); // only adds the children of the submodel to the pieces list
                    brickCount++;
                }
            }
        }
    }

    //public float CalculateBaseMoveSpeed(int pieces)
    //{
    //    //return maxBaseMoveSpeed; // override to make all objects move the same speed (max speed)

    //    float moveSpeed;

    //    if (pieces > maxPieces)
    //        pieces = maxPieces;
    //    else if (pieces < minPieces)
    //        pieces = minPieces;

    //    if (Settings.WebGL || !SettingsStatic.LoadedSettings.developerMode)
    //        moveSpeed = 1 * (float)(maxBaseMoveSpeed - minBaseMoveSpeed) / (maxPieces - minPieces) * pieces + minBaseMoveSpeed; // positive slope (y intercept min speed) more pieces more speed
    //    else
    //        moveSpeed = maxBaseMoveSpeed; // if flight enabled, use max speed

    //    if (moveSpeed < 0)
    //        moveSpeed = minBaseMoveSpeed;

    //    return moveSpeed;
    //}

    private void FixedUpdate()
    {
        if (gameObject.layer == 11) // if it is a player
        {
            CheckDamage(); // Disabled (causes hp issues upon spawning which breaks online multiplayer) need to update spawning code to spawn on ground vs in air

            // Respawn
            if (hp < 1)
            {
                if (Settings.OnlinePlay && hasAuthority)
                    CmdRespawn();
                else
                    Respawn();
            }
        }

        if (transform.position.y < -20) // if host falls below world, game ends for everyone
        {
            if (Settings.OnlinePlay && hasAuthority)
                CmdEndGame();
            else
                EndGame();

            //if (Settings.OnlinePlay && hasAuthority)
            //{
            //    //CmdEditSelfHealth(-1);
            //}
            //if (!Settings.OnlinePlay)
            //{
            //    //EditSelfHealth(-1);
            //}
            //PlayHurtSound();
        }
    }

    public void CheckDamage()
    {
        // https://gaming.stackexchange.com/questions/30618/does-the-hunger-meter-decrease-at-a-constant-rate
        // Minecraft: if player walked more than 800 blocks cause hunger
        //if (gameObject.transform.position.magnitude - lastPlayerPos > 800)
        //{
        //    DamageSelf(30);
        //    lastPlayerPos = Mathf.FloorToInt(gameObject.transform.position.magnitude);
        //}

        // code for fall damage
        // store last position
        // get current position
        // if current pos.y - lastpos.y > threshold then damage player equivalent to # of blocks fallen

        // causes hunger if jumpCounter > jumpHungerThreshold
        //if (jumpCounter > jumpHungerThreshold)
        //{
        //    DamageSelf(30);
        //    jumpCounter = 0;
        //}

        // causes hunger if blockCounter > blockHungerThreshold
        //if (blockCounter > blockHungerThreshold)
        //{
        //    DamageSelf(30);
        //    blockCounter = 0;
        //}

        // Damage player touching lava
        if (controller.blockIDStanding == lavaBlockID)
            DamageSelf(30);
    }

    private void DamageSelf(int damageTimer)
    {
        damageCounter++;
        if (damageCounter > damageTimer)
        {
            controller.audioSourcePlayerHurt.Play();
            if (Settings.OnlinePlay && hasAuthority)
                CmdEditSelfHealth(-1);
            if (!Settings.OnlinePlay)
                EditSelfHealth(-1);

            damageCounter = 0;
        }
    }

    public void RequestEditSelfHealth(int amount) // gameObjects can only call this for their own hp
    {
        if (Settings.OnlinePlay && hasAuthority)
            CmdEditSelfHealth(amount);
        if (!Settings.OnlinePlay)
            EditSelfHealth(amount);
    }

    [Command]
    public void CmdEditSelfHealth(int amount)
    {
        EditSelfHealth(amount); // calls server to update SyncVar hp which then pushes updates to clients automatically
        RpcUpdateHP(); // after hp update on server, need to update pieces on all clients
    }

    [ClientRpc]
    public void RpcUpdateHP() // server tells all clients to update pieces based on new hp value from server
    {
        UpdateHP(hp, hp);
    }

    public void EditSelfHealth(int amount) // Server updates hp and then updates pieces
    {
        hp = hp + amount;
        UpdateHP(hp, hp);
    }

    [Command]
    public void CmdEndGame()
    {
        EndGame();
    }

    [ClientRpc]
    public void RpcEndGame()
    {
        EndGame();
    }

    public void EndGame()
    {
        if (Settings.OnlinePlay && hasAuthority)
            CmdResetPosition();
        else
            RespawnAtDefaultSpawnPoint();

        controller.RequestSaveWorld();

        // Set new DIM ID
        int newDimID = World.Instance.dimensionID + 1;
        if (newDimID > World.Instance.dimensions.Length - 1)
            newDimID = 0;
        //UnityEngine.Debug.Log("newDimID = " + newDimID);
        SettingsStatic.LoadedSettings.dimensionID = newDimID; // players will need to re join the game to get new dim id

        //EXIT TO MAIN MENU
        //controller.gameMenuComponent.OnOptions();
        controller.gameMenuComponent.SaveSettings();
        controller.gameMenuComponent.Quit(); // kicks all players off server
    }

    // runs from gun script when things are shot, runs in this script when object falls below certain height
    public void UpdateHP(int oldValue, int newValue)
    {
        hp = newValue;
        controller.gameMenu.GetComponent<GameMenu>().UpdateHP();
        SetModelPieceVisibility(modelPieces);
    }

    public void PlayHurtSound()
    {
        controller.audioSourcePlayerHurt.Play();
    }

    void SetModelPieceVisibility(List<GameObject> modelPartsList)
    {
        if (hp > hpMax)
            hp = hpMax;
        if (hp < 0)
            hp = 0;
        if (modelPartsList.Count > 1)
        {
            for (int i = 0; i < modelPartsList.Count; i++) // for all modelParts
            {
                GameObject obToSpawn = modelPartsList[i];

                if(hp >= hpMax)
                {
                    obToSpawn.GetComponent<MeshRenderer>().enabled = true;
                    return;
                }

                // BROKEN
                //if (i >= hp && obToSpawn.GetComponent<MeshRenderer>() != null && obToSpawn.GetComponent<MeshRenderer>().enabled) // if modelPart index >= hp and not hidden, hide it
                //{
                //    // cannot spawn voxel bits because this code cannot run on clients, gave error cannot spawn objects without active server...
                //    // cannot spawn a copy of the character model piece that was shot because cannot pass gameobject to server command CmdSpawnObject

                //    // turn off components, do not disable gameobject since multiplayer networking needs a reference to the object and disabling gameobject breaks this reference!
                //    if (obToSpawn.GetComponent<MeshRenderer>() != null)
                //        obToSpawn.GetComponent<MeshRenderer>().enabled = false;
                //    if (obToSpawn.GetComponent<BoxCollider>() != null)
                //        obToSpawn.GetComponent<BoxCollider>().enabled = false;
                //}
            }
        }
    }

    [Command]
    public void CmdRespawn()
    {
        RpcRespawn();
    }

    [ClientRpc]
    public void RpcRespawn()
    {
        Respawn();
    }

    public void Respawn()
    {
        controller.audioSourcePlayerHurt.Play();

        // Drop items out of toolbar slot
        Toolbar toolbar = controller.toolbar;
        for (int i = 1; i < toolbar.slots.Length; i++) // empty all but first slot
            toolbar.DropAllItemsFromSlot(i);

        RespawnAtSavePoint(); // resets position of just this player

        hp = hpMax;
        // game menu updates hp UI based on this scripts hp value in its own update function

        // turn on components again, do not disable gameobject since multiplayer networking needs a reference to the object and disabling gameobject breaks this reference!
        for (int i = 0; i < modelPieces.Count; i++)
        {
            GameObject ob = modelPieces[i];
            if (ob.GetComponent<MeshRenderer>() != null)
                ob.GetComponent<MeshRenderer>().enabled = true;
            if (ob.GetComponent<BoxCollider>() != null)
                ob.GetComponent<BoxCollider>().enabled = true;
        }
    }

    [Command]
    public void CmdResetPosition()
    {
        RespawnAtDefaultSpawnPoint();
    }

    [ClientRpc]
    public void RpcResetPosition()
    {
        RespawnAtDefaultSpawnPoint();
    }

    public void RespawnAtSavePoint()
    {
        // teleport player to last save point (do not destroy as it breaks the multiplayer network connection)
        int[] playerStats = controller.player.playerStats;
        Vector3 respawnPoint = new Vector3(playerStats[0], playerStats[1], playerStats[2]);
        transform.position = respawnPoint; // reset spawn point to current location (eventually add beds to reset spawn point again)
    }

    public void RespawnAtDefaultSpawnPoint()
    {
        Vector3 respawnPoint = Settings.DefaultSpawnPosition;
        transform.position = respawnPoint; // reset spawn point to current location (eventually add beds to reset spawn point again)
    }

}