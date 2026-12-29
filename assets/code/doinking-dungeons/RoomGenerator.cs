
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Tilemaps;

public class RoomGenerator : MonoBehaviour
{
    [Header("References")]
    public Camera roomCamera;
    public Transform player;
    public Transform entrancePoint;
    public Transform exitPoint;

    [Header("Dungeon Floor Art")]
    public DungeonFloorGenerator floorGenerator;

    [Header("Circular Pad Prefabs")]
    public GameObject[] circularPads;

    [Header("Wall Pad Prefabs")]
    public GameObject[] wallPads;

    [Header("Enemy Prefabs")]
    public GameObject[] enemyPrefabs;

    [Header("Enemy Settings")]
    public int startingEnemyCount = 1;
    public float enemySpacing = 1.5f;

    [Header("Treasure Chests")]
    public GameObject redChestPrefab;
    public GameObject blueChestPrefab;
    public GameObject greenChestPrefab;
    public float chestSpacing = 2.5f;
    public float luckPerExtraChest = 5f;

    [Range(0f, 1f)]
    public float baseBlueChestChance = 0.25f;

    public float blueChancePerLuck = 0.02f;

    [Range(0f, 1f)]
    public float maxBlueChestChance = 0.70f;

    [Range(0f, 1f)]
    public float baseGreenChestChance = 0.20f;

    [Header("Room Settings")]
    public int circularPadCount = 3;
    public int wallPadCount = 2;
    public float wallThickness = 0.5f;
    public float entranceClearance = 2f;
    public float exitClearance = 2f;
    public float padSpacing = 1.5f;

    [Header("Stone Wall Clearance")]
    public float backWallDepth = 3f;
    public float wallPadGap = 0.1f;
    public float interiorClearance = 1f;

    [Header("Top Wall Pad Position")]
    public float topWallPadRaise = 1f;

    [Header("Exit Position")]
    public float exitTriggerBelowWall = 0.2f;

    [Header("Keep Pads Away From Gates")]
    public float topExitPadClearance = 3f;
    public float bottomEntrancePadClearance = 3f;

    [Header("Wall Pad Overlap Protection")]
    public float wallPadVisualGap = 0.35f;
    public int wallPadSpawnAttempts = 120;

    private List<Vector2> usedPositions =
        new List<Vector2>();

    private List<GameObject> generatedPads =
        new List<GameObject>();

    private List<GameObject> generatedEnemies =
        new List<GameObject>();

    private List<GameObject> generatedChests =
        new List<GameObject>();

    void Start()
    {
        if (roomCamera == null)
            roomCamera = Camera.main;

        GenerateRoom();
    }

    // make the next room
    public void GenerateRoom()
    {
        if (roomCamera == null)
        {
            Debug.LogWarning("room camera is missing");
            return;
        }

        ClearGeneratedPads();
        ClearGeneratedEnemies();
        ClearGeneratedChests();

        usedPositions.Clear();

        if (floorGenerator != null)
        {
            floorGenerator.GenerateFloor(roomCamera);
        }

        ChooseRandomExit();

        // spawn chests before other objects
        GenerateChests();

        GenerateCircularPads();
        GenerateWallPads();
        GenerateEnemies();

        Debug.Log("random room generated!");
    }

    // find the space inside the walls
    Rect GetPlayableArea(float clearance)
    {
        float halfHeight =
            roomCamera.orthographicSize;

        float halfWidth =
            halfHeight * roomCamera.aspect;

        Vector2 center =
            roomCamera.transform.position;

        float sideInset =
            wallThickness + clearance;

        float bottomInset =
            wallThickness + clearance;

        float topInset =
            Mathf.Max(
                wallThickness,
                backWallDepth
            ) + clearance;

        float minX =
            center.x - halfWidth + sideInset;

        float maxX =
            center.x + halfWidth - sideInset;

        float minY =
            center.y - halfHeight + bottomInset;

        float maxY =
            center.y + halfHeight - topInset;

        return Rect.MinMaxRect(
            minX,
            minY,
            maxX,
            maxY
        );
    }

    // spawn exit on the top wall
    void ChooseRandomExit()
    {
        if (exitPoint == null || roomCamera == null)
        {
            Debug.LogWarning("exit or camera is missing");
            return;
        }

        float halfHeight =
            roomCamera.orthographicSize;

        float halfWidth =
            halfHeight * roomCamera.aspect;

        Vector3 center =
            roomCamera.transform.position;

        float horizontalRange = Mathf.Max(
            0f,
            halfWidth - wallThickness - 2.5f
        );

        float exitX =
            center.x + Random.Range(
                -horizontalRange,
                horizontalRange
            );

        // line exit up with wall tiles
        DungeonWallGenerator walls =
            FindFirstObjectByType<DungeonWallGenerator>();

        if (walls != null)
        {
            Tilemap tilemap =
                walls.GetComponent<Tilemap>();

            if (tilemap != null)
            {
                Vector3Int cell =
                    tilemap.WorldToCell(
                        new Vector3(
                            exitX,
                            center.y,
                            0f
                        )
                    );

                exitX =
                    tilemap.GetCellCenterWorld(cell).x;
            }
        }

        float backWallBottom =
            center.y + halfHeight
            - Mathf.Max(
                wallThickness,
                backWallDepth
            );

        float exitY =
            backWallBottom - exitTriggerBelowWall;

        exitPoint.position = new Vector3(
            exitX,
            exitY,
            exitPoint.position.z
        );

        exitPoint.rotation = Quaternion.identity;

        Debug.Log(
            "exit spawned on top wall at " +
            exitPoint.position
        );
    }

    // spawn random chests
    void GenerateChests()
    {
        if (redChestPrefab == null &&
            blueChestPrefab == null &&
            greenChestPrefab == null)
        {
            Debug.LogWarning(
                "No treasure chest prefabs assigned!"
            );
            return;
        }

        PlayerItemInventory inventory = null;

        if (player != null)
        {
            inventory =
                player.GetComponent<PlayerItemInventory>();

            if (inventory == null)
            {
                inventory =
                    player.GetComponentInParent<PlayerItemInventory>();
            }
        }

        float luck = inventory != null
            ? Mathf.Max(0f, inventory.GetLuckBonus())
            : 0f;

        // luck can give extra chests
        float extraChests =
            luck / Mathf.Max(0.01f, luckPerExtraChest);

        int guaranteedExtraChests =
            Mathf.FloorToInt(extraChests);

        float extraChance =
            extraChests - guaranteedExtraChests;

        int wantedChests =
            1 + guaranteedExtraChests;

        if (Random.value < extraChance)
        {
            wantedChests++;
        }

        Rect area = GetPlayableArea(
            Mathf.Max(1f, interiorClearance)
        );

        if (area.width <= 0f ||
            area.height <= 0f)
        {
            Debug.LogWarning(
                "Not enough floor space for chests!"
            );
            return;
        }

        int spawned = 0;

        for (int i = 0; i < wantedChests; i++)
        {
            bool placed = false;

            // try random spots first
            for (int attempt = 0; attempt < 100; attempt++)
            {
                Vector2 position = new Vector2(
                    Random.Range(area.xMin, area.xMax),
                    Random.Range(area.yMin, area.yMax)
                );

                if (TrySpawnChest(position, luck))
                {
                    placed = true;
                    spawned++;
                    break;
                }
            }

            // check the floor grid if needed
            if (!placed)
            {
                for (float y = area.yMin;
                     y <= area.yMax && !placed;
                     y += 0.5f)
                {
                    for (float x = area.xMin;
                         x <= area.xMax;
                         x += 0.5f)
                    {
                        Vector2 position =
                            new Vector2(x, y);

                        if (TrySpawnChest(position, luck))
                        {
                            placed = true;
                            spawned++;
                            break;
                        }
                    }
                }
            }

            if (!placed)
            {
                Debug.Log(
                    "No more room for extra chests."
                );
                break;
            }
        }

        Debug.Log(
            "Chests spawned: " +
            spawned + "/" + wantedChests +
            " | Luck: " + luck.ToString("F1")
        );
    }

    // spawn a red blue or green chest
    bool TrySpawnChest(Vector2 position, float luck)
    {
        if (!IsPositionClear(
            position,
            chestSpacing,
            false,
            true))
        {
            return false;
        }

        // luck improves blue chest chance
        float blueChance = blueChestPrefab != null
            ? Mathf.Clamp(
                baseBlueChestChance +
                luck * blueChancePerLuck,
                0f,
                Mathf.Clamp01(maxBlueChestChance)
            )
            : 0f;

        // green chests heal the player
        float greenChance = greenChestPrefab != null
            ? Mathf.Clamp(
                baseGreenChestChance,
                0f,
                1f - blueChance
            )
            : 0f;

        float roll = Random.value;
        GameObject prefab;

        if (roll < greenChance)
        {
            prefab = greenChestPrefab;
        }
        else if (roll < greenChance + blueChance)
        {
            prefab = blueChestPrefab;
        }
        else
        {
            prefab = redChestPrefab;
        }

        // use another chest if one is missing
        if (prefab == null)
        {
            if (redChestPrefab != null)
                prefab = redChestPrefab;
            else if (blueChestPrefab != null)
                prefab = blueChestPrefab;
            else
                prefab = greenChestPrefab;
        }

        if (prefab == null)
            return false;

        GameObject chest = Instantiate(
            prefab,
            position,
            Quaternion.identity,
            transform
        );

        generatedChests.Add(chest);
        usedPositions.Add(position);

        return true;
    }

    // remove old chests
    void ClearGeneratedChests()
    {
        foreach (GameObject chest in generatedChests)
        {
            if (chest != null)
            {
                chest.SetActive(false);
                Destroy(chest);
            }
        }

        generatedChests.Clear();
    }

    // spawn round pads
    void GenerateCircularPads()
    {
        if (circularPads == null ||
            circularPads.Length == 0)
        {
            return;
        }

        Rect area = GetPlayableArea(
            Mathf.Max(0.5f, interiorClearance)
        );

        if (area.width <= 0f ||
            area.height <= 0f)
        {
            Debug.LogWarning(
                "not enough room for circle pads"
            );
            return;
        }

        for (int i = 0; i < circularPadCount; i++)
        {
            for (int attempt = 0; attempt < 50; attempt++)
            {
                Vector2 position = new Vector2(
                    Random.Range(
                        area.xMin,
                        area.xMax
                    ),
                    Random.Range(
                        area.yMin,
                        area.yMax
                    )
                );

                if (!IsPositionClear(
                    position,
                    padSpacing
                ))
                {
                    continue;
                }

                GameObject prefab = circularPads[
                    Random.Range(
                        0,
                        circularPads.Length
                    )
                ];

                if (prefab == null)
                    continue;

                GameObject newPad = Instantiate(
                    prefab,
                    position,
                    Quaternion.identity,
                    transform
                );

                generatedPads.Add(newPad);
                usedPositions.Add(position);

                break;
            }
        }
    }

    // spawn long wall pads
    void GenerateWallPads()
    {
        if (wallPads == null ||
            wallPads.Length == 0)
        {
            return;
        }

        float halfHeight =
            roomCamera.orthographicSize;

        float halfWidth =
            halfHeight * roomCamera.aspect;

        Vector2 center =
            roomCamera.transform.position;

        float padLength = 2f;
        float padThickness = 0.5f;

        float gap = Mathf.Max(
            0.02f,
            wallPadGap
        );

        float topOfPlayableFloor =
            center.y + halfHeight
            - Mathf.Max(
                wallThickness,
                backWallDepth
            );

        float bottomOfPlayableFloor =
            center.y - halfHeight
            + wallThickness;

        float horizontalRange = Mathf.Max(
            0f,
            halfWidth
            - wallThickness
            - padLength / 2f
            - 0.5f
        );

        float minSideY =
            bottomOfPlayableFloor
            + padLength / 2f
            + 0.3f;

        float maxSideY =
            topOfPlayableFloor
            - padLength / 2f
            - 0.3f;

        for (int i = 0; i < wallPadCount; i++)
        {
            bool spawned = false;

            for (int attempt = 0;
                 attempt < Mathf.Max(
                     1,
                     wallPadSpawnAttempts
                 );
                 attempt++)
            {
                // pick a random wall
                int side = Random.Range(0, 4);

                Vector2 position = center;
                float rotation = 0f;

                switch (side)
                {
                    case 0:
                        // top wall
                        position.x += Random.Range(
                            -horizontalRange,
                            horizontalRange
                        );

                        // keep exit clear
                        if (exitPoint != null)
                        {
                            if (Mathf.Abs(
                                position.x -
                                exitPoint.position.x
                            ) < topExitPadClearance)
                            {
                                continue;
                            }
                        }

                        position.y =
                            topOfPlayableFloor
                            + topWallPadRaise
                            - padThickness / 2f
                            - gap;

                        rotation = 0f;
                        break;

                    case 1:
                        // bottom wall
                        position.x += Random.Range(
                            -horizontalRange,
                            horizontalRange
                        );

                        // keep entrance clear
                        if (entrancePoint != null)
                        {
                            if (Mathf.Abs(
                                position.x -
                                entrancePoint.position.x
                            ) < bottomEntrancePadClearance)
                            {
                                continue;
                            }
                        }

                        position.y =
                            bottomOfPlayableFloor
                            + padThickness / 2f
                            + gap;

                        rotation = 0f;
                        break;

                    case 2:
                        // left wall
                        if (maxSideY <= minSideY)
                            continue;

                        position.x =
                            center.x - halfWidth
                            + wallThickness
                            + padThickness / 2f
                            + gap;

                        position.y = Random.Range(
                            minSideY,
                            maxSideY
                        );

                        rotation = 90f;
                        break;

                    case 3:
                        // right wall
                        if (maxSideY <= minSideY)
                            continue;

                        position.x =
                            center.x + halfWidth
                            - wallThickness
                            - padThickness / 2f
                            - gap;

                        position.y = Random.Range(
                            minSideY,
                            maxSideY
                        );

                        rotation = 90f;
                        break;
                }

                if (!IsPositionClear(
                    position,
                    padLength + 0.5f,
                    true))
                {
                    continue;
                }

                GameObject prefab = wallPads[
                    Random.Range(
                        0,
                        wallPads.Length
                    )
                ];

                if (prefab == null)
                    continue;

                GameObject newPad = Instantiate(
                    prefab,
                    position,
                    Quaternion.Euler(
                        0f,
                        0f,
                        rotation
                    ),
                    transform
                );

                // flip art if needed
                FixWallPadArt(newPad, side);

                if (PadArtworkOverlaps(newPad))
                {
                    newPad.SetActive(false);
                    Destroy(newPad);

                    continue;
                }

                generatedPads.Add(newPad);
                usedPositions.Add(position);

                spawned = true;
                break;
            }

            if (!spawned)
            {
                Debug.LogWarning(
                    "couldnt find space for wall pad " +
                    (i + 1)
                );
            }
        }
    }

    // fix wall pad direction
    void FixWallPadArt(GameObject pad, int side)
    {
        if (pad == null)
            return;

        if (side == 0 || side == 2)
            return;

        // only flip the sprites
        SpriteRenderer[] sprites =
            pad.GetComponentsInChildren<SpriteRenderer>(
                true
            );

        foreach (SpriteRenderer sprite in sprites)
        {
            sprite.flipX = !sprite.flipX;
            sprite.flipY = !sprite.flipY;
        }
    }

    // check if wall pads overlap
    bool PadArtworkOverlaps(GameObject newPad)
    {
        Rect newBounds =
            GetPadVisualBounds(newPad);

        foreach (GameObject existingPad in generatedPads)
        {
            if (existingPad == null)
                continue;

            Rect existingBounds =
                GetPadVisualBounds(existingPad);

            if (RectsOverlapWithGap(
                newBounds,
                existingBounds,
                wallPadVisualGap
            ))
            {
                return true;
            }
        }

        return false;
    }

    // get pad sprite size
    Rect GetPadVisualBounds(GameObject pad)
    {
        SpriteRenderer[] sprites =
            pad.GetComponentsInChildren<SpriteRenderer>(
                true
            );

        Bounds combinedBounds = new Bounds();
        bool foundBounds = false;

        foreach (SpriteRenderer sprite in sprites)
        {
            if (!sprite.enabled ||
                !sprite.gameObject.activeInHierarchy ||
                sprite.sprite == null)
            {
                continue;
            }

            if (!foundBounds)
            {
                combinedBounds = sprite.bounds;
                foundBounds = true;
            }
            else
            {
                combinedBounds.Encapsulate(
                    sprite.bounds
                );
            }
        }

        // use colliders if no sprite is found
        if (!foundBounds)
        {
            Collider2D[] colliders =
                pad.GetComponentsInChildren<Collider2D>(
                    true
                );

            foreach (Collider2D padCollider in colliders)
            {
                if (!padCollider.enabled ||
                    !padCollider.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!foundBounds)
                {
                    combinedBounds = padCollider.bounds;
                    foundBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(
                        padCollider.bounds
                    );
                }
            }
        }

        // use default size if needed
        if (!foundBounds)
        {
            Vector3 position =
                pad.transform.position;

            bool sideways = Mathf.Abs(
                Mathf.Sin(
                    pad.transform.eulerAngles.z *
                    Mathf.Deg2Rad
                )
            ) > 0.7f;

            float width =
                sideways ? 0.5f : 2f;

            float height =
                sideways ? 2f : 0.5f;

            return Rect.MinMaxRect(
                position.x - width / 2f,
                position.y - height / 2f,
                position.x + width / 2f,
                position.y + height / 2f
            );
        }

        return Rect.MinMaxRect(
            combinedBounds.min.x,
            combinedBounds.min.y,
            combinedBounds.max.x,
            combinedBounds.max.y
        );
    }

    // leave space between wall pads
    bool RectsOverlapWithGap(
        Rect a,
        Rect b,
        float gap)
    {
        gap = Mathf.Max(0f, gap);

        return
            a.xMin < b.xMax + gap &&
            a.xMax > b.xMin - gap &&
            a.yMin < b.yMax + gap &&
            a.yMax > b.yMin - gap;
    }

    // spawn enemies for the current room
    void GenerateEnemies()
    {
        if (enemyPrefabs == null ||
            enemyPrefabs.Length == 0)
        {
            Debug.LogWarning(
                "no enemy prefabs assigned"
            );
            return;
        }

        RoomProgress roomProgress =
            GetComponent<RoomProgress>();

        int currentRoom = roomProgress != null
            ? Mathf.Max(
                1,
                roomProgress.roomNumber
            )
            : 1;

        // only spawn unlocked enemies
        List<GameObject> validPrefabs =
            new List<GameObject>();

        foreach (GameObject prefab in enemyPrefabs)
        {
            if (prefab == null)
                continue;

            EnemyHealth enemy =
                prefab.GetComponent<EnemyHealth>();

            if (enemy == null)
                continue;

            int minimumRoom = 1;

            switch (enemy.enemyType)
            {
                case EnemyHealth.EnemyType.Slime:
                    minimumRoom = 1;
                    break;

                case EnemyHealth.EnemyType.Skeleton:
                    minimumRoom = 5;
                    break;

                case EnemyHealth.EnemyType.Orc:
                    minimumRoom = 8;
                    break;

                case EnemyHealth.EnemyType.ArmoredSkeleton:
                    minimumRoom = 11;
                    break;

                case EnemyHealth.EnemyType.ArmoredOrc:
                    minimumRoom = 14;
                    break;

                case EnemyHealth.EnemyType.EliteOrc:
                    minimumRoom = 17;
                    break;

                default:
                    minimumRoom = 20;
                    break;
            }

            if (currentRoom < minimumRoom)
                continue;

            validPrefabs.Add(prefab);
        }

        if (validPrefabs.Count == 0)
        {
            Debug.LogWarning(
                "no enemies unlocked for room " +
                currentRoom
            );
            return;
        }

        Rect area = GetPlayableArea(
            wallThickness + 0.7f
        );

        float marginCorrection =
            Mathf.Max(0f, wallThickness);

        float minX =
            area.xMin + marginCorrection;

        float maxX =
            area.xMax - marginCorrection;

        float minY = area.yMin;
        float maxY = area.yMax;

        if (minX >= maxX || minY >= maxY)
        {
            Debug.LogWarning(
                "room is too small for enemies"
            );
            return;
        }

        int difficultyTier =
            Mathf.Max(0, (currentRoom - 2) / 3);

        int enemiesThisRoom = Mathf.Min(
            startingEnemyCount + difficultyTier,
            3
        );

        int spawned = 0;

        Debug.Log(
            "room " + currentRoom +
            " spawning " + enemiesThisRoom +
            " enemies"
        );

        for (int i = 0; i < enemiesThisRoom; i++)
        {
            bool foundPosition = false;

            for (int attempt = 0;
                 attempt < 150;
                 attempt++)
            {
                Vector2 position = new Vector2(
                    Random.Range(minX, maxX),
                    Random.Range(minY, maxY)
                );

                if (!IsPositionClear(
                    position,
                    enemySpacing,
                    false,
                    true
                ))
                {
                    continue;
                }

                SpawnEnemy(position, validPrefabs);

                foundPosition = true;
                spawned++;
                break;
            }

            // try the floor grid if needed
            if (!foundPosition)
            {
                for (float y = minY;
                     y <= maxY;
                     y += 0.75f)
                {
                    for (float x = minX;
                         x <= maxX;
                         x += 0.75f)
                    {
                        Vector2 position =
                            new Vector2(x, y);

                        if (!IsPositionClear(
                            position,
                            enemySpacing,
                            false,
                            true
                        ))
                        {
                            continue;
                        }

                        SpawnEnemy(
                            position,
                            validPrefabs
                        );

                        foundPosition = true;
                        spawned++;
                        break;
                    }

                    if (foundPosition)
                        break;
                }
            }

            if (!foundPosition)
            {
                Debug.LogWarning(
                    "couldnt find a spot for enemy " +
                    (i + 1)
                );
            }
        }

        Debug.Log(
            "enemies spawned " +
            spawned + "/" + enemiesThisRoom
        );
    }

    // spawn enemy with room scaling
    void SpawnEnemy(
        Vector2 position,
        List<GameObject> validPrefabs)
    {
        GameObject prefab = validPrefabs[
            Random.Range(
                0,
                validPrefabs.Count
            )
        ];

        GameObject newEnemy = Instantiate(
            prefab,
            position,
            Quaternion.identity,
            transform
        );

        RoomProgress roomProgress =
            GetComponent<RoomProgress>();

        int currentRoom = roomProgress != null
            ? Mathf.Max(
                1,
                roomProgress.roomNumber
            )
            : 1;

        EnemyHealth enemyHealth =
            newEnemy.GetComponent<EnemyHealth>();

        if (enemyHealth != null)
        {
            enemyHealth.SetRoomNumber(currentRoom);
        }

        generatedEnemies.Add(newEnemy);
        usedPositions.Add(position);

        Debug.Log(
            "spawned " +
            newEnemy.name +
            " at " + position
        );
    }

    // check if a spawn spot is clear
    bool IsPositionClear(
        Vector2 position,
        float spacing,
        bool isWallPad = false,
        bool skipColliderCheck = false)
    {
        float extraSpace =
            isWallPad ? 1f : 0f;

        if (entrancePoint != null)
        {
            if (Vector2.Distance(
                position,
                entrancePoint.position
            ) < entranceClearance + extraSpace)
            {
                return false;
            }
        }

        if (player != null)
        {
            if (Vector2.Distance(
                position,
                player.position
            ) < entranceClearance + extraSpace)
            {
                return false;
            }
        }

        if (exitPoint != null)
        {
            if (Vector2.Distance(
                position,
                exitPoint.position
            ) < exitClearance + extraSpace)
            {
                return false;
            }
        }

        foreach (Vector2 used in usedPositions)
        {
            if (Vector2.Distance(
                position,
                used
            ) < spacing)
            {
                return false;
            }
        }

        if (!isWallPad && !skipColliderCheck)
        {
            if (Physics2D.OverlapCircle(
                position,
                0.7f
            ) != null)
            {
                return false;
            }
        }

        return true;
    }

    // remove old pads
    void ClearGeneratedPads()
    {
        foreach (GameObject pad in generatedPads)
        {
            if (pad != null)
            {
                pad.SetActive(false);
                Destroy(pad);
            }
        }

        generatedPads.Clear();
    }

    // remove old enemies
    void ClearGeneratedEnemies()
    {
        foreach (GameObject enemy in generatedEnemies)
        {
            if (enemy != null)
            {
                enemy.SetActive(false);
                Destroy(enemy);
            }
        }

        generatedEnemies.Clear();
    }
}
