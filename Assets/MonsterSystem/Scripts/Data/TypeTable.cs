using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TypeTable", menuName = "MonsterSystem/TypeTable")]
public class TypeTable : ScriptableObject
{
    [SerializeField] private List<float> values = new List<float>();

    public int TypeCount => Enum.GetValues(typeof(MonsterType)).Length;

    public float Get(MonsterType attacker, MonsterType defender)
    {
        EnsureSize();
        int index = ((int)attacker * TypeCount) + (int)defender;
        return values[index];
    }

    public void Set(MonsterType attacker, MonsterType defender, float value)
    {
        EnsureSize();
        int index = ((int)attacker * TypeCount) + (int)defender;
        values[index] = value;
    }

    private void OnEnable()
    {
        EnsureSize();
    }

    private void OnValidate()
    {
        EnsureSize();
    }

    private void EnsureSize()
    {
        int required = TypeCount * TypeCount;
        if (values.Count < required)
        {
            for (int i = values.Count; i < required; i++)
            {
                values.Add(1f);
            }
        }
        else if (values.Count > required)
        {
            values.RemoveRange(required, values.Count - required);
        }
    }
}
