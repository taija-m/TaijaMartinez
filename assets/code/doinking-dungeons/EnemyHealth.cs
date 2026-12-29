
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public enum EnemyType
    {
        Slime,
        Skeleton,
        ArmoredSkeleton,
        Orc,
        ArmoredOrc,
        EliteOrc,
        Demon,
        SmallBloodMonster,
        BloodMonster,
        Hellhound,
        LavaSlime,
        EyeballMonster,
        FireSkull,
        HellBat,
        OrcRider,
        Necromancer,
        BlackKnight,
        FlameGolem
    }

    [Header("Enemy Settings")]
    public EnemyType enemyType = EnemyType.Slime;
    public int baseHealth = 2;
    public int contactDamage = 1;

    [Header("Difficulty Scaling")]
    public int roomNumber = 1;
    public float healthIncreasePerRoom = 0.15f;

    [Header("Damage Scaling")]
    public int damageIncreaseEveryTiers = 2;
    public int damageIncreaseAmount = 1;

    [Header("Enemy Defense")]
    [Range(0, 95)]
    public int enemyDodgeChance = 5;

    [Header("Collision Settings")]
    public float minHitSpeed = 1f;
    public float hitCooldown = 0.3f;

    [Header("Slime Healing")]
    [Range(0, 100)]
    public int slimeHealChance = 20;
    public int slimeHealAmount = 1;

    [Header("Enemy Animations")]
    public Animator enemyAnimator;

    public float deathAnimationDuration = 0.6f;

    private int currentHealth;
    private int maxHealth;
    private int scaledContactDamage;

    private float nextHitTime;
    private bool isDead;

    public int ScaledContactDamage =>
        scaledContactDamage;

    public int CurrentHealth =>
        currentHealth;

    public int MaxHealth =>
        maxHealth;

    public bool IsDead =>
        isDead;

    void Awake()
    {
        // Find animator
        if (enemyAnimator == null)
        {
            enemyAnimator =
                GetComponentInChildren<Animator>(true);
        }

        CalculateStats();
    }

    // Enemy difficulty scaling
    void CalculateStats()
    {
        int room = Mathf.Max(1, roomNumber);

        int difficultyTier = (room - 1) / 3;

        float healthMultiplier =
            1f +
            difficultyTier *
            Mathf.Max(0f, healthIncreasePerRoom);

        // Smooth health scaling
        maxHealth = Mathf.Max(
            1,
            Mathf.RoundToInt(
                baseHealth * healthMultiplier
            )
        );

        currentHealth = maxHealth;

        int damageIncreases =
            difficultyTier /
            Mathf.Max(1, damageIncreaseEveryTiers);

        scaledContactDamage =
            Mathf.Max(1, contactDamage) +
            damageIncreases *
            Mathf.Max(0, damageIncreaseAmount);

        isDead = false;
        nextHitTime = 0f;

        Debug.Log(
            enemyType +
            " | Room: " + room +
            " | HP: " + currentHealth +
            " | Damage: " + scaledContactDamage
        );
    }

    // Set room difficulty
    public void SetRoomNumber(int newRoomNumber)
    {
        roomNumber = Mathf.Max(
            1,
            newRoomNumber
        );

        CalculateStats();
    }

    // Player collision
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead || Time.time < nextHitTime)
            return;

        PlayerLauncher launcher =
            collision.gameObject.GetComponent<PlayerLauncher>();

        if (launcher == null)
            return;

        float hitSpeed =
            collision.relativeVelocity.magnitude;

        if (hitSpeed < minHitSpeed)
            return;

        PlayerCombat playerCombat =
            collision.gameObject.GetComponent<PlayerCombat>();

        if (playerCombat == null)
        {
            Debug.LogWarning(
                "PlayerCombat is missing from the Player GameObject!"
            );
            return;
        }

        nextHitTime = Time.time + hitCooldown;

        playerCombat.ResolveCollision(this);
    }

    // Take damage
    public void TakeDamage(
        int damage,
        PlayerHealth attackingPlayer = null)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(
            0,
            currentHealth - damage
        );

        Debug.Log(
            enemyType + " HP: " +
            currentHealth + "/" + maxHealth
        );

        if (currentHealth <= 0)
        {
            Die(attackingPlayer);
        }
        else
        {
            if (enemyAnimator != null)
            {
                enemyAnimator.SetTrigger("Hurt");
            }

            Debug.Log(enemyType + " hurt animation!");
        }
    }

    // Enemy death
    void Die(PlayerHealth attackingPlayer)
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log(enemyType + " defeated!");

        // Track kills
        RoomProgress roomProgress =
            FindFirstObjectByType<RoomProgress>();

        if (roomProgress != null)
        {
            roomProgress.RegisterEnemyKill();
        }
        else
        {
            Debug.LogWarning(
                "RoomProgress not found! Kill was not recorded."
            );
        }

        // Drop loot
        EnemyLootDrop lootDrop =
            GetComponent<EnemyLootDrop>();

        if (lootDrop != null)
        {
            Debug.Log("Loot drop system found!");
            lootDrop.DropLoot();
        }
        else
        {
            Debug.LogWarning(
                "EnemyLootDrop is missing!"
            );
        }

        // Slime healing
        if (enemyType == EnemyType.Slime &&
            attackingPlayer != null)
        {
            int healRoll = Random.Range(1, 101);

            if (healRoll <= slimeHealChance)
            {
                attackingPlayer.Heal(
                    slimeHealAmount
                );

                Debug.Log("Slime healing triggered!");
            }
        }

        PlayDeathAnimation();
    }

    // Play death animation
    void PlayDeathAnimation()
    {
        if (enemyAnimator == null)
        {
            Destroy(gameObject);
            return;
        }

        enemyAnimator.ResetTrigger("Hurt");
        enemyAnimator.SetTrigger("Die");

        float duration =
            Mathf.Max(0.05f, deathAnimationDuration);

        // Keep visual after enemy dies
        if (enemyAnimator.transform != transform)
        {
            Transform visual =
                enemyAnimator.transform;

            visual.SetParent(null, true);

            // Disable visual collisions
            Collider2D[] visualColliders =
                visual.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D col in visualColliders)
            {
                col.enabled = false;
            }

            Destroy(visual.gameObject, duration);

            Destroy(gameObject);

            Debug.Log("enemy death animation playing!");
            return;
        }

        // Root animator fallback
        Collider2D[] enemyColliders =
            GetComponentsInChildren<Collider2D>();

        foreach (Collider2D col in enemyColliders)
        {
            col.enabled = false;
        }

        Destroy(gameObject, duration);
    }
}
