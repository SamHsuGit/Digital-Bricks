using System.Collections;
using UnityEngine;
using Mirror;

public class SceneObject : NetworkBehaviour
{
    [SyncVar(hook = nameof(SetVoxel))] public int typeVoxel;
    [SyncVar(hook = nameof(SetPlacedBrickName))] public int placedBrickName;
    [SyncVar(hook = nameof(SetTool))] public int typeTool;
    [SyncVar(hook = nameof(SetProjectileInt))] public int typeProjectile;
    [SyncVar(hook = nameof(SetProjectileString))] public string projectileString;
    [SyncVar(hook = nameof(SetVoxelBitInt))] public int typeVoxelBit;
    [SyncVar(hook = nameof(SetUndefinedPrfab))] public int typeUndefinedPrefab;
    [SyncVar] bool pickedUp = false;

    public GameObject[] tool;
    public GameObject[] projectile;
    public GameObject[] placedBrick;
    public GameObject[] undefinedPrefab;
    public Controller controller;
    //int collisionsCounter = 0;

    private int sceneObjectType;

    void SetVoxel(int oldValue, int newValue)
    {
        StartCoroutine(ChangeEquipment(0, newValue));
    }
    void SetPlacedBrickName(int oldValue, int newValue)
    {
        placedBrickName = newValue;
    }

    void SetTool(int oldValue, int newValue)
    {
        StartCoroutine(ChangeEquipment(1, newValue));
    }

    void SetProjectileInt(int oldValue, int newValue)
    {
        StartCoroutine(ChangeEquipment(2, newValue));
    }

    void SetProjectileString(string oldValue, string newValue)
    {
        GameObject ob = LDrawImportRuntime.Instance.ImportLDrawOnline("projectile", newValue, Vector3.zero, false);
        projectile[0] = ob;
        StartCoroutine(ChangeEquipment(2, 0));
    }

    void SetVoxelBitInt(int oldValue, int newValue)
    {
        StartCoroutine(ChangeEquipment(3, newValue));
    }

    void SetUndefinedPrfab(int oldValue, int newValue)
    {
        StartCoroutine(ChangeEquipment(4, newValue));
    }

    // Since Destroy is delayed to the end of the current frame, we use a coroutine
    // to clear out any child objects before instantiating the new one
    IEnumerator ChangeEquipment(int type, int newEquippedItem)
    {
        while (transform.childCount > 0)
        {
            Destroy(transform.GetChild(0).gameObject);
            yield return null;
        }
        // Use the new value, not the SyncVar property value
        SetEquippedItem(type, newEquippedItem);
    }
    // SetEquippedItem is called on the client from OnChangeEquipment (above),
    // and on the server from CmdDropItem in the PlayerEquip script.
    public void SetEquippedItem(int type, int typeItem)
    {
        sceneObjectType = type;
        //GameObject[] array = controller.world.voxelPrefabs;  // tried to get from World but could not
        GameObject[] array = projectile;
        GameObject ob = null;
        switch (type)
        {
            case 0: // voxel prefabs
                {
                    ob = Instantiate(World.Instance.blockTypes[typeItem].voxelPrefab, transform.position, Quaternion.identity);
                    break;
                }
            case 1: // not currently used
                {
                    array = tool;
                    ob = Instantiate(array[typeItem], transform.position, Quaternion.identity);
                    break;
                }
            case 2: // not currently used
                {
                    array = projectile;
                    ob = Instantiate(array[typeItem], transform.position, Quaternion.identity);
                    break;
                }
            case 3: // voxel Bit prefabs
                {
                    ob = Instantiate(World.Instance.blockTypes[typeItem].voxelBitPrefab, transform.position, Quaternion.identity);
                    break;
                }
            case 4: // not currently used
                {
                    array = placedBrick;
                    ob = Instantiate(array[typeItem], transform.position, Quaternion.identity);
                    break;
                }
            case 5: // not used right now since gameobjects cannot be passed into server commands
                {
                    array = undefinedPrefab;
                    ob = Instantiate(array[typeItem], transform.position, Quaternion.identity);
                    break;
                }
        }
            

        // manually remove any unwanted -submodel objects (messy, need to improve by preventing submodel from spawning in first place)
        if (Settings.OnlinePlay)
        {
            foreach (Transform child in ob.transform)
                if (child.name.Contains("-submodel"))
                    Destroy(child.gameObject);
        }

        if (ob.GetComponent<BoxCollider>() != null)
            ob.GetComponent<BoxCollider>().enabled = true;
        ob.SetActive(true);
        if (type == 3 && ob.transform.localScale != new Vector3(2.5f, 2.5f, 2.5f)) // adjust scale for voxelBits
            ob.transform.localScale = new Vector3(2.5f, 2.5f, 2.5f);
        ob.transform.rotation = Quaternion.LookRotation(transform.forward); // orient forwards in direction of camera
        ob.transform.parent = transform;

        if (type > 0)
            Destroy(ob, 5); // voxel bits and projectile destroyed after 5 seconds
        else
            Destroy(ob, 300); // dropped voxels destroyed after 5 min
    }

    //private void OnTriggerEnter(Collider collider) // DESTROY VOXEL RB AFTER CERTAIN NUMBER OF COLLISIONS (was OnCollisionEnter for Rb)
    //{
    //    if(collider.gameObject.tag != "Player")
    //        return;
    //    if (gameObject.tag == "voxelRb") // method used to pick up dropped items
    //    {
    //        //Debug.Log("collision");
    //        placedBrickName = 0;
    //        if(!pickedUp) // try to avoid putting into inventory 2x for same object collision
    //            controller.PutAwayBrick((byte)typeVoxel, placedBrickName, true); // put item into player toolbar
    //        pickedUp = true;
    //        Destroy(gameObject);
    //    }
    //    else if (gameObject.tag == "voxelBit")
    //    {
    //        //Debug.Log("collision");
    //        placedBrickName = 3024;

    //        if(!pickedUp) // try to avoid putting into inventory 2x for same object collision
    //            controller.PutAwayBrick((byte)typeVoxelBit, placedBrickName, false); // put item into player toolbar
    //        pickedUp = true;
    //        Destroy(gameObject);
    //    }
    //}

    private void OnCollisionEnter(Collision collision)
    {
        if(collision == null) return;

        if(collision.collider == null) return;

        if (collision.collider.gameObject.tag == "Player")
        {
            if (gameObject.tag == "voxelRb") // method used to pick up dropped items
            {
                //Debug.Log("collision");
                placedBrickName = 0;
                if (!pickedUp) // try to avoid putting into inventory 2x for same object collision
                    controller.PutAwayBrick((byte)typeVoxel, placedBrickName, true); // put item into player toolbar
                pickedUp = true;
                Destroy(gameObject);
            }
            else if (gameObject.tag == "voxelBit")
            {
                //Debug.Log("collision");
                placedBrickName = 3024;

                if (!pickedUp) // try to avoid putting into inventory 2x for same object collision
                    controller.PutAwayBrick((byte)typeVoxelBit, placedBrickName, false); // put item into player toolbar // bug where puts old blockID into toolbar
                pickedUp = true;
                Destroy(gameObject);
            }
        }
        //if (sceneObjectType == 0 && collision.collider.gameObject.tag == "Chunk") // only valid if throws voxel (commented out as do not want to accidentally destroy voxels)
        //{
        //    Destroy(gameObject);
        //    // spawn some particles as visual feedback
        //    Vector3 spawnPos = transform.position;
        //    byte blockID = (byte)typeVoxel;
        //    controller.CmdSpawnObject(6, blockID, spawnPos); // spawn voxelBits
        //    controller.CmdSpawnObject(6, blockID, spawnPos);
        //    controller.CmdSpawnObject(6, blockID, spawnPos);
        //    controller.CmdSpawnObject(6, blockID, spawnPos);
        //    controller.CmdSpawnObject(6, blockID, spawnPos);
        //}

    }
}
