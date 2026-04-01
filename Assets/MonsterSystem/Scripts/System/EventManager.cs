using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EventManager : MonoBehaviour
{
    [Header("Database")]
    [SerializeField] private MonsterDatabase database;

    [Header("Player (optional)")]
    [SerializeField] private Transform playerTransform;

    public void PlayDatabaseCommands()
    {
        if (database == null)
        {
            Debug.LogError("EventManager: MonsterDatabase is not assigned.");
            return;
        }

        StartCoroutine(ExecuteCommands(database.eventCommands));
    }

    public void PlayCommands(List<EventCommand> commands)
    {
        StartCoroutine(ExecuteCommands(commands));
    }

    private IEnumerator ExecuteCommands(List<EventCommand> commands)
    {
        if (commands == null)
        {
            yield break;
        }

        for (int i = 0; i < commands.Count; i++)
        {
            EventCommand command = commands[i];
            if (command == null)
            {
                continue;
            }

            switch (command.commandType)
            {
                case EventCommandType.ShowMessage:
                    yield return StartCoroutine(ExecuteShowMessage(command));
                    break;
                case EventCommandType.SetSwitch:
                    ExecuteSetSwitch(command);
                    break;
                case EventCommandType.SetVariable:
                    ExecuteSetVariable(command);
                    break;
                case EventCommandType.StartBattle:
                    yield return StartCoroutine(ExecuteStartBattle(command));
                    break;
                case EventCommandType.TransferLocation:
                    yield return StartCoroutine(ExecuteTransferLocation(command));
                    break;
            }
        }
    }

    private IEnumerator ExecuteShowMessage(EventCommand command)
    {
        string text = string.IsNullOrWhiteSpace(command.message) ? "(Empty Message)" : command.message;
        Debug.Log($"[Event] Message: {text}");

        // Placeholder flow: wait for one frame so this can be replaced by your message UI.
        yield return null;
    }

    private void ExecuteSetSwitch(EventCommand command)
    {
        if (database == null)
        {
            return;
        }

        database.SetSwitch(command.switchId, command.switchValue);
        Debug.Log($"[Event] Switch {command.switchId} = {command.switchValue}");
    }

    private void ExecuteSetVariable(EventCommand command)
    {
        if (database == null)
        {
            return;
        }

        int current = database.GetVariable(command.variableId);
        int operand = command.variableOperand;
        int next = current;

        switch (command.variableOperation)
        {
            case VariableOperation.Set:
                next = operand;
                break;
            case VariableOperation.Add:
                next = current + operand;
                break;
            case VariableOperation.Subtract:
                next = current - operand;
                break;
            case VariableOperation.Multiply:
                next = current * operand;
                break;
            case VariableOperation.Divide:
                next = operand == 0 ? current : current / operand;
                break;
            case VariableOperation.Modulo:
                next = operand == 0 ? current : current % operand;
                break;
        }

        database.SetVariable(command.variableId, next);
        Debug.Log($"[Event] Variable {command.variableId}: {current} -> {next}");
    }

    private IEnumerator ExecuteStartBattle(EventCommand command)
    {
        string battleId = string.IsNullOrWhiteSpace(command.battleId) ? "DefaultBattle" : command.battleId;
        Debug.Log($"[Event] Start Battle: {battleId}");

        // Placeholder flow: replace with your battle scene/system call.
        yield return null;
    }

    private IEnumerator ExecuteTransferLocation(EventCommand command)
    {
        if (!string.IsNullOrWhiteSpace(command.targetSceneName) &&
            SceneManager.GetActiveScene().name != command.targetSceneName)
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(command.targetSceneName);
            while (loadOp != null && !loadOp.isDone)
            {
                yield return null;
            }
        }

        if (playerTransform != null)
        {
            playerTransform.position = command.targetPosition;
        }

        Debug.Log($"[Event] Transfer -> Scene: {command.targetSceneName}, Position: {command.targetPosition}");
    }
}
