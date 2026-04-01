using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TypeChartData))]
public class TypeChartDataEditor : Editor
{
    private static readonly float[] Options = { 0f, 0.5f, 1f, 2f };
    private static readonly string[] OptionLabels = { "0", "0.5", "1", "2" };

    public override void OnInspectorGUI()
    {
        TypeChartData data = (TypeChartData)target;
        MonsterType[] types = (MonsterType[])System.Enum.GetValues(typeof(MonsterType));

        EditorGUILayout.HelpBox("タイプ相性マトリックス。行=攻撃側、列=防御側", MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(90f);
        for (int c = 0; c < types.Length; c++)
        {
            GUILayout.Label(types[c].ToString(), GUILayout.Width(64f));
        }
        EditorGUILayout.EndHorizontal();

        EditorGUI.BeginChangeCheck();
        for (int r = 0; r < types.Length; r++)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(types[r].ToString(), GUILayout.Width(90f));
            for (int c = 0; c < types.Length; c++)
            {
                float current = data.GetEffectiveness(types[r], types[c]);
                int optionIndex = GetClosestOptionIndex(current);
                int newIndex = EditorGUILayout.Popup(optionIndex, OptionLabels, GUILayout.Width(64f));
                data.SetEffectiveness(types[r], types[c], Options[newIndex]);
            }
            EditorGUILayout.EndHorizontal();
        }

        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(data);
        }
    }

    private static int GetClosestOptionIndex(float value)
    {
        int bestIndex = 0;
        float bestDelta = Mathf.Abs(Options[0] - value);
        for (int i = 1; i < Options.Length; i++)
        {
            float delta = Mathf.Abs(Options[i] - value);
            if (delta < bestDelta)
            {
                bestDelta = delta;
                bestIndex = i;
            }
        }
        return bestIndex;
    }
}
