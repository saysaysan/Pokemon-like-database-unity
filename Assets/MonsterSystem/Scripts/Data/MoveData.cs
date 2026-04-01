using UnityEngine;

[CreateAssetMenu(fileName = "NewMove", menuName = "MonsterSystem/MoveData")]
public class MoveData : ScriptableObject
{
    [Header("ID")] [SerializeField] public int id;
    [Header("Name")] [SerializeField] public string moveName;

    [Header("Type")] [SerializeField] public MonsterType type = MonsterType.Normal;
    [Header("Category")] [SerializeField] public MoveCategory category = MoveCategory.Physical;

    [Header("Power")] [SerializeField] public int power = 0;
    [Header("Accuracy")] [SerializeField] public int accuracy = 100;
    [Header("PP")] [SerializeField] public int pp = 10;
    [Header("Priority")] [SerializeField] public int priority = 0;
    [Header("Additional Effect Chance (%)")] [SerializeField] [Range(0f, 100f)] public float additionalEffectChance = 0f;
    [Header("Additional Effect Description")] [SerializeField] [TextArea(2, 4)] public string additionalEffectDescription;
}
