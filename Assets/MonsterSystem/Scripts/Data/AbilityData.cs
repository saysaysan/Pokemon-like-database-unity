using UnityEngine;

[CreateAssetMenu(fileName = "NewAbility", menuName = "MonsterSystem/AbilityData")]
public class AbilityData : ScriptableObject
{
    [Header("ID")] [SerializeField] public int id;
    [Header("Name")] [SerializeField] public string abilityName;
    [Header("Effect Description")] [SerializeField] [TextArea(2, 4)] public string effectDescription;
}
