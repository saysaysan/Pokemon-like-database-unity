using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewTrainer", menuName = "MonsterSystem/TrainerData")]
public class TrainerData : ScriptableObject
{
    private const int MaxPartySize = 6;

    [Header("ID")] [SerializeField] public int id;
    [Header("Name")] [SerializeField] public string trainerName;
    [Header("Title")] [SerializeField] public string trainerTitle;
    [Header("Portrait")] [SerializeField] public Sprite portrait;
    [Header("Prize Money")] [SerializeField] public int prizeMoney = 100;
    [Header("AI Level")] [SerializeField] public TrainerAILevel aiLevel = TrainerAILevel.Normal;
    [Header("Party (Max 6)")] [SerializeField] public List<MonsterData> partyMonsters = new List<MonsterData>(MaxPartySize);

    private void OnValidate()
    {
        if (partyMonsters == null)
        {
            partyMonsters = new List<MonsterData>(MaxPartySize);
            return;
        }

        if (partyMonsters.Count > MaxPartySize)
        {
            partyMonsters.RemoveRange(MaxPartySize, partyMonsters.Count - MaxPartySize);
        }
    }
}
