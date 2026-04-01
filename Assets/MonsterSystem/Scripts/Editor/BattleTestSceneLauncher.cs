using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BattleTestSceneLauncher
{
    public static void Launch(MonsterDatabase database, MonsterData ally, MonsterData enemy)
    {
        if (database == null || ally == null || enemy == null)
        {
            Debug.LogError("BattleTestSceneLauncher: invalid arguments.");
            return;
        }

        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Play mode中は戦闘テスト起動できません。");
            return;
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject managerObj = new GameObject("BattleManager");
        BattleManager manager = managerObj.AddComponent<BattleManager>();
        manager.ConfigureForTest(database, ally, enemy, 50, 50);

        Selection.activeObject = managerObj;
        EditorApplication.isPlaying = true;
    }
}
