using UnityEngine;
using System.Collections.Generic;

// モンスターの基本データ
[CreateAssetMenu(fileName = "NewMonster", menuName = "MonsterSystem/MonsterData")]
public class MonsterData : ScriptableObject
{
    [System.Serializable]
    public class BaseStats
    {
        [Header("HP")] [SerializeField] public int hp;
        [Header("Attack")] [SerializeField] public int attack;
        [Header("Defense")] [SerializeField] public int defense;
        [Header("Special Attack")] [SerializeField] public int spAttack;
        [Header("Special Defense")] [SerializeField] public int spDefense;
        [Header("Speed")] [SerializeField] public int speed;
    }

    [System.Serializable]
    public struct LevelUpMove
    {
        public int level;
        public MoveData move;
    }

    [Header("ID")] [SerializeField] public int id;
    [Header("Name")] [SerializeField] public string monsterName;

    [Header("Type 1")] [SerializeField] public MonsterType type1 = MonsterType.None;
    [Header("Type 2")] [SerializeField] public MonsterType type2 = MonsterType.None;

    [Header("Abilities")] [SerializeField] public List<AbilityData> abilities = new List<AbilityData>();

    [Header("Base Stats")] [SerializeField] public BaseStats baseStats = new BaseStats();

    [Header("Learnable Moves")] [SerializeField] public List<MoveData> learnableMoves = new List<MoveData>();
    [Header("Level Up Moves")] [SerializeField] public List<LevelUpMove> levelUpMoves = new List<LevelUpMove>();

    [Header("Evolution Target")] [SerializeField] public MonsterData evolutionTarget;
    [Header("Evolution Level")] [SerializeField] public int evolutionLevel;
    [Header("Evolution Item")] [SerializeField] public ItemData evolutionItem;

    [Header("Experience Growth")] [SerializeField] public ExperienceGrowthType experienceGrowthType = ExperienceGrowthType.MediumFast;

    [Header("Icon")] [SerializeField] public Sprite icon;
    [Header("2D Battle Sprite")] [SerializeField] public Sprite sprite2D;
    [Header("3D Model")] [SerializeField] public GameObject model3D;

    // 既存コード互換用
    public int maxHP { get => baseStats.hp; set => baseStats.hp = value; }
    public int attack { get => baseStats.attack; set => baseStats.attack = value; }
    public int defense { get => baseStats.defense; set => baseStats.defense = value; }
    public int spAttack { get => baseStats.spAttack; set => baseStats.spAttack = value; }
    public int spDefense { get => baseStats.spDefense; set => baseStats.spDefense = value; }
    public int speed { get => baseStats.speed; set => baseStats.speed = value; }
}