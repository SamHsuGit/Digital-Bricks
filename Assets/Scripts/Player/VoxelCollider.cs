 using UnityEngine;

public class VoxelCollider : MonoBehaviour
{
    [HideInInspector] public float walkSpeed = 7;
    [HideInInspector] public float maxWalkSpeed = 7;
    [HideInInspector] public float baseSprintSpeed;
    [HideInInspector] public float baseJumpForce = 15f;
    [HideInInspector] public float jumpForce;
    [HideInInspector] public bool isMoving = false;
    [HideInInspector] public bool isGrounded = false;
    [HideInInspector] public bool wasGrounded = false;
    [HideInInspector] public bool landed = false;
    [HideInInspector] public int maxJumps;
    [HideInInspector] public int currentJumps;

    // Assigned in script
    [HideInInspector] public World world; // Set in Controller.Awake
    [HideInInspector] public int jumpSoundsArrayLength; // Set in Controller.Awake
    private Controller controller;
    private Rigidbody rb;

    [HideInInspector] public Vector3 center;
    [HideInInspector] public float halfColliderHeight;
    [HideInInspector] public int stepHeight;
    [HideInInspector] public Vector3 stepUpOffset;
    [HideInInspector] public float colliderOffset = 1;

    [HideInInspector] public bool isPlayer = false;
    [HideInInspector] public bool isCamera = false;
    [HideInInspector] public bool isItem = false;
    [HideInInspector] public int voxelID = 0;

    private CapsuleCollider cc;
    private float gravity = -9.8f * 3; // multiply to account for scaled geometry
    private float verticalMomentum = 0;
    [HideInInspector] public float width;
    [HideInInspector] public float length;
    [HideInInspector] public float height;
    [HideInInspector] public bool playerChunkIsActive;

    private Vector3 originalPos;
    private Transform childTransform;
    private byte[] adjacentVoxelIDs;
    //private byte waterBlockID = 37;
    private byte roadBlockID = 3;
    private byte plantBlockID = 68;

    void Awake()
    {
        controller = GetComponent<Controller>();
    }

    // Start is called before the first frame update
    void Start()
    {
        maxWalkSpeed = walkSpeed;

        if (isPlayer)
        {
            //set initial char size
            if (gameObject.GetComponent<CapsuleCollider>() != null)
            {
                cc = gameObject.GetComponent<CapsuleCollider>();
                width = cc.radius * 2;
                height = cc.height;
                length = cc.radius * 2;

                halfColliderHeight = height / 2;
                stepHeight = 1;
                colliderOffset = 0;
                stepUpOffset = new Vector3(0, stepHeight, 0);
                maxJumps = 1;
            }
        }
        else if (isCamera)
        {
            width = 1;
            height = 1;
            length = 1;
            stepHeight = 1;
            colliderOffset = 1;
        }
        else if (isItem)
        {
            rb = GetComponentInParent<Rigidbody>();
            originalPos = transform.position;

            // get reference to child transform to rotate about that center instead of gameobject center(which is corner)
            childTransform = transform.Find("Voxel");
            if(childTransform == null)
                childTransform = transform.Find("VBOVoxel");
            else if (childTransform == null)
                childTransform = transform.Find("VBOvoxel");
        }
    }

    //private void Update()
    //{
    //    if (isPlayer || isCamera || !isItem) //only apply this to items
    //        return;

    //    //Vector3 velocity = CalculateVelocityItem(rb.linearVelocity);
    //    //rb.linearVelocity += velocity; // add velocity to existing rigidbody velocity instead of replacing it

    //    // hover the position until picked up
    //    if(childTransform != null)
    //        childTransform.Rotate(Vector3.up * 36f * Time.deltaTime); // spin dropped block
    //    //transform.position = new Vector3(transform.position.x, originalPos.y + 3 * Mathf.Sin(3f * Time.deltaTime), transform.position.z);
    //}

    public Vector3 CalculateVelocity(float horizontal, float vertical, bool isSprinting, bool jumpRequest)
    {
        if (controller == null)
            return Vector3.zero;

        Vector3 velocityPlayer;

        if (cc != null)
            center = cc.transform.position + cc.center; // cache current center of collider position

        if (Settings.WebGL || !SettingsStatic.LoadedSettings.developerMode)
        {
            // reset jumps when grounded
            if (isGrounded || (isPlayer && controller.isGrounded))// || controller.blockIDAdjacent == waterBlockID) // allow to jump out of water
                currentJumps = 0;

            //sets unlimited jumps for jumpboost
            if (controller.hasFlight && isPlayer)// && (front || back || left || right))
                currentJumps = 0;

            // apply jump force
            if (jumpRequest && currentJumps < maxJumps)
            {
                if (controller.blockIDStanding == plantBlockID)
                    jumpForce = baseJumpForce * 2.5f;
                else
                    jumpForce = baseJumpForce;

                verticalMomentum = jumpForce;
                currentJumps++;

                int randSoundint = Mathf.FloorToInt(UnityEngine.Random.value * jumpSoundsArrayLength);
                //if (jumpSoundIndex > jumpSoundsArrayLength - 1)
                //    jumpSoundIndex = 0;
                controller.audioSourcePlayerJumps.clip = controller.jumpAudioClips[randSoundint];
                controller.audioSourcePlayerJumps.Play();
            }

            // Affect vertical momentum with gravity if flight not enabled
            if (world.worldLoaded &&  verticalMomentum > gravity)
                verticalMomentum += Time.fixedDeltaTime * gravity;
        }

        // if we're running on road, increase road multiplier.
        int roadFactor = 1;
        if (controller.blockIDStanding == roadBlockID)
            roadFactor = 2;
        else
            roadFactor = 1;

        if (SettingsStatic.LoadedSettings.developerMode)
            baseSprintSpeed = walkSpeed * 16; // faster speed for developer mode

        // if we're sprinting, use the sprint multiplier
        baseSprintSpeed = 1 * walkSpeed; // match walkSpeed was increased in Controller.MovePlayer
        if (!Settings.WebGL && SettingsStatic.LoadedSettings.developerMode) // only for developer mode?
            velocityPlayer = ((transform.forward * vertical) + (transform.right * horizontal)) * Time.fixedDeltaTime * baseSprintSpeed;
        else if (isSprinting)
            velocityPlayer = ((transform.forward * vertical) + (transform.right * horizontal)) * Time.fixedDeltaTime * baseSprintSpeed * roadFactor;
        else
            velocityPlayer = ((transform.forward * vertical) + (transform.right * horizontal)) * Time.fixedDeltaTime * walkSpeed * roadFactor;

        if (Settings.WebGL || !SettingsStatic.LoadedSettings.developerMode)
        {
            // Apply vertical momentum (falling/jumping).
            velocityPlayer += Vector3.up * verticalMomentum * Time.fixedDeltaTime;
        }

        isGrounded = CheckGroundedVoxelCollider(velocityPlayer.y);
        if (isGrounded != wasGrounded)
            landed = true;
        else
            landed = false;
        wasGrounded = isGrounded;

        // voxel based collision detection (no chunk meshes due to performance cost of updating chunk meshes)
        if (Settings.WebGL || !SettingsStatic.LoadedSettings.developerMode)
        {
            if ((velocityPlayer.z > 0 && front) || (velocityPlayer.z < 0 && back))
                velocityPlayer.z = 0;
            if ((velocityPlayer.x > 0 && right) || (velocityPlayer.x < 0 && left))
                velocityPlayer.x = 0;
            if (velocityPlayer.y < 0)
                velocityPlayer.y = CheckDownSpeed(velocityPlayer.y);
            if (velocityPlayer.y > 0)
                velocityPlayer.y = CheckUpSpeed(velocityPlayer.y);
        }

        return velocityPlayer;
    }

    public Vector3 CalculateVelocityItem(Vector3 velocity)
    {
        if(!isItem)
            return Vector3.zero;

        if (cc != null)
            center = cc.transform.position + cc.center; // cache current center of collider position

        Vector3 position = transform.parent.position;
        
        // apply gravity
        //if (verticalMomentum > gravity)
            verticalMomentum += Time.fixedDeltaTime * gravity;
        // Apply vertical momentum (falling) if no voxel detected below
        if(!World.Instance.CheckForVoxel(new Vector3(position.x, position.y - 1f, position.z), true))
            velocity += Vector3.up * verticalMomentum * Time.fixedDeltaTime;

        isGrounded = CheckGroundedVoxelCollider(velocity.y);
        if(isGrounded)
            return Vector3.zero;

        // voxel based collision detection (no chunk meshes due to performance cost of updating chunk meshes)
        if (Settings.WebGL || !SettingsStatic.LoadedSettings.developerMode)
        {
            if ((velocity.z > 0 && front) || (velocity.z < 0 && back))
                velocity.z = 0;
            if ((velocity.x > 0 && right) || (velocity.x < 0 && left))
                velocity.x = 0;
            if (velocity.y < 0)
                velocity.y = CheckDownSpeed(velocity.y);
            if (velocity.y > 0)
                velocity.y = CheckUpSpeed(velocity.y);
        }

        return velocity;
    }

    public Vector3 CalculateVelocityCamera(float horizontal, float vertical, bool isSprinting)
    {
        Vector3 velocityCamera;

        center = transform.position;

        // if we're sprinting, use the sprint multiplier
        if (isSprinting)
            velocityCamera = ((transform.forward * vertical) + (transform.right * horizontal)) * Time.fixedDeltaTime * baseSprintSpeed;
        else
            velocityCamera = ((transform.forward * vertical) + (transform.right * horizontal)) * Time.fixedDeltaTime * walkSpeed;

        {
            isGrounded = CheckGroundedVoxelCollider(velocityCamera.y);
            
            // horizontal collision detection
            if ((velocityCamera.z > 0 && front) || (velocityCamera.z < 0 && back)) // (Global East/West)
                velocityCamera.z = 0;
            if ((velocityCamera.x > 0 && right) || (velocityCamera.x < 0 && left)) // (Global North/South)
                velocityCamera.x = 0;
            // vertical collision detection
            if (velocityCamera.y < 0 && isGrounded)
                velocityCamera.y = 0;
            else if (velocityCamera.y > 0)
                velocityCamera.y = CheckUpSpeed(velocityCamera.y);
        }

        return velocityCamera;
    }

    public bool CheckGroundedVoxelCollider(float downSpeed) // checks in cross pattern
    {
        float distToVoxelBelow = center.y - halfColliderHeight + downSpeed;

        if (controller != null && controller.isGrounded) //use physics raycast grounded if true, else check voxels
            return true;

        //if (distToVoxelBelow < 0) // prevent checking voxels below bottom of world
        //    return false; // allow player to move below bottom of world chunks

        if (
            World.Instance.CheckForVoxel(new Vector3(center.x, distToVoxelBelow, center.z), true) // bottom center
            //World.Instance.CheckForVoxel(new Vector3(center.x - width / 2 - colliderOffset, distToVoxelBelow, center.z), true) || // left bottom center
            //World.Instance.CheckForVoxel(new Vector3(center.x + width / 2 + colliderOffset, distToVoxelBelow, center.z), true) || // right bottom center
            //World.Instance.CheckForVoxel(new Vector3(center.x, distToVoxelBelow, center.z - length / 2 - colliderOffset), true) || // center bottom back
            //World.Instance.CheckForVoxel(new Vector3(center.x, distToVoxelBelow, center.z + length / 2 + colliderOffset), true) // center bottom front
           )
        {
            //Debug.Log("landed on: " + center.x + ", " + (center.y - yOffset + downSpeed) + ", " + (center.z + width / 2 - colliderOffset));
            return true;
        }
        else
        {
            return false;
        }
    }

    public float CheckDownSpeed(float downSpeed) // checks in cross pattern
    {
        float distToVoxelBelow = center.y - halfColliderHeight + downSpeed;

        //if (distToVoxelBelow < 0) // prevent checking voxels below bottom of world
        //    return false; // allow player to move below bottom of world chunks

        if (
            //World.Instance.CheckForVoxel(new Vector3(center.x - width / 2 + colliderOffset, distToVoxelBelow, center.z), true) || // left bottom center
            //World.Instance.CheckForVoxel(new Vector3(center.x + width / 2 - colliderOffset, distToVoxelBelow, center.z), true) || // right bottom center
            //World.Instance.CheckForVoxel(new Vector3(center.x, distToVoxelBelow, center.z - length / 2 - colliderOffset), true) || // center bottom back
            //World.Instance.CheckForVoxel(new Vector3(center.x, distToVoxelBelow, center.z + length / 2 + colliderOffset), true) // center bottom front

            World.Instance.CheckForVoxel(new Vector3(center.x, distToVoxelBelow, center.z), true) // directly below player
           )
        {
            //Debug.Log("landed on: " + center.x + ", " + (center.y - yOffset + downSpeed) + ", " + (center.z + width / 2 - colliderOffset));
            isGrounded = true;
            return 0;
        }
        else
        {
            isGrounded = false;
            return downSpeed;
        }
    }

    public float CheckUpSpeed(float upSpeed) // checks in cross pattern
    {
        float distToVoxelAbove = center.y + halfColliderHeight + upSpeed;

        if (distToVoxelAbove >= VoxelData.ChunkHeight) // prevent checking voxels above top of world
            return upSpeed; // allow player to move above top of world chunks

        if (
            //World.Instance.CheckForVoxel(new Vector3(center.x - width / 2 + colliderOffset, distToVoxelAbove, center.z), true) || // left top center
            //World.Instance.CheckForVoxel(new Vector3(center.x + width / 2 - colliderOffset, distToVoxelAbove, center.z), true) || // right top center
            //World.Instance.CheckForVoxel(new Vector3(center.x, distToVoxelAbove, center.z - length / 2 - colliderOffset), true) || // center top back
            //World.Instance.CheckForVoxel(new Vector3(center.x, distToVoxelAbove, center.z + length / 2 + colliderOffset), true) // center top front

            World.Instance.CheckForVoxel(new Vector3(center.x, distToVoxelAbove, center.z), true) // directly above player
           )
        {
            return 0;
        }
        else
        {
            return upSpeed;
        }
    }

    public bool front // checks front 2 points
    {
        get
        {
            if (
                World.Instance.CheckForVoxel(new Vector3(center.x, center.y + halfColliderHeight, center.z + length / 2 + colliderOffset), true) || // center top front
                World.Instance.CheckForVoxel(new Vector3(center.x, center.y, center.z + length / 2 + colliderOffset), true) || // center middle front
                World.Instance.CheckForVoxel(new Vector3(center.x, center.y - halfColliderHeight, center.z + length / 2 + colliderOffset), true) // center bottom front
                )
                return true;
            else
                return false;
        }
    }
    public bool back // checks back 2 points
    {
        get
        {
            if (
                World.Instance.CheckForVoxel(new Vector3(center.x, center.y + halfColliderHeight, center.z - length / 2 - colliderOffset), true) || // center top back
                World.Instance.CheckForVoxel(new Vector3(center.x, center.y, center.z - length / 2 - colliderOffset), true) || // center middle back
                World.Instance.CheckForVoxel(new Vector3(center.x, center.y - halfColliderHeight, center.z - length / 2 - colliderOffset), true) // center bottom back
                )
                return true;
            else
                return false;
        }
    }
    public bool left // checks left 2 points
    {
        get
        {
            if (
                World.Instance.CheckForVoxel(new Vector3(center.x - width / 2 - colliderOffset, center.y + halfColliderHeight, center.z),true) || // left top center
                World.Instance.CheckForVoxel(new Vector3(center.x - width / 2 - colliderOffset, center.y, center.z),true) || // left middle center
                World.Instance.CheckForVoxel(new Vector3(center.x - width / 2 - colliderOffset, center.y - halfColliderHeight, center.z), true) // left bottom center
                )
                return true;
            else
                return false;
        }
    }
    public bool right // checks right 2 points
    {
        get
        {
            if (
                World.Instance.CheckForVoxel(new Vector3(center.x + width / 2 + colliderOffset, center.y + halfColliderHeight, center.z), true) || // right top center
                World.Instance.CheckForVoxel(new Vector3(center.x + width / 2 + colliderOffset, center.y, center.z), true) || // right middle center
                World.Instance.CheckForVoxel(new Vector3(center.x + width / 2 + colliderOffset, center.y - halfColliderHeight, center.z), true) // right bottom center
                )
                return true;
            else
                return false;
        }
    }

    public bool PlayerIsTouchingBlockID(byte blockID)
    {
        bool isTouching = false;

        // BROKEN, NEED TO DEFINE POSITIONS?
        if(playerChunkIsActive && adjacentVoxelIDs != null)
        {
            for (int i = 0; i < adjacentVoxelIDs.Length; i++) // for all check positions around player
            {
                // uses getVoxel for most accurate voxelstate
                if (blockID == adjacentVoxelIDs[i]) // if any of the voxel ids matches the id we are looking for, then mark as touching
                    isTouching = true;
            }
        }

        // // BROKEN
        // Vector3Int playerPos = new Vector3Int(Mathf.FloorToInt(transform.position.x), Mathf.FloorToInt(transform.position.y), Mathf.FloorToInt(transform.position.z));
        // if(World.Instance.GetVoxel(playerPos) == blockID)
        //     isTouching = true;

        return isTouching;
    }
}
