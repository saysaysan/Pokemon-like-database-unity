using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TypeChartData", menuName = "MonsterSystem/TypeChartData")]
public class TypeChartData : ScriptableObject
{
    [SerializeField] private List<float> matrix = new List<float>();

    public int TypeCount => Enum.GetValues(typeof(MonsterType)).Length;

    public float GetEffectiveness(MonsterType attacker, MonsterType defender)
    {
        EnsureSize();
        int row = (int)attacker;
        int col = (int)defender;
        int index = row * TypeCount + col;
        return matrix[index];
    }

    public void SetEffectiveness(MonsterType attacker, MonsterType defender, float value)
    {
        EnsureSize();
        int row = (int)attacker;
        int col = (int)defender;
        int index = row * TypeCount + col;
        matrix[index] = value;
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
        int size = TypeCount * TypeCount;
        if (matrix.Count == size)
        {
            return;
        }

        if (matrix.Count < size)
        {
            int addCount = size - matrix.Count;
            for (int i = 0; i < addCount; i++)
            {
                matrix.Add(1f);
            }
        }
        else
        {
            matrix.RemoveRange(size, matrix.Count - size);
        }
    }
}
