
using UnityEngine;

public class EnemyLootDrop : MonoBehaviour
{
    [Header("Loot Prefabs")]
    public GameObject silverCoin;
    public GameObject goldCoin;
    public GameObject emerald;
    public GameObject diamond;

    [Header("Drop Amount")]
    public int minDrops = 1;
    public int maxDrops = 3;

    [Header("Loot Rarity Weights")]
    public int silverWeight = 70;
    public int goldWeight = 25;
    public int emeraldWeight = 4;
    public int diamondWeight = 1;

    [Header("Pop Out Settings")]
    public float minPopSpeed = 2f;
    public float maxPopSpeed = 5f;
    public float lootDamping = 8f;

    // ========================================
    // ABILITY COIN SETTINGS
    // ========================================

    [Header("Ability Coin Drops")]
    public GameObject abilityCoinPrefab;

    [Range(0f, 100f)]
    public float baseAbilityCoinChance = 10f;

    [Range(0f, 100f)]
    public float maximumAbilityCoinChance = 30f;

    // ========================================
    // DROP LOOT WHEN ENEMY DIES
    // ========================================

    public void DropLoot()
    {
        int amount = Random.Range(
            Mathf.Max(0, minDrops),
            Mathf.Max(0, maxDrops) + 1
        );

        // Drop normal currency.
        for (int i = 0; i < amount; i++)
        {
            GameObject lootPrefab = ChooseLoot();

            if (lootPrefab == null)
                continue;

            SpawnLootWithPop(lootPrefab);
        }

        // Ability Coins roll separately,
        // so normal loot is not affected.
        TryDropAbilityCoin();
    }

    // ========================================
    // ABILITY COIN DROP CHANCE
    // ========================================

    void TryDropAbilityCoin()
    {
        float luckBonus = 0f;

        // Find the player's inventory.
        PlayerItemInventory inventory =
            FindFirstObjectByType<PlayerItemInventory>();

        if (inventory != null)
        {
            // GetLuckBonus returns percentage
            // points, such as 4 for +4%.
            luckBonus = inventory.GetLuckBonus();
        }

        float finalChance = Mathf.Clamp(
            baseAbilityCoinChance + luckBonus,
            0f,
            maximumAbilityCoinChance
        );

        float roll = Random.Range(0f, 100f);

        Debug.Log(
            "Ability Coin Roll: " +
            roll.ToString("F1") +
            " | Drop Chance: " +
            finalChance.ToString("F1") + "%"
        );

        // Failed the drop roll.
        if (roll >= finalChance)
            return;

        // Make sure a prefab was assigned.
        if (abilityCoinPrefab == null)
        {
            Debug.LogWarning(
                "Ability Coin drop succeeded, " +
                "but no Ability Coin prefab " +
                "is assigned!"
            );

            return;
        }

        SpawnLootWithPop(abilityCoinPrefab);

        Debug.Log(
            "ABILITY COIN DROPPED!"
        );
    }

    // ========================================
    // SPAWN LOOT WITH POP-OUT PHYSICS
    // ========================================

    void SpawnLootWithPop(GameObject lootPrefab)
    {
        if (lootPrefab == null)
            return;

        GameObject loot = Instantiate(
            lootPrefab,
            transform.position,
            Quaternion.identity
        );

        Rigidbody2D rb =
            loot.GetComponent<Rigidbody2D>();

        if (rb == null)
        {
            rb = loot.AddComponent<Rigidbody2D>();
        }

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.linearDamping = lootDamping;
        rb.freezeRotation = true;

        // Random outward direction.
        Vector2 direction =
            Random.insideUnitCircle.normalized;

        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector2.up;
        }

        float speed = Random.Range(
            minPopSpeed,
            maxPopSpeed
        );

        // Pop out from the defeated enemy.
        rb.linearVelocity = direction * speed;
    }

    // ========================================
    // NORMAL LOOT RARITY
    // ========================================

    GameObject ChooseLoot()
    {
        int silver = silverCoin != null
            ? Mathf.Max(0, silverWeight)
            : 0;

        int gold = goldCoin != null
            ? Mathf.Max(0, goldWeight)
            : 0;

        int green = emerald != null
            ? Mathf.Max(0, emeraldWeight)
            : 0;

        int blue = diamond != null
            ? Mathf.Max(0, diamondWeight)
            : 0;

        int total = silver + gold + green + blue;

        if (total <= 0)
            return null;

        int roll = Random.Range(0, total);

        if (roll < silver)
            return silverCoin;

        roll -= silver;

        if (roll < gold)
            return goldCoin;

        roll -= gold;

        if (roll < green)
            return emerald;

        return diamond;
    }
}
