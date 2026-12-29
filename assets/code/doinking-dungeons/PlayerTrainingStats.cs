
using UnityEngine;

public enum TrainingStat
{
    Strength,
    Dexterity,
    Constitution,
    Intelligence,
    Wisdom,
    Charisma,
    Endurance
}

public enum PlayerClass
{
    Rogue,
    Mage,
    Paladin
}

// load stats before other player scripts
[DefaultExecutionOrder(-100)]
public class PlayerTrainingStats : MonoBehaviour
{
    private const string SelectedClassKey = "DND_SelectedClass";

    [Header("Character Class")]
    public PlayerClass selectedClass = PlayerClass.Rogue;

    [Header("Ability Coins")]
    public int abilityCoins = 0;
    public int trainingCost = 1;

    [Header("Player Stats")]
    public int strength = 10;
    public int dexterity = 10;
    public int constitution = 10;
    public int intelligence = 10;
    public int wisdom = 10;
    public int charisma = 10;
    public int endurance = 10;

    [Header("Stat Settings")]
    public int maxStat = 20;

    void Awake()
    {
        // load selected class and reset stats
        LoadSelectedClass();
        ResetForNewRun();
    }

    // get the class picked in character selection
    private void LoadSelectedClass()
    {
        int savedClass = PlayerPrefs.GetInt(
            SelectedClassKey,
            (int)selectedClass
        );

        // check if the saved class is valid
        if (savedClass < 0 || savedClass > 2)
        {
            Debug.LogWarning(
                "Invalid saved class. Using Rogue."
            );

            savedClass = 0;
        }

        selectedClass = (PlayerClass)savedClass;

        Debug.Log(
            "Character Selection loaded: " + selectedClass
        );
    }

    // set starting stats for each class
    public void SetClassStartingStats()
    {
        switch (selectedClass)
        {
            case PlayerClass.Rogue:
                strength = 12;
                dexterity = 15;
                constitution = 13;
                intelligence = 14;
                wisdom = 10;
                charisma = 8;
                endurance = 10;
                break;

            case PlayerClass.Mage:
                strength = 8;
                dexterity = 12;
                constitution = 13;
                intelligence = 15;
                wisdom = 14;
                charisma = 10;
                endurance = 10;
                break;

            case PlayerClass.Paladin:
                strength = 15;
                dexterity = 10;
                constitution = 13;
                intelligence = 8;
                wisdom = 12;
                charisma = 14;
                endurance = 10;
                break;
        }

        Debug.Log(
            selectedClass + " starting stats loaded!"
        );
    }

    // get a stat value
    public int GetStat(TrainingStat stat)
    {
        switch (stat)
        {
            case TrainingStat.Strength:
                return strength;

            case TrainingStat.Dexterity:
                return dexterity;

            case TrainingStat.Constitution:
                return constitution;

            case TrainingStat.Intelligence:
                return intelligence;

            case TrainingStat.Wisdom:
                return wisdom;

            case TrainingStat.Charisma:
                return charisma;

            case TrainingStat.Endurance:
                return endurance;

            default:
                return 0;
        }
    }

    // upgrade stats with ability coins
    public bool TryTrain(
        TrainingStat stat,
        out string message)
    {
        if (GetStat(stat) >= maxStat)
        {
            message = "That stat is already maxed out!";
            return false;
        }

        if (abilityCoins < trainingCost)
        {
            message = "Not enough Ability Coins!";
            return false;
        }

        int costPaid = trainingCost;

        abilityCoins -= costPaid;

        switch (stat)
        {
            case TrainingStat.Strength:
                strength++;
                break;

            case TrainingStat.Dexterity:
                dexterity++;
                break;

            case TrainingStat.Constitution:
                constitution++;
                break;

            case TrainingStat.Intelligence:
                intelligence++;
                break;

            case TrainingStat.Wisdom:
                wisdom++;
                break;

            case TrainingStat.Charisma:
                charisma++;
                break;

            case TrainingStat.Endurance:
                endurance++;
                break;
        }

        // increase the next training cost
        trainingCost = Mathf.CeilToInt(
            trainingCost * 1.35f
        );

        message =
            stat + " increased to " +
            GetStat(stat) + "!";

        Debug.Log(
            message +
            " Cost: " + costPaid +
            " | Next Cost: " + trainingCost +
            " | Ability Coins Left: " + abilityCoins
        );

        return true;
    }

    // add ability coins
    public void AddAbilityCoins(int amount)
    {
        if (amount <= 0)
            return;

        abilityCoins += amount;

        Debug.Log(
            "Ability Coins: " + abilityCoins
        );
    }

    // reset stats for a new run
    public void ResetForNewRun()
    {
        abilityCoins = 0;
        trainingCost = 1;

        SetClassStartingStats();

        Debug.Log(
            selectedClass +
            " training stats reset for new run!"
        );
    }

    // get jewelry bonuses for stats
    public float GetJewelryMultiplier(
        TrainingStat stat)
    {
        PlayerItemInventory inventory =
            GetComponent<PlayerItemInventory>();

        if (inventory == null)
            return 1f;

        ShopEffect effect;

        switch (stat)
        {
            case TrainingStat.Strength:
                effect = ShopEffect.StrengthMultiplier;
                break;

            case TrainingStat.Dexterity:
                effect = ShopEffect.DexterityMultiplier;
                break;

            case TrainingStat.Constitution:
                effect = ShopEffect.ConstitutionMultiplier;
                break;

            case TrainingStat.Intelligence:
                effect = ShopEffect.IntelligenceMultiplier;
                break;

            case TrainingStat.Wisdom:
                effect = ShopEffect.WisdomMultiplier;
                break;

            case TrainingStat.Charisma:
                effect = ShopEffect.CharismaMultiplier;
                break;

            default:
                return 1f;
        }

        return inventory.GetStatMultiplier(effect);
    }

    // keep this for older scripts
    public int GetEffectiveStat(
        TrainingStat stat)
    {
        return GetStat(stat);
    }

    // test giving ability coins
    [ContextMenu("TEST - Give 5 Ability Coins")]
    private void TestCoins()
    {
        AddAbilityCoins(5);
    }

    // test stats and jewelry bonuses
    [ContextMenu("TEST - Show Stats and Jewelry")]
    private void TestStats()
    {
        foreach (
            TrainingStat stat in
            System.Enum.GetValues(typeof(TrainingStat))
        )
        {
            Debug.Log(
                stat + ": " +
                GetStat(stat) +
                " | Jewelry x" +
                GetJewelryMultiplier(stat).ToString("F2")
            );
        }
    }
}
