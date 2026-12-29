
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerLauncher : MonoBehaviour
{
    [Header("Player Movement")]
    public float movementSpeed = 5f;
    public float movementRange = 4.5f;

    [Header("Launch Settings")]
    public float powerChangeSpeed = 0.3f;
    public float baseLaunchForce = 3f;
    public float forcePerPower = 3f;

    [Header("Stamina Settings")]
    public float baseStamina = 100f;
    public float staminaPerEndurancePoint = 15f;
    public float maxStamina = 100f;
    public float staminaCostPerPower = 5f;

    [Header("Aim Dots")]
    public float dotSpacing = 0.25f;
    public float dotSize = 0.15f;

    [Header("Return Settings")]
    public Transform entrancePoint;
    public float stopSpeed = 0.35f;
    public float returnDelay = 0.5f;
    public float pullBackDuration = 0.8f;

    [Header("Exit Gate")]
    public ExitGate exitGate;

    [Header("Exit Doinks")]
    public int maxExitDoinks = 3;

    private int exitDoinksRemaining;

    public int ExitDoinksRemaining
    {
        get { return exitDoinksRemaining; }
    }

    private Rigidbody2D rb;
    private Camera mainCamera;

    private int currentPower = 1;
    private int powerDirection = 1;
    private float powerTimer;

    private float currentStamina;

    public float CurrentStamina
    {
        get { return currentStamina; }
    }

    private float stopTimer;
    private float bonusMaxStamina;
    private PlayerTrainingStats trainingStats;

    private Vector2 startingPosition;
    private Vector2 launchPosition;

    private bool hasLaunched = false;
    private bool isReturning = false;
    private bool launchedDuringCombat = false;

    private SpriteRenderer[] aimDots;
    private GameObject dotsParent;
    private Sprite dotSprite;
    private Texture2D dotTexture;

    // Room cleared
    public bool HasFreeExitDoinks
    {
        get
        {
            return exitGate != null &&
                   exitGate.IsUnlocked;
        }
    }

    public bool CanAffordLaunch
    {
        get
        {
            return HasFreeExitDoinks ||
                   currentStamina >= staminaCostPerPower;
        }
    }

    public bool IsShotInProgress
    {
        get
        {
            return hasLaunched || isReturning;
        }
    }

    public bool OutOfExitDoinks
    {
        get
        {
            return HasFreeExitDoinks &&
                   exitDoinksRemaining <= 0 &&
                   !IsShotInProgress;
        }
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;

        if (exitGate == null)
            exitGate = FindFirstObjectByType<ExitGate>();

        startingPosition = rb.position;
        launchPosition = startingPosition;

        trainingStats =
            GetComponent<PlayerTrainingStats>();

        RefreshStaminaFromEndurance();
        currentStamina = maxStamina;

        exitDoinksRemaining = maxExitDoinks;

        CreateAimDots();
    }

    void Update()
    {
        RefreshStaminaFromEndurance();

        if (hasLaunched)
        {
            if (!isReturning)
                CheckPlayerSpeed();
        }
        else
        {
            UpdatePower();

            if (Mouse.current != null &&
                Mouse.current.leftButton.wasPressedThisFrame)
            {
                LaunchPlayer();
            }
        }

        UpdateAimDots();
    }

    void FixedUpdate()
    {
        MovePlayer();
    }

    // Move along the entrance
    void MovePlayer()
    {
        if (hasLaunched ||
            isReturning ||
            HasFreeExitDoinks)
        {
            return;
        }

        if (Keyboard.current == null ||
            mainCamera == null)
        {
            return;
        }

        float movement = 0f;

        if (Keyboard.current.aKey.isPressed)
            movement -= 1f;

        if (Keyboard.current.dKey.isPressed)
            movement += 1f;

        if (movement == 0f)
            return;

        float centerX = entrancePoint != null
            ? entrancePoint.position.x
            : startingPosition.x;

        float leftLimit =
            centerX - movementRange;

        float rightLimit =
            centerX + movementRange;

        float halfWidth =
            mainCamera.orthographicSize *
            mainCamera.aspect;

        float cameraX =
            mainCamera.transform.position.x;

        leftLimit = Mathf.Max(
            leftLimit,
            cameraX - halfWidth + 1f
        );

        rightLimit = Mathf.Min(
            rightLimit,
            cameraX + halfWidth - 1f
        );

        if (leftLimit > rightLimit)
            return;

        Vector2 newPosition = rb.position;

        newPosition.x = Mathf.Clamp(
            newPosition.x +
            movement *
            movementSpeed *
            Time.fixedDeltaTime,
            leftLimit,
            rightLimit
        );

        newPosition.y = entrancePoint != null
            ? entrancePoint.position.y
            : startingPosition.y;

        rb.MovePosition(newPosition);
    }

    // Cycle power from 1 to 4
    void UpdatePower()
    {
        powerTimer += Time.deltaTime;

        float interval = Mathf.Max(
            0.05f,
            powerChangeSpeed
        );

        while (powerTimer >= interval)
        {
            powerTimer -= interval;
            currentPower += powerDirection;

            if (currentPower >= 4)
            {
                currentPower = 4;
                powerDirection = -1;
            }
            else if (currentPower <= 1)
            {
                currentPower = 1;
                powerDirection = 1;
            }
        }
    }

    // Aim toward the mouse
    Vector2 GetAimDirection()
    {
        if (mainCamera == null ||
            Mouse.current == null)
        {
            return Vector2.up;
        }

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Vector3 screenPosition = new Vector3(
            mousePosition.x,
            mousePosition.y,
            Mathf.Abs(
                transform.position.z -
                mainCamera.transform.position.z
            )
        );

        Vector3 mouseWorld =
            mainCamera.ScreenToWorldPoint(
                screenPosition
            );

        Vector2 direction =
            (Vector2)(
                mouseWorld - transform.position
            );

        if (direction.sqrMagnitude < 0.001f)
            return Vector2.up;

        return direction.normalized;
    }

    // Launch the player
    void LaunchPlayer()
    {
        bool freeLaunch = HasFreeExitDoinks;

        float staminaCost =
            currentPower * staminaCostPerPower;

        if (freeLaunch)
        {
            if (exitDoinksRemaining <= 0)
            {
                Debug.Log("NO EXIT DOINKS LEFT!");
                return;
            }

            exitDoinksRemaining--;

            Debug.Log(
                "Exit doinks remaining: " +
                exitDoinksRemaining
            );
        }
        else
        {
            if (currentStamina < staminaCost)
            {
                Debug.Log(
                    "Not enough stamina!"
                );
                return;
            }

            currentStamina -= staminaCost;
        }

        launchPosition = rb.position;
        launchedDuringCombat = !freeLaunch;

        float launchForce =
            baseLaunchForce +
            currentPower * forcePerPower;

        Vector2 direction = GetAimDirection();

        rb.linearVelocity = Vector2.zero;

        rb.AddForce(
            direction * launchForce,
            ForceMode2D.Impulse
        );

        hasLaunched = true;
        stopTimer = 0f;

        if (freeLaunch)
        {
            Debug.Log(
                "FREE DOINK! Power: " +
                currentPower
            );
        }
        else
        {
            Debug.Log(
                "DOINK! Power: " +
                currentPower +
                " | Stamina left: " +
                currentStamina
            );
        }
    }

    // Check when the player slows down
    void CheckPlayerSpeed()
    {
        float speed =
            rb.linearVelocity.magnitude;

        if (speed <= stopSpeed)
        {
            stopTimer += Time.deltaTime;

            if (stopTimer >= returnDelay)
            {
                if (launchedDuringCombat)
                    ReturnToLaunchPosition();
                else
                    StopAtLandingSpot();
            }
        }
        else
        {
            stopTimer = 0f;
        }
    }

    // Stop after a free exit doink
    void StopAtLandingSpot()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        hasLaunched = false;
        isReturning = false;
        launchedDuringCombat = false;
        stopTimer = 0f;

        ResetPower();

        Debug.Log(
            "Landed! Ready for another free doink!"
        );
    }

    // Return after combat
    void ReturnToLaunchPosition()
    {
        if (isReturning)
            return;

        StartCoroutine(
            PullBackToLaunchPosition()
        );
    }

    IEnumerator PullBackToLaunchPosition()
    {
        isReturning = true;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.simulated = false;

        Vector3 startPosition =
            transform.position;

        Vector3 targetPosition = new Vector3(
            launchPosition.x,
            launchPosition.y,
            transform.position.z
        );

        float elapsed = 0f;

        float duration = Mathf.Max(
            0.05f,
            pullBackDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            float smoothT =
                t * t * (3f - 2f * t);

            transform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                smoothT
            );

            yield return null;
        }

        transform.position = targetPosition;
        rb.position = targetPosition;

        rb.simulated = true;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        hasLaunched = false;
        isReturning = false;
        launchedDuringCombat = false;
        stopTimer = 0f;

        ResetPower();

        Debug.Log(
            "Player returned to launch position!"
        );
    }

    // Reset launch power
    void ResetPower()
    {
        currentPower = 1;
        powerDirection = 1;
        powerTimer = 0f;
    }

    // Endurance increases maximum stamina
    public void RefreshStaminaFromEndurance()
    {
        if (trainingStats == null)
        {
            trainingStats =
                GetComponent<PlayerTrainingStats>();
        }

        int endurance = trainingStats != null
            ? trainingStats.GetStat(
                TrainingStat.Endurance
            )
            : 10;

        float newMax = Mathf.Max(
            10f,
            baseStamina +
            (endurance - 10) *
            staminaPerEndurancePoint +
            bonusMaxStamina
        );

        if (Mathf.Approximately(
            newMax,
            maxStamina))
        {
            return;
        }

        float change =
            newMax - maxStamina;

        maxStamina = newMax;

        currentStamina = Mathf.Clamp(
            currentStamina + change,
            0f,
            maxStamina
        );

        Debug.Log(
            "END: " + endurance +
            " | Max Stamina: " +
            maxStamina
        );
    }

    // Extra maximum stamina
    public void UpgradeMaxStamina(float amount)
    {
        if (amount <= 0f)
            return;

        bonusMaxStamina += amount;
        RefreshStaminaFromEndurance();
    }

    // Restore stamina from combos
    public void RestoreStamina(float amount)
    {
        if (amount <= 0f)
            return;

        currentStamina = Mathf.Clamp(
            currentStamina + amount,
            0f,
            maxStamina
        );

        Debug.Log(
            "Stamina restored: +" +
            amount +
            " | Current: " +
            currentStamina
        );
    }

    // Refill at the start of a room
    public void RefillStaminaForNewRoom()
    {
        RefreshStaminaFromEndurance();
        currentStamina = maxStamina;

        Debug.Log(
            "Stamina refilled to " +
            currentStamina
        );
    }

    // Reset for the next dungeon room
    public void ResetForNewRoom()
    {
        StopAllCoroutines();

        rb.simulated = true;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        Vector2 newPosition = entrancePoint != null
            ? (Vector2)entrancePoint.position
            : startingPosition;

        rb.position = newPosition;

        transform.position = new Vector3(
            newPosition.x,
            newPosition.y,
            transform.position.z
        );

        launchPosition = newPosition;

        hasLaunched = false;
        isReturning = false;
        launchedDuringCombat = false;
        stopTimer = 0f;

        ResetPower();
        RefillStaminaForNewRoom();

        exitDoinksRemaining = maxExitDoinks;

        Debug.Log(
            "Player ready for the next room!"
        );
    }

    // Create the aiming dots
    void CreateAimDots()
    {
        dotsParent = new GameObject(
            "Aim Dots"
        );

        dotTexture = new Texture2D(
            12,
            12,
            TextureFormat.RGBA32,
            false
        );

        dotTexture.filterMode =
            FilterMode.Point;

        for (int x = 0; x < 12; x++)
        {
            for (int y = 0; y < 12; y++)
            {
                float distance =
                    Vector2.Distance(
                        new Vector2(x, y),
                        new Vector2(5.5f, 5.5f)
                    );

                dotTexture.SetPixel(
                    x,
                    y,
                    distance <= 4.5f
                        ? Color.white
                        : Color.clear
                );
            }
        }

        dotTexture.Apply();

        dotSprite = Sprite.Create(
            dotTexture,
            new Rect(0, 0, 12, 12),
            new Vector2(0.5f, 0.5f),
            12f
        );

        aimDots = new SpriteRenderer[16];

        for (int i = 0; i < aimDots.Length; i++)
        {
            GameObject dot =
                new GameObject("Aim Dot");

            dot.transform.SetParent(
                dotsParent.transform
            );

            dot.transform.localScale =
                Vector3.one * dotSize;

            SpriteRenderer sr =
                dot.AddComponent<SpriteRenderer>();

            sr.sprite = dotSprite;
            sr.color = Color.white;
            sr.sortingOrder = 100;

            aimDots[i] = sr;
        }
    }

    // Update the aiming dots
    void UpdateAimDots()
    {
        if (aimDots == null)
            return;

        Vector2 direction = GetAimDirection();

        int visibleDots =
            currentPower * 4;

        for (int i = 0; i < aimDots.Length; i++)
        {
            bool showDot =
                !hasLaunched &&
                !isReturning &&
                i < visibleDots;

            aimDots[i].gameObject.SetActive(
                showDot
            );

            if (!showDot)
                continue;

            float distance =
                0.55f + i * dotSpacing;

            Vector2 position =
                (Vector2)transform.position +
                direction * distance;

            aimDots[i].transform.position =
                position;
        }
    }

    // Extra exit doinks from items
    public void UpgradeExitDoinks(int amount)
    {
        if (amount <= 0)
            return;

        maxExitDoinks += amount;
        exitDoinksRemaining += amount;

        Debug.Log(
            "Max exit doinks: " +
            maxExitDoinks
        );
    }

    void OnDestroy()
    {
        if (dotsParent != null)
            Destroy(dotsParent);

        if (dotSprite != null)
            Destroy(dotSprite);

        if (dotTexture != null)
            Destroy(dotTexture);
    }
}
