using System.Collections.Generic;
using UnityEngine;

public static class Structure
{
    public static byte blockIDTreeLeaves = 15;
    public static byte blockIDTreeTrunk = 14;
    public static byte blockIDCacti = 8;
    public static byte blockIDMushroomLargeCap = 11;
    public static byte blockIDMushroomLargeStem = 14;
    public static byte blockIDMonolith = 2;
    public static byte blockIDHoneyComb = 2;
    public static byte blockIDColumn = 3;

    public static Queue<VoxelMod> GenerateSurfaceOb (int index, Vector3Int position, int minHeight, int maxHeight, int minRadius, int maxRadius, float fertility, bool isEarth, byte _blockID)
    {
        switch (index)
        {
            case 0:
                return MakeBaseVBOImport(position);
            //case 1:
            //    return MakeProcGenVBOImport(position); // decided not to allow VBO imports since is a performance hog, instead only spawn  imported object at base
            case 2:
                return MakeTree(position, minHeight, maxHeight, minRadius, maxRadius, fertility, _blockID);
            case 3:
                return MakeCacti(position, minHeight, maxHeight, fertility);
            case 4:
                return MakeMushroomLarge(position, minHeight, maxHeight, minRadius, maxRadius, fertility, _blockID);
            case 5:
                return MakeMonolith(position, minHeight, maxHeight, fertility);
            case 6:
                if (isEarth)
                    return MakeGrass(position); // only present on earth (green flora doesn't match on other planets)
                else
                    break;
            case 7:
                return MakeMushroomSmall(position); // must be present on all planets for gameplay (health)
            case 8:
                if (isEarth)
                    return MakeBamboo(position, fertility); // only present on earth (green flora doesn't match on other planets)
                else
                    break;
            case 9:
                if (isEarth)
                    return MakeFlower(position); // only present on earth (green flora doesn't match on other planets)
                else
                    break;
            case 10:
                return MakeEvergreen(position, minHeight, maxHeight, fertility, _blockID);
            case 11:
                return MakeHoneyComb(position, minHeight, maxHeight, fertility);
            case 12:
                return MakeHugeTree(position, _blockID);
            case 13:
                return MakeColumnLarge(position);
            case 14:
                return MakeTreeFall(position, minHeight, maxHeight, minRadius, maxRadius, fertility, _blockID);
            case 15:
                return MakeTreeSavanna(position, minHeight, maxHeight, fertility);
            case 16:
                return MakeBlock(position, _blockID);
            case 17:
                return MakeBoulder(position, fertility);
            case 18:
                return MakeShrub(position, fertility, _blockID);
            case 19:
                return MakeTestRainbow(position);
            case 20:
                return MakeGrassBrown(position); // only present on earth (green flora doesn't match on other planets)
            case 21:
                return MakeCrystal(position, _blockID);
            case 22:
                return MakeDungeon(position, _blockID, maxRadius, maxHeight);
            case 23:
                return MakeBox(position, _blockID, maxRadius, maxHeight);
            case 24:
                return MakeBoxOpenTop(position, _blockID, maxRadius, maxHeight);
        }
        return new Queue<VoxelMod>();
    }

    static Queue<VoxelMod> MakeDungeon(Vector3Int position, byte blockID, int _maxRadius, int _maxHeight)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        for (int x = 0; x < _maxRadius; x++)
        {
            for (int y = 0; y < _maxHeight; y++)
            {
                for (int z = 0; z < _maxRadius; z++)
                {
                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + y, position.z + z), 21)); // make solid box of cobblestone
                }
            }
        }

        for (int x = 1; x < _maxRadius - 1; x++)
        {
            for (int y = 1; y < _maxHeight - 1; y++)
            {
                for (int z = 1; z < _maxRadius - 1; z++)
                {
                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + y, position.z + z), 0)); // carve out air inside box
                }
            }
        }

        for (int x = 2; x < _maxRadius - 2; x++)
        {
            for (int y = 1; y < 3; y++) // only a few blocks high
            {
                for (int z = 2; z < _maxRadius - 2; z++)
                {
                    Vector3Int pos = new Vector3Int(position.x + x, position.y + y, position.z + z);
                    queue.Enqueue(new VoxelMod(pos, GetMixedBlockID(pos, pos, 0, blockID, 0, 0))); // fill with blocksID treasure
                }
            }
        }
        return queue;
    }

    static Queue<VoxelMod> MakeBox(Vector3Int position, byte blockID, int _maxRadius, int _maxHeight)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        for(int x = 0; x < _maxRadius; x++)
        {
            for(int y = 0; y < _maxHeight; y++) 
            {
                for(int z = 0; z < _maxRadius; z++)
                {
                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + y, position.z + z), blockID)); // make solid box
                }
            }
        }

        for (int x = 1; x < _maxRadius - 1; x++)
        {
            for (int y = 1; y < _maxHeight - 1; y++)
            {
                for (int z = 1; z < _maxRadius - 1; z++)
                {
                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + y, position.z + z), 0)); // carve out air inside box
                }
            }
        }

        return queue;
    }

    static Queue<VoxelMod> MakeBoxOpenTop(Vector3Int position, byte blockID, int _maxRadius, int _maxHeight)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        for(int x = 0; x < _maxRadius; x++)
        {
            for(int y = 0; y < _maxHeight; y++) 
            {
                for(int z = 0; z < _maxRadius; z++)
                {
                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + y, position.z + z), blockID)); // make solid box
                }
            }
        }

        for (int x = 1; x < _maxRadius - 1; x++)
        {
            for (int y = 1; y < _maxHeight; y++)
            {
                for (int z = 1; z < _maxRadius - 1; z++)
                {
                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + y, position.z + z), 0)); // carve out air inside box
                }
            }
        }

        // make black stone portal block id 2?

        return queue;
    }

    static Queue<VoxelMod> MakeCrystal(Vector3Int position, byte blockID)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        // 2 tall
        queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y, position.z), blockID));
        queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y + 1, position.z), blockID));

        // 1 tall
        queue.Enqueue(new VoxelMod(new Vector3Int(position.x + 1, position.y, position.z), blockID));

        // 1 tall
        queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y, position.z + 1), blockID));
        return queue;
    }

    static Queue<VoxelMod> MakeTree(Vector3Int position, int minHeight, int maxHeight, int minRadius, int maxRadius, float _fertility, byte _blockID)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int trunkHeight = (int)(maxHeight * _fertility);
        if (trunkHeight < minHeight)
            trunkHeight = minHeight;

        int radius = (int)(maxRadius * _fertility);
        if (radius < minRadius)
            radius = minRadius;

        queue = MakeColumn(queue, position, trunkHeight, blockIDTreeTrunk); // trunk

        for (int y = 0; y < 7; y++)
        {
            for (int x = -radius; x < radius; x++)
            {
                for (int z = -radius; z < radius; z++)
                {
                    byte blockID = PorousBlocks(maxRadius, position, new Vector3Int(x,y,z), _blockID, 0.515f); // leaves

                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + trunkHeight + y, position.z + z), blockID));
                }
            }
        }

        return queue;
    }

    static Queue<VoxelMod> MakeTreeFall(Vector3Int position, int minHeight, int maxHeight, int minRadius, int maxRadius, float _fertility, byte _blockID)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int trunkHeight = (int)(maxHeight * _fertility);
        if (trunkHeight < minHeight)
            trunkHeight = minHeight;

        int radius = (int)(maxRadius * _fertility);
        if (radius < minRadius)
            radius = minRadius;

        queue = MakeColumn(queue, position, trunkHeight, blockIDTreeTrunk); // trunk

        //for (int i = 0; i < height; i++)
        //    queue = Fill(queue, position, height + i, -radius, radius, -radius, radius, blockID); // leaves

        for (int y = 0; y < 7; y++)
        {
            for (int x = -radius; x < radius; x++)
            {
                for (int z = -radius; z < radius; z++)
                {
                    byte blockID = PorousBlocks(maxRadius, position, new Vector3Int(x, y, z), _blockID, 0.515f); // leaves

                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + trunkHeight + y, position.z + z), blockID));
                }
            }
        }

        return queue;
    }

    static Queue<VoxelMod> MakeTreeSavanna(Vector3Int position, int minHeight, int maxHeight, float _fertility)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int height = (int)(maxHeight * _fertility);
        if (height < minHeight)
            height = minHeight;

        queue = MakeColumn(queue, position, height, blockIDTreeTrunk); // trunk

        for (int i = 1; i < height; i++)
            queue.Enqueue(new VoxelMod(new Vector3Int(position.x + 1, position.y + i + height / 2, position.z), blockIDTreeTrunk)); // trunk

        return queue;
    }

    static Queue<VoxelMod> MakeCacti(Vector3Int position, int minHeight, int maxHeight, float _fertility)
    {

        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int height = (int)(maxHeight * _fertility);

        if (height < minHeight)
            height = minHeight;

        queue = MakeColumn(queue, position, height, blockIDCacti); // cacti

        return queue;
    }

    static Queue<VoxelMod> MakeTestRainbow(Vector3Int position)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int numberOfBlockIDs = 9;

        for (int i = 2; i < numberOfBlockIDs + 2; i++)
            queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y + i, position.z), (byte)i));

        return queue;
    }

    static Queue<VoxelMod> MakeMushroomLarge(Vector3Int position, int minHeight, int maxHeight, int minRadius, int maxRadius, float _fertility, byte _blockID)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int height = (int)(maxHeight * _fertility);
        if (height < minHeight)
            height = minHeight;

        int radius = (int)(maxRadius * _fertility);
        if (radius < minRadius)
            radius = minRadius;

        queue = MakeColumn(queue, position, height + radius - 1, blockIDMushroomLargeStem); // trunk

        for (int y = 0; y < radius; y++)
        {
            for (int x = -radius; x < radius; x++)
            {
                for (int z = -radius; z < radius; z++)
                {
                    if (Mathf.Abs(x) == radius - y || Mathf.Abs(z) == radius - y || Mathf.Abs(x) == Mathf.Abs(z) && Mathf.Abs(x) == radius - 1 - y && Mathf.Abs(z) == radius - 1 - y)
                        queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + height + y, position.z + z), _blockID)); // mushroom top
                }
            }
        }
        return queue;
    }

    static Queue<VoxelMod> MakeMonolith(Vector3Int position, int minHeight, int maxHeight, float _fertility)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int height = (int)(maxHeight * _fertility);
        if (height < minHeight)
            height = minHeight;

        int radius = Mathf.FloorToInt(height / 3);
        if (radius < 1)
            radius = 1;

        for (int i = 1; i < height; i++)
            queue = Fill(queue, position, i, -radius, radius, -radius, radius, blockIDMonolith); // monolith

        return queue;
    }

    static Queue<VoxelMod> MakeBlock(Vector3Int position, byte _blockID)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();
        queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y + 1, position.z), _blockID));
        return queue;
    }

    static Queue<VoxelMod> MakeBoulder(Vector3Int position, float _fertility)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int height = (int)(3 * _fertility);
        int radius = (int)(5 * _fertility);

        for (int i = 1; i < height; i++)
            queue = Fill(queue, position, i, -radius, radius, -radius, radius, World.Instance.worldData.blockIDsubsurface); // large rock

        return queue;
    }

    static Queue<VoxelMod> MakeShrub(Vector3Int position, float fertility, byte _blockID)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int height = (int)(2 * fertility);
        int radius = (int)(3 * fertility);

        for (int i = 1; i < height; i++)
            queue = Fill(queue, position, i, -radius, radius, -radius, radius, _blockID); // small shrub
        return queue;
    }

    static Queue<VoxelMod> MakeGrass(Vector3Int position)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();
        queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y + 1, position.z), 17)); // grass
        return queue;
    }
    static Queue<VoxelMod> MakeGrassBrown(Vector3Int position)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();
        queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y + 1, position.z), 65)); // grass brown
        return queue;
    }
    static Queue<VoxelMod> MakeMushroomSmall(Vector3Int position)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();
        queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y + 1, position.z), 18)); // mushroomSmall
        return queue;
    }

    static Queue<VoxelMod> MakeBamboo(Vector3Int position, float fertility)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();
        int height = (int)(10 * fertility);

        queue = MakeColumn(queue, position, height, 19); // bamboo

        return queue;

    }
    static Queue<VoxelMod> MakeFlower(Vector3Int position)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();
        queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y + 1, position.z), 20)); // flower
        return queue;
    }

    static Queue<VoxelMod> MakeEvergreen(Vector3Int position, int minHeight, int maxHeight, float _fertility, byte _blockID)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int height = (int)(maxHeight * _fertility);
        if (height < minHeight)
            height = minHeight;

        int radius = Mathf.CeilToInt(height / 5);

        int yPrevious = 0;
        for (int y = 0; y < (height / 2) + 1; y += 2) // leaves (skips every 2 levels)
        {
            if (yPrevious + 4 == y) // subtracts from radius every 4
            {
                radius--;
                yPrevious = y;
            }

            if (radius < 0)
                radius = 0;

            for (int x = -radius; x < radius; x++)
            {
                for (int z = -radius; z < radius; z++)
                {
                    if(Mathf.Abs(x) + Mathf.Abs(z) < radius)
                        queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + Mathf.CeilToInt(height * 0.6f) + y, position.z + z), _blockID)); // leaves
                }
            }
        }

        queue = MakeColumn(queue, position, height, blockIDTreeTrunk); // trunk

        return queue;
    }

    static Queue<VoxelMod> MakeHoneyComb(Vector3Int position, int minHeight, int maxHeight, float fertility)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        int height = (int)(maxHeight * fertility);
        if (height < minHeight)
            height = minHeight;

        queue = MakeColumn(queue, position, height, blockIDHoneyComb); // trunk

        return queue;
    }

    static Queue<VoxelMod> MakeHugeTree(Vector3Int position, byte _blockID)
    {
        position = new Vector3Int(position.x, position.y + 1, position.z); // ensure the large trees are above the ground
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        if(position.y + 30 > VoxelData.ChunkHeight)
        {
            //Debug.Log("Huge tree too tall for chunk");
            return queue;
        }

        int height = 30;
        int radius = Mathf.FloorToInt(height * 0.9f);

        for (int y = 0; y < Mathf.FloorToInt(height * 0.6f); y++) // trunk
        {
            radius-= 1;

            if (radius < 6)
                radius = 6;

            for (int x = -radius; x < radius; x++)
            {
                for (int z = -radius; z < radius; z++)
                {
                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + y, position.z + z), PorousBlocks(radius, position, new Vector3Int(x, y, z), blockIDTreeTrunk, 0.8f))); // trunk
                }
            }
        }

        for (int y = Mathf.FloorToInt(height * 0.6f); y < Mathf.FloorToInt(height * 0.8f); y++) // leaves and hanging vines
        {
            radius += 6;

            for (int x = -radius; x < radius; x++)
            {
                for (int z = -radius; z < radius; z++)
                {
                    byte blockID = PorousBlocks(radius, position, new Vector3Int(x, y, z), _blockID, 0.7f); // leaves by default

                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + height + y, position.z + z), PorousBlocks(radius, position, new Vector3Int(x, y, z), _blockID, 0.7f))); // leaves

                    float percentage = Mathf.Clamp(Noise.Get2DPerlin(new Vector2(x, z), 1, 20f), 0, 1); // hanging vines
                    if (blockID != 0 && percentage < 0.2f)
                    {
                        for (int i = height; i > height - height * percentage * 3; i--)
                        {
                            queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + i, position.z + z), PorousBlocks(radius, position, new Vector3Int(x, y, z), _blockID, 0.7f)));
                        }
                    }
                }
            }
        }

        for (int y = Mathf.FloorToInt(height * 0.8f); y < height; y++) // tree top
        {
            radius -= 6;

            for (int x = -radius; x < radius; x++)
            {
                for (int z = -radius; z < radius; z++)
                {
                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + y, position.z + z), PorousBlocks(radius, position, new Vector3Int(x, y, z), _blockID, 0.7f)));
                }
            }
        }

        return queue;
    }

    static Queue<VoxelMod> MakeColumnLarge(Vector3Int position)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();

        position = new Vector3Int(position.x, 0, position.z);

        queue = MakeColumn(queue, position, VoxelData.ChunkHeight, blockIDColumn);
        queue = MakeColumn(queue, new Vector3Int(position.x, VoxelData.ChunkHeight, position.z + 1), VoxelData.ChunkHeight, blockIDColumn);
        queue = MakeColumn(queue, new Vector3Int(position.x + 1, VoxelData.ChunkHeight, position.z), VoxelData.ChunkHeight, blockIDColumn);
        queue = MakeColumn(queue, new Vector3Int(position.x + 1, VoxelData.ChunkHeight, position.z + 1), VoxelData.ChunkHeight, blockIDColumn);

        return queue;
    }

    static Queue<VoxelMod> MakeColumn(Queue<VoxelMod> queue, Vector3Int position, int height, byte blockID)
    {
        for (int i = 0; i < height; i++)
            queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y + i, position.z), blockID));

        return queue;
    }

    static Queue<VoxelMod> MakeRowX(Queue<VoxelMod> queue, Vector3Int position, int xStart, int xEnd, int y, int z, byte _blockID)
    {
        // bounds checking to ensure the input size of column cannot exceed the size of the structure.
        xStart = Mathf.Clamp(xStart, 0, VoxelData.ChunkWidth);
        xEnd = Mathf.Clamp(xEnd, 0, VoxelData.ChunkWidth);
        if (xEnd > xStart)
            xEnd = xStart;
        y = Mathf.Clamp(y, 0, VoxelData.ChunkHeight);
        z = Mathf.Clamp(z, 0, VoxelData.ChunkWidth);

        for (int i = xStart; i < xEnd; i++)
            queue.Enqueue(new VoxelMod(new Vector3Int(position.x + i, position.y, position.z), _blockID));

        return queue;
    }

    static Queue<VoxelMod> MakeRowZ(Queue<VoxelMod> queue, Vector3Int position, int x, int y, int zStart, int zEnd, byte _blockID)
    {
        // bounds checking to ensure the input size of column cannot exceed the size of the structure.
        x = Mathf.Clamp(x, 0, VoxelData.ChunkWidth);
        y = Mathf.Clamp(y, 0, VoxelData.ChunkHeight);
        zStart = Mathf.Clamp(zStart, 0, VoxelData.ChunkWidth);
        zEnd = Mathf.Clamp(zEnd, 0, VoxelData.ChunkWidth);
        if (zEnd > zStart)
            zEnd = zStart;

        for (int i = zStart; i < zEnd; i++)
            queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y, position.z + i), _blockID));

        return queue;
    }

    static Queue<VoxelMod> Fill(Queue<VoxelMod> queue, Vector3Int position, int y, int xStart, int xEnd, int zStart, int zEnd, byte _blockID)
    {
        // bounds checking to ensure the input size of column cannot exceed the size of the structure.
        xStart = Mathf.Clamp(xStart, 0, VoxelData.ChunkWidth);
        xEnd = Mathf.Clamp(xEnd, 0, VoxelData.ChunkWidth);
        if (xEnd > xStart)
            xEnd = xStart;
        y = Mathf.Clamp(y, 0, VoxelData.ChunkHeight);
        zStart = Mathf.Clamp(zStart, 0, VoxelData.ChunkWidth);
        zEnd = Mathf.Clamp(zEnd, 0, VoxelData.ChunkWidth);
        if (zEnd > zStart)
            zEnd = zStart;

        for (int i = xStart; i < xEnd; i++)
        {
            for (int j = 0; j < zEnd; i++)
            {
                queue.Enqueue(new VoxelMod(new Vector3Int(position.x + i, position.y + y, position.z + j), _blockID));
            }
        }

        return queue;
    }

    public static byte PorousBlocks(float maxRadius, Vector3Int treePosition, Vector3Int voxelPosition, byte _blockID, float threshold)
    {
        ////Random.Range is not threadsafe https://answers.unity.com/questions/945837/why-isnt-randomrange-thread-safe.html
        ////System.Random produced all true for rand.NextDouble() > 0.5f... (negligible performance difference compared to 3DPerlin Noise calculation so chose to keep 3DPerlin calc)
        //var rand = new System.Random();
        //if (rand.NextDouble() > 0.5f)
        //    return _blockID;
        //else
        //    return 0;

        if (Noise.Get3DPerlin(voxelPosition, treePosition.x + treePosition.z, 0.5f, Mathf.Clamp((Mathf.Abs(voxelPosition.x) + Mathf.Abs(voxelPosition.z)) / maxRadius, 0, threshold)))
            return _blockID;
        else
            return 0;
    }

    public static byte GetMixedBlockID(Vector3Int treePosition, Vector3Int voxelPosition, byte zero, byte one, byte two, byte three)
    {
        switch ((byte)Mathf.Clamp(Noise.Get2DPerlin(new Vector2(voxelPosition.x, voxelPosition.z), treePosition.x + treePosition.z, 0.8f) * 3, 0, 3))
        {
            case 0:
                return zero;
            case 1:
                return one;
            case 2:
                return two;
            case 3:
                return three;
        }
        return 0;
    }

    static void ReserveSpaceVBO(Queue<VoxelMod> queue, Vector3Int position, int xRadius, int zRadius, bool isBase)
    {
        float factor = 1f;
        int heightStart = 0;
        int heightEnd = Mathf.RoundToInt((VoxelData.ChunkHeight - position.y) * factor);

        if (isBase) // if is base use imported base dimensions, otherwise set start at position and end at chunk ceiling
        {
            heightStart = position.y;
            xRadius = Mathf.RoundToInt(xRadius * factor);
            zRadius = Mathf.RoundToInt(zRadius * factor);
            heightEnd = Mathf.RoundToInt(LDrawImportRuntime.Instance.baseObSizeY * factor);
        }

        for (int x = -xRadius; x < xRadius * 1.5f; x++)
        {
            for (int z = -zRadius; z < zRadius * 1.5f; z++)
            {
                for (int y = heightStart; y < heightEnd; y++)
                {
                    // + 1 to offset voxels to be aligned with center of plates
                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y, position.z + z), 3)); // make stone 'baseplate' for model to sit on
                    queue.Enqueue(new VoxelMod(new Vector3Int(position.x + x, position.y + y, position.z + z), 0)); // reserve space for vboImport by creating air blocks in space it takes up
                }
            }
        }
    }

    static Queue<VoxelMod> MakeBaseVBOImport(Vector3Int position)
    {
        Queue<VoxelMod> queue = new Queue<VoxelMod>();
        LDrawImportRuntime.Instance.CalcBaseObSize(World.Instance.baseOb);
        int xRadius = LDrawImportRuntime.Instance.baseObSizeX / 2;
        int zRadius = LDrawImportRuntime.Instance.baseObSizeZ / 2;
        xRadius += 1; // safety boundary in case import is offset by 1 block
        zRadius += 1; // safety boundary in case import is offset by 1 block
        byte blockID = 12;
        ReserveSpaceVBO(queue, position, xRadius, zRadius, true);
        queue.Enqueue(new VoxelMod(new Vector3Int(position.x, position.y + 1, position.z), blockID)); // add vboImport placeholder voxel to flag to world to add VBO
        return queue;
    }
}