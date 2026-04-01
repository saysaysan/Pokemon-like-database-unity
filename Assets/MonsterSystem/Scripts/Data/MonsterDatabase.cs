using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;

[CreateAssetMenu(fileName = "MonsterDatabase", menuName = "MonsterSystem/Database")]
public class MonsterDatabase : ScriptableObject
{
    [Serializable]
    public class GameSwitchEntry
    {
        [SerializeField] public int id;
        [SerializeField] public string name;
        [SerializeField] public bool value;
    }

    [Serializable]
    public class GameVariableEntry
    {
        [SerializeField] public int id;
        [SerializeField] public string name;
        [SerializeField] public int value;
    }

    private static MonsterDatabase instance;

    public static MonsterDatabase Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<MonsterDatabase>("MonsterDatabase");
                if (instance == null)
                {
                    Debug.LogError("MonsterDatabase not found in Resources. Place MonsterDatabase.asset under a Resources folder.");
                }
            }
            return instance;
        }
    }

    [Header("Monsters")]
    [SerializeField] public List<MonsterData> monsters = new List<MonsterData>();

    [Header("Moves")]
    [SerializeField] public List<MoveData> allMoves = new List<MoveData>();

    [Header("Trainers")]
    [SerializeField] public List<TrainerData> trainers = new List<TrainerData>();

    [Header("Items")]
    [SerializeField] public List<ItemData> items = new List<ItemData>();

    [Header("Abilities")]
    [SerializeField] public List<AbilityData> abilities = new List<AbilityData>();

    [Header("Characters")]
    [SerializeField] public List<CharacterData> characters = new List<CharacterData>();

    [Header("Tilesets")]
    [SerializeField] public List<TilesetData> tilesets = new List<TilesetData>();

    [Header("Type Chart")]
    [SerializeField] public TypeChartData typeChart;

    [Header("Type Table")]
    [SerializeField] public TypeTable typeTable;

    [Header("Event Commands")]
    [SerializeField] public List<EventCommand> eventCommands = new List<EventCommand>();

    [Header("Game Switches")]
    [SerializeField] public List<GameSwitchEntry> gameSwitches = new List<GameSwitchEntry>();

    [Header("Game Variables")]
    [SerializeField] public List<GameVariableEntry> gameVariables = new List<GameVariableEntry>();

    public MonsterData GetMonsterByID(int id)
    {
        return monsters.FirstOrDefault(x => x != null && x.id == id);
    }

    public MoveData GetMoveByID(int id)
    {
        return allMoves.FirstOrDefault(x => x != null && x.id == id);
    }

    public ItemData GetItemByID(int id)
    {
        return items.FirstOrDefault(x => x != null && x.id == id);
    }

    public AbilityData GetAbilityByID(int id)
    {
        return abilities.FirstOrDefault(x => x != null && x.id == id);
    }

    public TrainerData GetTrainerByID(int id)
    {
        return trainers.FirstOrDefault(x => x != null && x.id == id);
    }

    public CharacterData GetCharacterByName(string name)
    {
        return characters.FirstOrDefault(x => x != null && x.characterName == name);
    }

    public TilesetData GetTilesetByName(string name)
    {
        return tilesets.FirstOrDefault(x => x != null && x.tilesetName == name);
    }

    public bool GetSwitch(int switchId)
    {
        GameSwitchEntry entry = gameSwitches.FirstOrDefault(x => x != null && x.id == switchId);
        return entry != null && entry.value;
    }

    public void SetSwitch(int switchId, bool value)
    {
        GameSwitchEntry entry = gameSwitches.FirstOrDefault(x => x != null && x.id == switchId);
        if (entry == null)
        {
            entry = new GameSwitchEntry
            {
                id = switchId,
                name = $"Switch {switchId}",
                value = value
            };
            gameSwitches.Add(entry);
        }
        else
        {
            entry.value = value;
        }
    }

    public int GetVariable(int variableId)
    {
        GameVariableEntry entry = gameVariables.FirstOrDefault(x => x != null && x.id == variableId);
        return entry != null ? entry.value : 0;
    }

    public void SetVariable(int variableId, int value)
    {
        GameVariableEntry entry = gameVariables.FirstOrDefault(x => x != null && x.id == variableId);
        if (entry == null)
        {
            entry = new GameVariableEntry
            {
                id = variableId,
                name = $"Variable {variableId}",
                value = value
            };
            gameVariables.Add(entry);
        }
        else
        {
            entry.value = value;
        }
    }
}