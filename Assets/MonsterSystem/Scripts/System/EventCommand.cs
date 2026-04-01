using System;
using UnityEngine;

public enum EventCommandType
{
    ShowMessage,
    SetSwitch,
    SetVariable,
    StartBattle,
    TransferLocation
}

public enum VariableOperation
{
    Set,
    Add,
    Subtract,
    Multiply,
    Divide,
    Modulo
}

[Serializable]
public class EventCommand
{
    [Header("Command Type")]
    [SerializeField] public EventCommandType commandType = EventCommandType.ShowMessage;

    [Header("Message (ShowMessage)")]
    [TextArea(2, 5)]
    [SerializeField] public string message;

    [Header("Switch (SetSwitch)")]
    [SerializeField] public int switchId;
    [SerializeField] public bool switchValue;

    [Header("Variable (SetVariable)")]
    [SerializeField] public int variableId;
    [SerializeField] public VariableOperation variableOperation = VariableOperation.Set;
    [SerializeField] public int variableOperand;

    [Header("Battle (StartBattle)")]
    [SerializeField] public string battleId;

    [Header("Transfer (TransferLocation)")]
    [SerializeField] public string targetSceneName;
    [SerializeField] public Vector3 targetPosition;
}
