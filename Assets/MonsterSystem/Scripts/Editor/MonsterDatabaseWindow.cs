using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Tilemaps;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

public class MonsterDatabaseWindow : EditorWindow
{
    private enum DatabaseTab
    {
        Monster = 0,
        Move = 1,
        Item = 2,
        Ability = 3,
        Trainer = 4,
        Characters = 5,
        Tilesets = 6,
        TypeChart = 7,
        Events = 8
    }

    private static readonly string[] TabLabels = { "モンスター", "技", "アイテム", "特性", "トレーナー", "Characters", "Tilesets", "Type Chart", "Events" };
    private const string RootFolder = "Assets/GameDatabase";

    private class ListEntry
    {
        public int sourceIndex;
        public int displayId;
        public string displayName;
        public bool hasWarning;
    }

    [Serializable] private class MonsterExportCollection { public List<MonsterExportRow> rows = new List<MonsterExportRow>(); }
    [Serializable] private class MoveExportCollection { public List<MoveExportRow> rows = new List<MoveExportRow>(); }
    [Serializable] private class ItemExportCollection { public List<ItemExportRow> rows = new List<ItemExportRow>(); }
    [Serializable] private class AbilityExportCollection { public List<AbilityExportRow> rows = new List<AbilityExportRow>(); }
    [Serializable] private class TrainerExportCollection { public List<TrainerExportRow> rows = new List<TrainerExportRow>(); }
    [Serializable] private class MonsterExportRow
    {
        public int id;
        public string name;
        public MonsterType type1;
        public MonsterType type2;
        public int hp;
        public int attack;
        public int defense;
        public int spAttack;
        public int spDefense;
        public int speed;
    }
    [Serializable] private class MoveExportRow { public int id; public string name; public MonsterType type; public MoveCategory category; public int power; public int accuracy; public int pp; }
    [Serializable] private class ItemExportRow { public int id; public string name; public ItemType itemType; public int price; public int effectValue; }
    [Serializable] private class AbilityExportRow { public int id; public string name; public string description; }
    [Serializable] private class TrainerExportRow { public int id; public string name; public string title; public int prizeMoney; public TrainerAILevel aiLevel; }

    private MonsterDatabase database;
    private Vector2 leftScrollPos;
    private Vector2 rightScrollPos;
    private DatabaseTab currentTab = DatabaseTab.Monster;

    private readonly Dictionary<DatabaseTab, int> selectedIndices = new Dictionary<DatabaseTab, int>
    {
        { DatabaseTab.Monster, -1 },
        { DatabaseTab.Move, -1 },
        { DatabaseTab.Item, -1 },
        { DatabaseTab.Ability, -1 },
        { DatabaseTab.Trainer, -1 },
        { DatabaseTab.Characters, -1 },
        { DatabaseTab.Tilesets, -1 },
        { DatabaseTab.TypeChart, -1 },
        { DatabaseTab.Events, -1 }
    };

    private readonly Dictionary<DatabaseTab, string> searchQueries = new Dictionary<DatabaseTab, string>
    {
        { DatabaseTab.Monster, string.Empty },
        { DatabaseTab.Move, string.Empty },
        { DatabaseTab.Item, string.Empty },
        { DatabaseTab.Ability, string.Empty },
        { DatabaseTab.Trainer, string.Empty },
        { DatabaseTab.Characters, string.Empty },
        { DatabaseTab.Tilesets, string.Empty },
        { DatabaseTab.TypeChart, string.Empty },
        { DatabaseTab.Events, string.Empty }
    };

    private Editor cachedEditor;
    private UnityEngine.Object cachedTarget;
    private ReorderableList levelUpMovesList;
    private SerializedObject levelUpMovesSerializedObject;
    private ReorderableList eventCommandList;
    private SerializedObject eventSerializedObject;

    [MenuItem("Window/Monster Database")]
    public static void ShowWindow()
    {
        GetWindow<MonsterDatabaseWindow>("Monster DB");
    }

    private void OnGUI()
    {
        if (!TryLoadDatabase())
        {
            EditorGUILayout.HelpBox("MonsterDatabaseアセットが見つかりません。作成してください。", MessageType.Warning);
            return;
        }

        CleanupMissingEntries();
        DrawToolbar();

        EditorGUILayout.BeginHorizontal();
        DrawLeftPanel();
        DrawRightPanel();
        EditorGUILayout.EndHorizontal();
    }

    private void OnDisable()
    {
        ClearCachedEditor();
    }

    private bool TryLoadDatabase()
    {
        if (database != null)
        {
            return true;
        }

        string guid = AssetDatabase.FindAssets("t:MonsterDatabase").FirstOrDefault();
        if (string.IsNullOrEmpty(guid))
        {
            return false;
        }

        string path = AssetDatabase.GUIDToAssetPath(guid);
        database = AssetDatabase.LoadAssetAtPath<MonsterDatabase>(path);
        return database != null;
    }

    private void DrawToolbar()
    {
        int newTab = GUILayout.Toolbar((int)currentTab, TabLabels);
        if (newTab != (int)currentTab)
        {
            currentTab = (DatabaseTab)newTab;
            ClearCachedEditor();
        }
    }

    private void DrawLeftPanel()
    {
        EditorGUILayout.BeginVertical(GUI.skin.box, GUILayout.Width(320), GUILayout.ExpandHeight(true));

        if (currentTab == DatabaseTab.TypeChart)
        {
            EditorGUILayout.HelpBox("タイプ相性表は右側のマトリックスで編集できます。", MessageType.Info);
            if (database.typeTable == null && GUILayout.Button("TypeTableアセットを作成"))
            {
                EnsureFolder(RootFolder);
                TypeTable table = ScriptableObject.CreateInstance<TypeTable>();
                string path = AssetDatabase.GenerateUniqueAssetPath($"{RootFolder}/TypeTable.asset");
                AssetDatabase.CreateAsset(table, path);
                database.typeTable = table;
                EditorUtility.SetDirty(database);
                AssetDatabase.SaveAssets();
            }
            EditorGUILayout.EndVertical();
            return;
        }
        if (currentTab == DatabaseTab.Events)
        {
            EditorGUILayout.HelpBox("イベントコマンドは右側のイベントエディターで編集します。", MessageType.Info);
            EditorGUILayout.EndVertical();
            return;
        }

        DrawSearchBar();

        leftScrollPos = EditorGUILayout.BeginScrollView(leftScrollPos);
        DrawCurrentList();
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(4);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("＋ 新規作成", GUILayout.Height(28)))
        {
            CreateEntryForCurrentTab();
        }

        EditorGUI.BeginDisabledGroup(GetSelectedIndex() < 0);
        if (GUILayout.Button("－ 削除", GUILayout.Height(28)))
        {
            DeleteSelectedEntryForCurrentTab();
        }
        EditorGUI.EndDisabledGroup();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(2);
        if (GUILayout.Button("サンプル10件生成（モンスター＋技）", GUILayout.Height(24)))
        {
            GenerateSampleMonstersAndMoves(10);
        }

        EditorGUILayout.Space(2);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("JSON書き出し", GUILayout.Height(24)))
        {
            ExportCurrentTabToJson();
        }
        if (GUILayout.Button("JSON読み込み", GUILayout.Height(24)))
        {
            ImportCurrentTabFromJson();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("CSV書き出し", GUILayout.Height(24)))
        {
            ExportCurrentTabToCsv();
        }
        if (GUILayout.Button("CSV読み込み", GUILayout.Height(24)))
        {
            ImportCurrentTabFromCsv();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(2);
        if (GUILayout.Button("ID順に並べ替え", GUILayout.Height(24)))
        {
            SortCurrentTabById();
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawSearchBar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        EditorGUILayout.LabelField("名前で検索", GUILayout.Width(70));

        string query = searchQueries[currentTab];
        string newQuery = GUILayout.TextField(query, EditorStyles.toolbarTextField, GUILayout.ExpandWidth(true));
        if (newQuery != query)
        {
            searchQueries[currentTab] = newQuery;
        }

        if (GUILayout.Button("x", EditorStyles.toolbarButton, GUILayout.Width(22)))
        {
            searchQueries[currentTab] = string.Empty;
            GUI.FocusControl(null);
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawCurrentList()
    {
        List<ListEntry> entries = BuildCurrentTabEntries();
        string query = searchQueries[currentTab];
        if (!string.IsNullOrWhiteSpace(query))
        {
            entries = entries
                .Where(e => !string.IsNullOrWhiteSpace(e.displayName) && e.displayName.ToLowerInvariant().Contains(query.ToLowerInvariant()))
                .ToList();
        }

        if (entries.Count == 0)
        {
            EditorGUILayout.LabelField("該当データがありません");
            return;
        }

        int selectedIndex = GetSelectedIndex();
        foreach (ListEntry entry in entries)
        {
            DrawListRow(entry, selectedIndex == entry.sourceIndex);
        }
    }

    private void DrawListRow(ListEntry entry, bool selected)
    {
        Rect rowRect = GUILayoutUtility.GetRect(1f, 22f, GUILayout.ExpandWidth(true));
        if (Event.current.type == EventType.Repaint && selected)
        {
            EditorGUI.DrawRect(rowRect, new Color(0.2f, 0.45f, 0.95f, 0.4f));
        }

        Rect labelRect = new Rect(rowRect.x + 6f, rowRect.y + 2f, rowRect.width - 12f, rowRect.height - 2f);
        string warningMark = entry.hasWarning ? " [!]" : string.Empty;
        GUI.Label(labelRect, $"{entry.displayId:000}  {entry.displayName}{warningMark}");

        if (GUI.Button(rowRect, GUIContent.none, GUIStyle.none))
        {
            SetSelectedIndex(entry.sourceIndex);
        }
    }

    private void DrawRightPanel()
    {
        EditorGUILayout.BeginVertical(GUI.skin.box, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        rightScrollPos = EditorGUILayout.BeginScrollView(rightScrollPos);

        if (currentTab == DatabaseTab.TypeChart)
        {
            DrawTypeChartMatrix();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            return;
        }
        if (currentTab == DatabaseTab.Events)
        {
            DrawEventEditor();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            return;
        }

        UnityEngine.Object selectedAsset = GetSelectedAssetForCurrentTab();
        if (selectedAsset == null)
        {
            EditorGUILayout.LabelField("左側のリストから項目を選択してください。");
        }
        else
        {
            if (cachedEditor == null || cachedTarget != selectedAsset)
            {
                ClearCachedEditor();
                cachedEditor = Editor.CreateEditor(selectedAsset);
                cachedTarget = selectedAsset;
            }

            if (cachedEditor != null)
            {
                cachedEditor.OnInspectorGUI();
            }

            if (selectedAsset is MonsterData monster)
            {
                DrawMonsterLevelUpMovesList(monster);
                DrawBattleTestButton(monster);
            }
            else if (selectedAsset is CharacterData character)
            {
                DrawCharacterDragAndDropTools(character);
                DrawCharacterPreview(character);
            }
            else if (selectedAsset is TilesetData tileset)
            {
                DrawTilesetDragAndDropTools(tileset);
            }

            DrawValidationMessages(selectedAsset);
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private List<ListEntry> BuildCurrentTabEntries()
    {
        var result = new List<ListEntry>();
        switch (currentTab)
        {
            case DatabaseTab.Monster:
                for (int i = 0; i < database.monsters.Count; i++)
                {
                    MonsterData m = database.monsters[i];
                    result.Add(new ListEntry
                    {
                        sourceIndex = i,
                        displayId = m != null ? m.id : i + 1,
                        displayName = m != null ? m.monsterName : "(Missing)",
                        hasWarning = m == null || string.IsNullOrWhiteSpace(m.monsterName) || m.icon == null
                    });
                }
                break;
            case DatabaseTab.Move:
                for (int i = 0; i < database.allMoves.Count; i++)
                {
                    MoveData move = database.allMoves[i];
                    result.Add(new ListEntry
                    {
                        sourceIndex = i,
                        displayId = i + 1,
                        displayName = move != null ? move.moveName : "(Missing)",
                        hasWarning = move == null || string.IsNullOrWhiteSpace(move.moveName)
                    });
                }
                break;
            case DatabaseTab.Item:
                for (int i = 0; i < database.items.Count; i++)
                {
                    ItemData item = database.items[i];
                    result.Add(new ListEntry
                    {
                        sourceIndex = i,
                        displayId = i + 1,
                        displayName = item != null ? item.itemName : "(Missing)",
                        hasWarning = item == null || string.IsNullOrWhiteSpace(item.itemName) || item.icon == null
                    });
                }
                break;
            case DatabaseTab.Ability:
                for (int i = 0; i < database.abilities.Count; i++)
                {
                    AbilityData ability = database.abilities[i];
                    result.Add(new ListEntry
                    {
                        sourceIndex = i,
                        displayId = i + 1,
                        displayName = ability != null ? ability.abilityName : "(Missing)",
                        hasWarning = ability == null || string.IsNullOrWhiteSpace(ability.abilityName)
                    });
                }
                break;
            case DatabaseTab.Trainer:
                for (int i = 0; i < database.trainers.Count; i++)
                {
                    TrainerData trainer = database.trainers[i];
                    result.Add(new ListEntry
                    {
                        sourceIndex = i,
                        displayId = i + 1,
                        displayName = trainer != null ? trainer.trainerName : "(Missing)",
                        hasWarning = trainer == null || string.IsNullOrWhiteSpace(trainer.trainerName) || trainer.portrait == null
                    });
                }
                break;
            case DatabaseTab.Characters:
                for (int i = 0; i < database.characters.Count; i++)
                {
                    CharacterData character = database.characters[i];
                    result.Add(new ListEntry
                    {
                        sourceIndex = i,
                        displayId = i + 1,
                        displayName = character != null ? character.characterName : "(Missing)",
                        hasWarning = character == null || string.IsNullOrWhiteSpace(character.characterName)
                    });
                }
                break;
            case DatabaseTab.Tilesets:
                for (int i = 0; i < database.tilesets.Count; i++)
                {
                    TilesetData tileset = database.tilesets[i];
                    result.Add(new ListEntry
                    {
                        sourceIndex = i,
                        displayId = i + 1,
                        displayName = tileset != null ? tileset.tilesetName : "(Missing)",
                        hasWarning = tileset == null || string.IsNullOrWhiteSpace(tileset.tilesetName)
                    });
                }
                break;
            case DatabaseTab.TypeChart:
                break;
            case DatabaseTab.Events:
                break;
        }

        return result;
    }

    private void CreateEntryForCurrentTab()
    {
        EnsureCurrentTabFolderExists();

        switch (currentTab)
        {
            case DatabaseTab.Monster:
                CreateAndRegisterAsset(
                    ScriptableObject.CreateInstance<MonsterData>(),
                    database.monsters,
                    "Monsters",
                    "Monster",
                    asset =>
                    {
                        asset.id = GetNextMonsterId();
                        asset.monsterName = asset.name;
                    });
                break;
            case DatabaseTab.Move:
                CreateAndRegisterAsset(
                    ScriptableObject.CreateInstance<MoveData>(),
                    database.allMoves,
                    "Moves",
                    "Move",
                    asset =>
                    {
                        asset.id = GetNextMoveId();
                        asset.moveName = asset.name;
                    });
                break;
            case DatabaseTab.Item:
                CreateAndRegisterAsset(
                    ScriptableObject.CreateInstance<ItemData>(),
                    database.items,
                    "Items",
                    "Item",
                    asset => asset.itemName = asset.name);
                break;
            case DatabaseTab.Ability:
                CreateAndRegisterAsset(
                    ScriptableObject.CreateInstance<AbilityData>(),
                    database.abilities,
                    "Abilities",
                    "Ability",
                    asset => asset.abilityName = asset.name);
                break;
            case DatabaseTab.Trainer:
                CreateAndRegisterAsset(
                    ScriptableObject.CreateInstance<TrainerData>(),
                    database.trainers,
                    "Trainers",
                    "Trainer",
                    asset => asset.trainerName = asset.name);
                break;
            case DatabaseTab.Characters:
                CreateAndRegisterAsset(
                    ScriptableObject.CreateInstance<CharacterData>(),
                    database.characters,
                    "Characters",
                    "Character",
                    asset => asset.characterName = asset.name);
                break;
            case DatabaseTab.Tilesets:
                CreateAndRegisterAsset(
                    ScriptableObject.CreateInstance<TilesetData>(),
                    database.tilesets,
                    "Tilesets",
                    "Tileset",
                    asset => asset.tilesetName = asset.name);
                break;
            case DatabaseTab.Events:
                AddEventCommand(EventCommandType.ShowMessage);
                break;
        }
    }

    private void DeleteSelectedEntryForCurrentTab()
    {
        int index = GetSelectedIndex();
        if (index < 0)
        {
            return;
        }

        switch (currentTab)
        {
            case DatabaseTab.Monster:
                DeleteAssetFromList(database.monsters, index, "Delete Monster");
                break;
            case DatabaseTab.Move:
                DeleteAssetFromList(database.allMoves, index, "Delete Move");
                break;
            case DatabaseTab.Item:
                DeleteAssetFromList(database.items, index, "Delete Item");
                break;
            case DatabaseTab.Ability:
                DeleteAssetFromList(database.abilities, index, "Delete Ability");
                break;
            case DatabaseTab.Trainer:
                DeleteAssetFromList(database.trainers, index, "Delete Trainer");
                break;
            case DatabaseTab.Characters:
                DeleteAssetFromList(database.characters, index, "Delete Character");
                break;
            case DatabaseTab.Tilesets:
                DeleteAssetFromList(database.tilesets, index, "Delete Tileset");
                break;
            case DatabaseTab.Events:
                if (index >= 0 && index < database.eventCommands.Count)
                {
                    Undo.RecordObject(database, "Delete Event Command");
                    database.eventCommands.RemoveAt(index);
                    EditorUtility.SetDirty(database);
                    AssetDatabase.SaveAssets();
                }
                break;
        }

        SetSelectedIndex(-1);
    }

    private void CreateAndRegisterAsset<T>(T asset, List<T> targetList, string folder, string prefix, System.Action<T> afterCreate)
        where T : ScriptableObject
    {
        string folderPath = $"{RootFolder}/{folder}";
        EnsureFolder(folderPath);

        string assetName = GenerateNewName(prefix, targetList.Count + 1);
        string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{assetName}.asset");

        asset.name = assetName;
        afterCreate?.Invoke(asset);

        AssetDatabase.CreateAsset(asset, assetPath);

        Undo.RecordObject(database, $"Add {typeof(T).Name}");
        targetList.Add(asset);
        EditorUtility.SetDirty(database);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        SetSelectedIndex(targetList.Count - 1);
    }

    private void DeleteAssetFromList<T>(List<T> targetList, int index, string undoName) where T : ScriptableObject
    {
        if (index < 0 || index >= targetList.Count)
        {
            return;
        }

        T asset = targetList[index];

        Undo.RecordObject(database, undoName);
        targetList.RemoveAt(index);
        EditorUtility.SetDirty(database);

        if (asset != null)
        {
            string assetPath = AssetDatabase.GetAssetPath(asset);
            if (!string.IsNullOrEmpty(assetPath))
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private void EnsureCurrentTabFolderExists()
    {
        EnsureFolder(RootFolder);
        switch (currentTab)
        {
            case DatabaseTab.Monster:
                EnsureFolder($"{RootFolder}/Monsters");
                break;
            case DatabaseTab.Move:
                EnsureFolder($"{RootFolder}/Moves");
                break;
            case DatabaseTab.Item:
                EnsureFolder($"{RootFolder}/Items");
                break;
            case DatabaseTab.Ability:
                EnsureFolder($"{RootFolder}/Abilities");
                break;
            case DatabaseTab.Trainer:
                EnsureFolder($"{RootFolder}/Trainers");
                break;
            case DatabaseTab.Characters:
                EnsureFolder($"{RootFolder}/Characters");
                break;
            case DatabaseTab.Tilesets:
                EnsureFolder($"{RootFolder}/Tilesets");
                break;
        }
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parent = folderPath.Substring(0, folderPath.LastIndexOf('/'));
        string name = folderPath.Substring(folderPath.LastIndexOf('/') + 1);

        if (!AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, name);
    }

    private static string GenerateNewName(string prefix, int index)
    {
        return $"New_{prefix}_{index:000}";
    }

    private int GetNextMonsterId()
    {
        HashSet<int> usedIds = new HashSet<int>(database.monsters.Where(m => m != null).Select(m => m.id));
        int candidate = 1;
        while (usedIds.Contains(candidate))
        {
            candidate++;
        }
        return candidate;
    }

    private int GetNextMoveId()
    {
        HashSet<int> usedIds = new HashSet<int>(database.allMoves.Where(m => m != null).Select(m => m.id));
        int candidate = 1;
        while (usedIds.Contains(candidate))
        {
            candidate++;
        }
        return candidate;
    }

    private void SortCurrentTabById()
    {
        switch (currentTab)
        {
            case DatabaseTab.Monster:
                database.monsters = database.monsters
                    .Where(x => x != null)
                    .OrderBy(x => x.id)
                    .ToList();
                break;
            case DatabaseTab.Move:
                database.allMoves = database.allMoves
                    .Where(x => x != null)
                    .OrderBy(x => x.id)
                    .ToList();
                break;
            case DatabaseTab.Item:
                database.items = database.items
                    .Where(x => x != null)
                    .OrderBy(x => x.id)
                    .ToList();
                break;
            case DatabaseTab.Ability:
                database.abilities = database.abilities
                    .Where(x => x != null)
                    .OrderBy(x => x.id)
                    .ToList();
                break;
            case DatabaseTab.Trainer:
                database.trainers = database.trainers
                    .Where(x => x != null)
                    .OrderBy(x => x.id)
                    .ToList();
                break;
            case DatabaseTab.Characters:
                database.characters = database.characters
                    .Where(x => x != null)
                    .OrderBy(x => x.characterName)
                    .ToList();
                break;
            case DatabaseTab.Tilesets:
                database.tilesets = database.tilesets
                    .Where(x => x != null)
                    .OrderBy(x => x.tilesetName)
                    .ToList();
                break;
        }

        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssets();
    }

    private void DrawValidationMessages(UnityEngine.Object selectedAsset)
    {
        if (selectedAsset is MonsterData monster)
        {
            DrawWarningIf(string.IsNullOrWhiteSpace(monster.monsterName), "モンスター名が未設定です。");
            DrawWarningIf(monster.icon == null, "モンスターのアイコンが未設定です。");
        }
        else if (selectedAsset is MoveData move)
        {
            DrawWarningIf(string.IsNullOrWhiteSpace(move.moveName), "技名が未設定です。");
        }
        else if (selectedAsset is ItemData item)
        {
            DrawWarningIf(string.IsNullOrWhiteSpace(item.itemName), "アイテム名が未設定です。");
            DrawWarningIf(item.icon == null, "アイテムのアイコンが未設定です。");
        }
        else if (selectedAsset is AbilityData ability)
        {
            DrawWarningIf(string.IsNullOrWhiteSpace(ability.abilityName), "特性名が未設定です。");
        }
        else if (selectedAsset is TrainerData trainer)
        {
            DrawWarningIf(string.IsNullOrWhiteSpace(trainer.trainerName), "トレーナー名が未設定です。");
            DrawWarningIf(trainer.portrait == null, "トレーナー立ち絵が未設定です。");
        }
        else if (selectedAsset is CharacterData character)
        {
            DrawWarningIf(string.IsNullOrWhiteSpace(character.characterName), "キャラクター名が未設定です。");
            DrawWarningIf(GetAllCharacterFrames(character).Count == 0, "歩行スプライトが未設定です。");
        }
        else if (selectedAsset is TilesetData tileset)
        {
            DrawWarningIf(string.IsNullOrWhiteSpace(tileset.tilesetName), "タイルセット名が未設定です。");
            DrawWarningIf(tileset.tiles.Count == 0, "タイルセットにTileBaseが登録されていません。");
        }
    }

    private static void DrawWarningIf(bool condition, string message)
    {
        if (condition)
        {
            EditorGUILayout.HelpBox(message, MessageType.Warning);
        }
    }

    private void CleanupMissingEntries()
    {
        bool changed = false;
        changed |= RemoveMissing(database.monsters);
        changed |= RemoveMissing(database.allMoves);
        changed |= RemoveMissing(database.items);
        changed |= RemoveMissing(database.abilities);
        changed |= RemoveMissing(database.trainers);
        changed |= RemoveMissing(database.characters);
        changed |= RemoveMissing(database.tilesets);

        if (!changed)
        {
            return;
        }

        ClampSelection();
        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssets();
    }

    private static bool RemoveMissing<T>(List<T> list) where T : UnityEngine.Object
    {
        int countBefore = list.Count;
        list.RemoveAll(x => x == null);
        return countBefore != list.Count;
    }

    private void ClampSelection()
    {
        selectedIndices[DatabaseTab.Monster] = ClampIndex(selectedIndices[DatabaseTab.Monster], database.monsters.Count);
        selectedIndices[DatabaseTab.Move] = ClampIndex(selectedIndices[DatabaseTab.Move], database.allMoves.Count);
        selectedIndices[DatabaseTab.Item] = ClampIndex(selectedIndices[DatabaseTab.Item], database.items.Count);
        selectedIndices[DatabaseTab.Ability] = ClampIndex(selectedIndices[DatabaseTab.Ability], database.abilities.Count);
        selectedIndices[DatabaseTab.Trainer] = ClampIndex(selectedIndices[DatabaseTab.Trainer], database.trainers.Count);
        selectedIndices[DatabaseTab.Characters] = ClampIndex(selectedIndices[DatabaseTab.Characters], database.characters.Count);
        selectedIndices[DatabaseTab.Tilesets] = ClampIndex(selectedIndices[DatabaseTab.Tilesets], database.tilesets.Count);
    }

    private static int ClampIndex(int index, int count)
    {
        if (count == 0)
        {
            return -1;
        }

        if (index < 0)
        {
            return -1;
        }

        return index >= count ? count - 1 : index;
    }

    private int GetSelectedIndex()
    {
        return selectedIndices[currentTab];
    }

    private void SetSelectedIndex(int index)
    {
        selectedIndices[currentTab] = index;
        ClearCachedEditor();
    }

    private UnityEngine.Object GetSelectedAssetForCurrentTab()
    {
        int index = GetSelectedIndex();
        if (index < 0)
        {
            return null;
        }

        switch (currentTab)
        {
            case DatabaseTab.Monster:
                return index < database.monsters.Count ? database.monsters[index] : null;
            case DatabaseTab.Move:
                return index < database.allMoves.Count ? database.allMoves[index] : null;
            case DatabaseTab.Item:
                return index < database.items.Count ? database.items[index] : null;
            case DatabaseTab.Ability:
                return index < database.abilities.Count ? database.abilities[index] : null;
            case DatabaseTab.Trainer:
                return index < database.trainers.Count ? database.trainers[index] : null;
            case DatabaseTab.Characters:
                return index < database.characters.Count ? database.characters[index] : null;
            case DatabaseTab.Tilesets:
                return index < database.tilesets.Count ? database.tilesets[index] : null;
            default:
                return null;
        }
    }

    private void ClearCachedEditor()
    {
        if (cachedEditor != null)
        {
            DestroyImmediate(cachedEditor);
            cachedEditor = null;
        }

        cachedTarget = null;
        levelUpMovesList = null;
        levelUpMovesSerializedObject = null;
        eventCommandList = null;
        eventSerializedObject = null;
    }

    private void DrawMonsterLevelUpMovesList(MonsterData monster)
    {
        if (monster == null)
        {
            return;
        }

        if (levelUpMovesSerializedObject == null || levelUpMovesSerializedObject.targetObject != monster)
        {
            levelUpMovesSerializedObject = new SerializedObject(monster);
            SerializedProperty listProperty = levelUpMovesSerializedObject.FindProperty("levelUpMoves");

            levelUpMovesList = new ReorderableList(levelUpMovesSerializedObject, listProperty, true, true, true, true);
            levelUpMovesList.drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Level Up Moves (Reorderable)");
            levelUpMovesList.elementHeight = EditorGUIUtility.singleLineHeight + 6f;
            levelUpMovesList.drawElementCallback = (rect, index, isActive, isFocused) =>
            {
                SerializedProperty element = listProperty.GetArrayElementAtIndex(index);
                SerializedProperty levelProp = element.FindPropertyRelative("level");
                SerializedProperty moveProp = element.FindPropertyRelative("move");

                float levelWidth = 70f;
                Rect levelRect = new Rect(rect.x, rect.y + 2f, levelWidth, EditorGUIUtility.singleLineHeight);
                Rect moveRect = new Rect(rect.x + levelWidth + 8f, rect.y + 2f, rect.width - levelWidth - 8f, EditorGUIUtility.singleLineHeight);

                EditorGUI.PropertyField(levelRect, levelProp, GUIContent.none);
                EditorGUI.PropertyField(moveRect, moveProp, GUIContent.none);
            };
        }

        levelUpMovesSerializedObject.Update();
        EditorGUILayout.Space(6f);
        levelUpMovesList.DoLayoutList();
        levelUpMovesSerializedObject.ApplyModifiedProperties();
    }

    private void DrawBattleTestButton(MonsterData monster)
    {
        if (monster == null)
        {
            return;
        }

        EditorGUILayout.Space(8f);
        if (GUILayout.Button("戦闘テスト", GUILayout.Height(28)))
        {
            MonsterData enemy = database.monsters.FirstOrDefault(x => x != null && x != monster) ?? monster;
            BattleTestSceneLauncher.Launch(database, monster, enemy);
        }
    }

    private void DrawCharacterDragAndDropTools(CharacterData character)
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("歩行スプライト登録 (Drag & Drop)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Spriteを各方向の枠へドラッグしてください。複数枚ドロップでアニメーションフレームを一括登録できます。", MessageType.Info);

        DrawSpriteDropArea("Down Frames", character.downFrames);
        DrawSpriteDropArea("Left Frames", character.leftFrames);
        DrawSpriteDropArea("Right Frames", character.rightFrames);
        DrawSpriteDropArea("Up Frames", character.upFrames);
    }

    private void DrawTilesetDragAndDropTools(TilesetData tileset)
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Tile登録 (Drag & Drop)", EditorStyles.boldLabel);
        Rect dropRect = GUILayoutUtility.GetRect(0f, 52f, GUILayout.ExpandWidth(true));
        GUI.Box(dropRect, "TileBaseアセットをここにドラッグして追加");
        HandleTileDrop(dropRect, tileset);
    }

    private void DrawCharacterPreview(CharacterData character)
    {
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("歩行アニメーション プレビュー", EditorStyles.boldLabel);

        List<Sprite> previewFrames = character.downFrames.Count > 0 ? character.downFrames : GetAllCharacterFrames(character);
        if (previewFrames.Count == 0)
        {
            EditorGUILayout.HelpBox("プレビュー可能なスプライトがありません。", MessageType.None);
            return;
        }

        float fps = Mathf.Clamp(character.moveSpeed * 2f, 2f, 12f);
        int frame = Mathf.FloorToInt((float)EditorApplication.timeSinceStartup * fps) % previewFrames.Count;
        Sprite sprite = previewFrames[frame];
        if (sprite == null || sprite.texture == null)
        {
            EditorGUILayout.HelpBox("スプライト参照が無効です。", MessageType.Warning);
            return;
        }

        Rect rect = GUILayoutUtility.GetRect(128f, 128f, GUILayout.ExpandWidth(false));
        GUI.Box(rect, GUIContent.none);
        Rect uv = new Rect(
            sprite.rect.x / sprite.texture.width,
            sprite.rect.y / sprite.texture.height,
            sprite.rect.width / sprite.texture.width,
            sprite.rect.height / sprite.texture.height);
        GUI.DrawTextureWithTexCoords(rect, sprite.texture, uv, true);

        // Keep preview animating while the window is visible.
        Repaint();
    }

    private void DrawSpriteDropArea(string label, List<Sprite> targetList)
    {
        Rect dropRect = GUILayoutUtility.GetRect(0f, 40f, GUILayout.ExpandWidth(true));
        GUI.Box(dropRect, $"{label} ({targetList.Count})");
        HandleSpriteDrop(dropRect, targetList);
    }

    private void HandleSpriteDrop(Rect dropRect, List<Sprite> targetList)
    {
        Event evt = Event.current;
        if (!dropRect.Contains(evt.mousePosition))
        {
            return;
        }

        if (evt.type == EventType.DragUpdated)
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            evt.Use();
        }
        else if (evt.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            bool changed = false;
            foreach (UnityEngine.Object obj in DragAndDrop.objectReferences)
            {
                if (obj is Sprite sprite)
                {
                    targetList.Add(sprite);
                    changed = true;
                }
            }

            if (changed && cachedTarget != null)
            {
                EditorUtility.SetDirty(cachedTarget);
                AssetDatabase.SaveAssets();
            }
            evt.Use();
        }
    }

    private void HandleTileDrop(Rect dropRect, TilesetData tileset)
    {
        Event evt = Event.current;
        if (!dropRect.Contains(evt.mousePosition))
        {
            return;
        }

        if (evt.type == EventType.DragUpdated)
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            evt.Use();
        }
        else if (evt.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            bool changed = false;
            foreach (UnityEngine.Object obj in DragAndDrop.objectReferences)
            {
                if (obj is TileBase tile && !tileset.tiles.Contains(tile))
                {
                    tileset.tiles.Add(tile);
                    if (!tileset.passabilityTable.Any(x => x != null && x.tile == tile))
                    {
                        tileset.passabilityTable.Add(new TilesetData.TilePassability { tile = tile, passable = true });
                    }
                    changed = true;
                }
            }

            if (changed)
            {
                EditorUtility.SetDirty(tileset);
                AssetDatabase.SaveAssets();
            }
            evt.Use();
        }
    }

    private static List<Sprite> GetAllCharacterFrames(CharacterData character)
    {
        var list = new List<Sprite>();
        if (character == null)
        {
            return list;
        }

        list.AddRange(character.downFrames.Where(x => x != null));
        list.AddRange(character.leftFrames.Where(x => x != null));
        list.AddRange(character.rightFrames.Where(x => x != null));
        list.AddRange(character.upFrames.Where(x => x != null));
        return list;
    }

    private void DrawEventEditor()
    {
        if (eventSerializedObject == null || eventSerializedObject.targetObject != database)
        {
            eventSerializedObject = new SerializedObject(database);
            SerializedProperty commandsProperty = eventSerializedObject.FindProperty("eventCommands");
            eventCommandList = new ReorderableList(eventSerializedObject, commandsProperty, true, true, false, true);
            eventCommandList.drawHeaderCallback = rect => EditorGUI.LabelField(rect, "イベントコマンド");
            eventCommandList.elementHeightCallback = index =>
            {
                SerializedProperty element = commandsProperty.GetArrayElementAtIndex(index);
                return EditorGUI.GetPropertyHeight(element, true) + 6f;
            };
            eventCommandList.drawElementCallback = (rect, index, isActive, isFocused) =>
            {
                SerializedProperty element = commandsProperty.GetArrayElementAtIndex(index);
                rect.y += 2f;
                rect.height = EditorGUI.GetPropertyHeight(element, true);
                EditorGUI.PropertyField(rect, element, new GUIContent($"#{index:000}"), true);
            };
        }

        eventSerializedObject.Update();
        eventCommandList.DoLayoutList();

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("コマンド追加", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("文章表示"))
        {
            AddEventCommand(EventCommandType.ShowMessage);
        }
        if (GUILayout.Button("スイッチ操作"))
        {
            AddEventCommand(EventCommandType.SetSwitch);
        }
        if (GUILayout.Button("変数操作"))
        {
            AddEventCommand(EventCommandType.SetVariable);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("バトル開始"))
        {
            AddEventCommand(EventCommandType.StartBattle);
        }
        if (GUILayout.Button("場所移動"))
        {
            AddEventCommand(EventCommandType.TransferLocation);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("共有スイッチ", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(eventSerializedObject.FindProperty("gameSwitches"), true);
        if (GUILayout.Button("＋ スイッチ追加"))
        {
            Undo.RecordObject(database, "Add Game Switch");
            int nextId = database.gameSwitches.Count > 0 ? database.gameSwitches.Max(x => x.id) + 1 : 1;
            database.gameSwitches.Add(new MonsterDatabase.GameSwitchEntry
            {
                id = nextId,
                name = $"Switch {nextId}",
                value = false
            });
            EditorUtility.SetDirty(database);
        }

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("共有変数", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(eventSerializedObject.FindProperty("gameVariables"), true);
        if (GUILayout.Button("＋ 変数追加"))
        {
            Undo.RecordObject(database, "Add Game Variable");
            int nextId = database.gameVariables.Count > 0 ? database.gameVariables.Max(x => x.id) + 1 : 1;
            database.gameVariables.Add(new MonsterDatabase.GameVariableEntry
            {
                id = nextId,
                name = $"Variable {nextId}",
                value = 0
            });
            EditorUtility.SetDirty(database);
        }

        eventSerializedObject.ApplyModifiedProperties();
        EditorUtility.SetDirty(database);
    }

    private void AddEventCommand(EventCommandType type)
    {
        Undo.RecordObject(database, "Add Event Command");
        database.eventCommands.Add(new EventCommand
        {
            commandType = type
        });
        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssets();
    }

    private void DrawTypeChartMatrix()
    {
        if (database.typeTable == null)
        {
            EditorGUILayout.HelpBox("TypeTable が未設定です。左側から作成してください。", MessageType.Warning);
            return;
        }

        MonsterType[] types = (MonsterType[])Enum.GetValues(typeof(MonsterType));
        float headerWidth = 90f;
        float cellWidth = 52f;
        float cellHeight = 22f;

        EditorGUILayout.LabelField("Type Chart (行: 攻撃 / 列: 防御)", EditorStyles.boldLabel);
        GUILayout.Space(4f);

        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(headerWidth);
        for (int c = 0; c < types.Length; c++)
        {
            GUILayout.Label(GetShortTypeName(types[c]), GUILayout.Width(cellWidth));
        }
        EditorGUILayout.EndHorizontal();

        for (int r = 0; r < types.Length; r++)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(GetShortTypeName(types[r]), GUILayout.Width(headerWidth));
            for (int c = 0; c < types.Length; c++)
            {
                MonsterType atk = types[r];
                MonsterType def = types[c];
                float value = database.typeTable.Get(atk, def);
                if (GUILayout.Button(value.ToString("0.##"), GUILayout.Width(cellWidth), GUILayout.Height(cellHeight)))
                {
                    database.typeTable.Set(atk, def, CycleMultiplier(value));
                    EditorUtility.SetDirty(database.typeTable);
                }
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private static float CycleMultiplier(float current)
    {
        if (Mathf.Approximately(current, 1f)) return 2f;
        if (Mathf.Approximately(current, 2f)) return 0.5f;
        if (Mathf.Approximately(current, 0.5f)) return 0f;
        return 1f;
    }

    private static string GetShortTypeName(MonsterType type)
    {
        switch (type)
        {
            case MonsterType.Normal: return "ノーマル";
            case MonsterType.Fire: return "ほのお";
            case MonsterType.Water: return "みず";
            case MonsterType.Grass: return "くさ";
            case MonsterType.Electric: return "でんき";
            case MonsterType.Ice: return "こおり";
            case MonsterType.Fighting: return "かくとう";
            case MonsterType.Poison: return "どく";
            case MonsterType.Ground: return "じめん";
            case MonsterType.Flying: return "ひこう";
            case MonsterType.Psychic: return "エスパー";
            case MonsterType.Bug: return "むし";
            case MonsterType.Rock: return "いわ";
            case MonsterType.Ghost: return "ゴースト";
            case MonsterType.Dragon: return "ドラゴン";
            case MonsterType.Steel: return "はがね";
            case MonsterType.Fairy: return "フェアリー";
            case MonsterType.None: return "None";
            default: return type.ToString();
        }
    }

    private void GenerateSampleMonstersAndMoves(int count)
    {
        EnsureFolder(RootFolder);
        EnsureFolder($"{RootFolder}/Monsters");
        EnsureFolder($"{RootFolder}/Moves");

        Undo.RecordObject(database, "Generate Sample Data");

        for (int i = 0; i < count; i++)
        {
            MoveData move = ScriptableObject.CreateInstance<MoveData>();
            move.id = GetNextMoveId();
            move.name = $"New_Move_{move.id:000}";
            move.moveName = $"Sample Move {move.id:000}";
            move.type = (i % 2 == 0) ? MonsterType.Fire : MonsterType.Water;
            move.category = (i % 3 == 0) ? MoveCategory.Special : MoveCategory.Physical;
            move.power = 40 + (i * 5);
            move.accuracy = 95;
            move.pp = 20;

            string movePath = AssetDatabase.GenerateUniqueAssetPath($"{RootFolder}/Moves/{move.name}.asset");
            AssetDatabase.CreateAsset(move, movePath);
            database.allMoves.Add(move);

            MonsterData monster = ScriptableObject.CreateInstance<MonsterData>();
            monster.id = GetNextMonsterId();
            monster.name = $"New_Monster_{monster.id:000}";
            monster.monsterName = $"Sample Monster {monster.id:000}";
            monster.type1 = (i % 3 == 0) ? MonsterType.Fire : (i % 3 == 1 ? MonsterType.Water : MonsterType.Grass);
            monster.type2 = MonsterType.None;
            monster.baseStats.hp = 45 + i;
            monster.baseStats.attack = 49 + i;
            monster.baseStats.defense = 49 + i;
            monster.baseStats.spAttack = 65 + i;
            monster.baseStats.spDefense = 65 + i;
            monster.baseStats.speed = 45 + i;
            monster.learnableMoves = new List<MoveData> { move };

            string monsterPath = AssetDatabase.GenerateUniqueAssetPath($"{RootFolder}/Monsters/{monster.name}.asset");
            AssetDatabase.CreateAsset(monster, monsterPath);
            database.monsters.Add(monster);
        }

        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private void ExportCurrentTabToJson()
    {
        string path = EditorUtility.SaveFilePanel("JSON書き出し", Application.dataPath, $"export_{currentTab}", "json");
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        string json = BuildJsonForCurrentTab();
        File.WriteAllText(path, json, Encoding.UTF8);
        AssetDatabase.Refresh();
    }

    private void ImportCurrentTabFromJson()
    {
        string path = EditorUtility.OpenFilePanel("JSON読み込み", Application.dataPath, "json");
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return;
        }

        string json = File.ReadAllText(path, Encoding.UTF8);
        ImportJsonForCurrentTab(json);
    }

    private void ExportCurrentTabToCsv()
    {
        string path = EditorUtility.SaveFilePanel("CSV書き出し", Application.dataPath, $"export_{currentTab}", "csv");
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        string csv = BuildCsvForCurrentTab();
        File.WriteAllText(path, csv, Encoding.UTF8);
        AssetDatabase.Refresh();
    }

    private void ImportCurrentTabFromCsv()
    {
        string path = EditorUtility.OpenFilePanel("CSV読み込み", Application.dataPath, "csv");
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return;
        }

        string csv = File.ReadAllText(path, Encoding.UTF8);
        ImportCsvForCurrentTab(csv);
    }

    private string BuildJsonForCurrentTab()
    {
        switch (currentTab)
        {
            case DatabaseTab.Monster:
                var monsters = new MonsterExportCollection();
                monsters.rows = database.monsters.Where(m => m != null).Select(m => new MonsterExportRow
                {
                    id = m.id,
                    name = m.monsterName,
                    type1 = m.type1,
                    type2 = m.type2,
                    hp = m.baseStats.hp,
                    attack = m.baseStats.attack,
                    defense = m.baseStats.defense,
                    spAttack = m.baseStats.spAttack,
                    spDefense = m.baseStats.spDefense,
                    speed = m.baseStats.speed
                }).ToList();
                return JsonUtility.ToJson(monsters, true);
            case DatabaseTab.Move:
                var moves = new MoveExportCollection();
                moves.rows = database.allMoves.Where(m => m != null).Select(m => new MoveExportRow { id = m.id, name = m.moveName, type = m.type, category = m.category, power = m.power, accuracy = m.accuracy, pp = m.pp }).ToList();
                return JsonUtility.ToJson(moves, true);
            case DatabaseTab.Item:
                var items = new ItemExportCollection();
                items.rows = database.items.Where(i => i != null).Select(i => new ItemExportRow { id = i.id, name = i.itemName, itemType = i.itemType, price = i.price, effectValue = i.effectValue }).ToList();
                return JsonUtility.ToJson(items, true);
            case DatabaseTab.Ability:
                var abilities = new AbilityExportCollection();
                abilities.rows = database.abilities.Where(a => a != null).Select(a => new AbilityExportRow { id = a.id, name = a.abilityName, description = a.effectDescription }).ToList();
                return JsonUtility.ToJson(abilities, true);
            case DatabaseTab.Trainer:
                var trainers = new TrainerExportCollection();
                trainers.rows = database.trainers.Where(t => t != null).Select(t => new TrainerExportRow { id = t.id, name = t.trainerName, title = t.trainerTitle, prizeMoney = t.prizeMoney, aiLevel = t.aiLevel }).ToList();
                return JsonUtility.ToJson(trainers, true);
            default:
                return "{}";
        }
    }

    private string BuildCsvForCurrentTab()
    {
        var sb = new StringBuilder();
        switch (currentTab)
        {
            case DatabaseTab.Monster:
                sb.AppendLine("id,name,type1,type2,hp,attack,defense,spAttack,spDefense,speed");
                foreach (MonsterData m in database.monsters.Where(x => x != null))
                    sb.AppendLine($"{m.id},{EscapeCsv(m.monsterName)},{m.type1},{m.type2},{m.baseStats.hp},{m.baseStats.attack},{m.baseStats.defense},{m.baseStats.spAttack},{m.baseStats.spDefense},{m.baseStats.speed}");
                break;
            case DatabaseTab.Move:
                sb.AppendLine("id,name,type,category,power,accuracy,pp");
                foreach (MoveData m in database.allMoves.Where(x => x != null))
                    sb.AppendLine($"{m.id},{EscapeCsv(m.moveName)},{m.type},{m.category},{m.power},{m.accuracy},{m.pp}");
                break;
            case DatabaseTab.Item:
                sb.AppendLine("id,name,itemType,price,effectValue");
                foreach (ItemData i in database.items.Where(x => x != null))
                    sb.AppendLine($"{i.id},{EscapeCsv(i.itemName)},{i.itemType},{i.price},{i.effectValue}");
                break;
            case DatabaseTab.Ability:
                sb.AppendLine("id,name,description");
                foreach (AbilityData a in database.abilities.Where(x => x != null))
                    sb.AppendLine($"{a.id},{EscapeCsv(a.abilityName)},{EscapeCsv(a.effectDescription)}");
                break;
            case DatabaseTab.Trainer:
                sb.AppendLine("id,name,title,prizeMoney,aiLevel");
                foreach (TrainerData t in database.trainers.Where(x => x != null))
                    sb.AppendLine($"{t.id},{EscapeCsv(t.trainerName)},{EscapeCsv(t.trainerTitle)},{t.prizeMoney},{t.aiLevel}");
                break;
        }
        return sb.ToString();
    }

    private void ImportJsonForCurrentTab(string json)
    {
        switch (currentTab)
        {
            case DatabaseTab.Monster:
                var monsters = JsonUtility.FromJson<MonsterExportCollection>(json);
                if (monsters != null) ImportMonsterRows(monsters.rows);
                break;
            case DatabaseTab.Move:
                var moves = JsonUtility.FromJson<MoveExportCollection>(json);
                if (moves != null) ImportMoveRows(moves.rows);
                break;
            case DatabaseTab.Item:
                var items = JsonUtility.FromJson<ItemExportCollection>(json);
                if (items != null) ImportItemRows(items.rows);
                break;
            case DatabaseTab.Ability:
                var abilities = JsonUtility.FromJson<AbilityExportCollection>(json);
                if (abilities != null) ImportAbilityRows(abilities.rows);
                break;
            case DatabaseTab.Trainer:
                var trainers = JsonUtility.FromJson<TrainerExportCollection>(json);
                if (trainers != null) ImportTrainerRows(trainers.rows);
                break;
        }
    }

    private void ImportCsvForCurrentTab(string csv)
    {
        string[] lines = csv.Replace("\r\n", "\n").Split('\n');
        if (lines.Length <= 1)
        {
            return;
        }

        switch (currentTab)
        {
            case DatabaseTab.Monster:
                var mRows = new List<MonsterExportRow>();
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    List<string> c = SplitCsvLine(lines[i]);
                    if (c.Count < 10) continue;
                    mRows.Add(new MonsterExportRow
                    {
                        id = ParseInt(c[0]),
                        name = c[1],
                        type1 = ParseEnum<MonsterType>(c[2], MonsterType.Normal),
                        type2 = ParseEnum<MonsterType>(c[3], MonsterType.None),
                        hp = ParseInt(c[4]),
                        attack = ParseInt(c[5]),
                        defense = ParseInt(c[6]),
                        spAttack = ParseInt(c[7]),
                        spDefense = ParseInt(c[8]),
                        speed = ParseInt(c[9])
                    });
                }
                ImportMonsterRows(mRows);
                break;
            case DatabaseTab.Move:
                var mvRows = new List<MoveExportRow>();
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    List<string> c = SplitCsvLine(lines[i]);
                    if (c.Count < 7) continue;
                    mvRows.Add(new MoveExportRow { id = ParseInt(c[0]), name = c[1], type = ParseEnum<MonsterType>(c[2], MonsterType.Normal), category = ParseEnum<MoveCategory>(c[3], MoveCategory.Physical), power = ParseInt(c[4]), accuracy = ParseInt(c[5]), pp = ParseInt(c[6]) });
                }
                ImportMoveRows(mvRows);
                break;
            case DatabaseTab.Item:
                var iRows = new List<ItemExportRow>();
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    List<string> c = SplitCsvLine(lines[i]);
                    if (c.Count < 5) continue;
                    iRows.Add(new ItemExportRow { id = ParseInt(c[0]), name = c[1], itemType = ParseEnum<ItemType>(c[2], ItemType.Consumable), price = ParseInt(c[3]), effectValue = ParseInt(c[4]) });
                }
                ImportItemRows(iRows);
                break;
            case DatabaseTab.Ability:
                var aRows = new List<AbilityExportRow>();
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    List<string> c = SplitCsvLine(lines[i]);
                    if (c.Count < 3) continue;
                    aRows.Add(new AbilityExportRow { id = ParseInt(c[0]), name = c[1], description = c[2] });
                }
                ImportAbilityRows(aRows);
                break;
            case DatabaseTab.Trainer:
                var tRows = new List<TrainerExportRow>();
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    List<string> c = SplitCsvLine(lines[i]);
                    if (c.Count < 5) continue;
                    tRows.Add(new TrainerExportRow { id = ParseInt(c[0]), name = c[1], title = c[2], prizeMoney = ParseInt(c[3]), aiLevel = ParseEnum<TrainerAILevel>(c[4], TrainerAILevel.Normal) });
                }
                ImportTrainerRows(tRows);
                break;
        }
    }

    private void ImportMonsterRows(List<MonsterExportRow> rows)
    {
        EnsureFolder($"{RootFolder}/Monsters");
        foreach (MonsterExportRow row in rows)
        {
            MonsterData asset = ScriptableObject.CreateInstance<MonsterData>();
            asset.id = row.id <= 0 ? GetNextMonsterId() : row.id;
            asset.name = $"Import_Monster_{asset.id:000}";
            asset.monsterName = row.name;
            asset.type1 = row.type1;
            asset.type2 = row.type2;
            asset.baseStats.hp = row.hp;
            asset.baseStats.attack = row.attack;
            asset.baseStats.defense = row.defense;
            asset.baseStats.spAttack = row.spAttack;
            asset.baseStats.spDefense = row.spDefense;
            asset.baseStats.speed = row.speed;
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{RootFolder}/Monsters/{asset.name}.asset"));
            database.monsters.Add(asset);
        }
        FinalizeImport();
    }

    private void ImportMoveRows(List<MoveExportRow> rows)
    {
        EnsureFolder($"{RootFolder}/Moves");
        foreach (MoveExportRow row in rows)
        {
            MoveData asset = ScriptableObject.CreateInstance<MoveData>();
            asset.id = row.id <= 0 ? GetNextMoveId() : row.id;
            asset.name = $"Import_Move_{asset.id:000}";
            asset.moveName = row.name;
            asset.type = row.type;
            asset.category = row.category;
            asset.power = row.power;
            asset.accuracy = row.accuracy;
            asset.pp = row.pp;
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{RootFolder}/Moves/{asset.name}.asset"));
            database.allMoves.Add(asset);
        }
        FinalizeImport();
    }

    private void ImportItemRows(List<ItemExportRow> rows)
    {
        EnsureFolder($"{RootFolder}/Items");
        foreach (ItemExportRow row in rows)
        {
            ItemData asset = ScriptableObject.CreateInstance<ItemData>();
            asset.id = row.id;
            asset.name = $"Import_Item_{Mathf.Max(1, row.id):000}";
            asset.itemName = row.name;
            asset.itemType = row.itemType;
            asset.price = row.price;
            asset.effectValue = row.effectValue;
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{RootFolder}/Items/{asset.name}.asset"));
            database.items.Add(asset);
        }
        FinalizeImport();
    }

    private void ImportAbilityRows(List<AbilityExportRow> rows)
    {
        EnsureFolder($"{RootFolder}/Abilities");
        foreach (AbilityExportRow row in rows)
        {
            AbilityData asset = ScriptableObject.CreateInstance<AbilityData>();
            asset.id = row.id;
            asset.name = $"Import_Ability_{Mathf.Max(1, row.id):000}";
            asset.abilityName = row.name;
            asset.effectDescription = row.description;
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{RootFolder}/Abilities/{asset.name}.asset"));
            database.abilities.Add(asset);
        }
        FinalizeImport();
    }

    private void ImportTrainerRows(List<TrainerExportRow> rows)
    {
        EnsureFolder($"{RootFolder}/Trainers");
        foreach (TrainerExportRow row in rows)
        {
            TrainerData asset = ScriptableObject.CreateInstance<TrainerData>();
            asset.id = row.id;
            asset.name = $"Import_Trainer_{Mathf.Max(1, row.id):000}";
            asset.trainerName = row.name;
            asset.trainerTitle = row.title;
            asset.prizeMoney = row.prizeMoney;
            asset.aiLevel = row.aiLevel;
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{RootFolder}/Trainers/{asset.name}.asset"));
            database.trainers.Add(asset);
        }
        FinalizeImport();
    }

    private void FinalizeImport()
    {
        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static string EscapeCsv(string value)
    {
        if (value == null) return "";
        string escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }

    private static int ParseInt(string value)
    {
        int result;
        return int.TryParse(value, out result) ? result : 0;
    }

    private static List<string> SplitCsvLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Length = 0;
            }
            else
            {
                current.Append(c);
            }
        }

        result.Add(current.ToString());
        return result;
    }

    private static T ParseEnum<T>(string value, T fallback) where T : struct
    {
        T parsed;
        return Enum.TryParse(value, true, out parsed) ? parsed : fallback;
    }
}