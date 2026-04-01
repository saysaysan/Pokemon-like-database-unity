using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class BattleManager : MonoBehaviour
{
    private class MoveState
    {
        public MoveData move;
        public int currentPP;
    }

    private class BattlerState
    {
        public MonsterData data;
        public int level;
        public int maxHp;
        public int currentHp;
        public List<MoveState> moves = new List<MoveState>();
    }

    [Header("Data")]
    [SerializeField] private MonsterDatabase database;
    [SerializeField] private MonsterData allyMonster;
    [SerializeField] private MonsterData enemyMonster;
    [SerializeField] private int allyLevel = 50;
    [SerializeField] private int enemyLevel = 50;
    [SerializeField] private bool autoStartOnPlay = true;

    private BattlerState allyState;
    private BattlerState enemyState;
    private bool battleEnded;
    private bool inputLocked;

    // UI
    private Text allyNameText;
    private Text enemyNameText;
    private Text allyLevelText;
    private Text enemyLevelText;
    private Slider allyHpSlider;
    private Slider enemyHpSlider;
    private Text allyHpText;
    private Text enemyHpText;
    private Text logText;
    private readonly List<Button> moveButtons = new List<Button>();
    private readonly List<Text> moveButtonTexts = new List<Text>();

    private void Start()
    {
        if (autoStartOnPlay)
        {
            StartBattle();
        }
    }

    public void ConfigureForTest(MonsterDatabase db, MonsterData ally, MonsterData enemy, int allyLv = 50, int enemyLv = 50)
    {
        database = db;
        allyMonster = ally;
        enemyMonster = enemy;
        allyLevel = Mathf.Max(1, allyLv);
        enemyLevel = Mathf.Max(1, enemyLv);
    }

    public void StartBattle()
    {
        if (allyMonster == null || enemyMonster == null)
        {
            Debug.LogError("BattleManager: allyMonster or enemyMonster is null.");
            return;
        }

        battleEnded = false;
        inputLocked = false;
        allyState = BuildBattler(allyMonster, allyLevel);
        enemyState = BuildBattler(enemyMonster, enemyLevel);

        EnsureUI();
        RefreshUI();
        SetLog($"{allyState.data.monsterName} と {enemyState.data.monsterName} が現れた！");
        RefreshMoveButtons();
    }

    private BattlerState BuildBattler(MonsterData monster, int level)
    {
        var state = new BattlerState
        {
            data = monster,
            level = Mathf.Max(1, level),
            maxHp = Mathf.Max(1, monster.baseStats.hp + level * 2),
            currentHp = Mathf.Max(1, monster.baseStats.hp + level * 2)
        };

        List<MoveData> sourceMoves = new List<MoveData>();
        if (monster.learnableMoves != null)
        {
            sourceMoves.AddRange(monster.learnableMoves.Where(m => m != null));
        }

        if (monster.levelUpMoves != null)
        {
            foreach (MonsterData.LevelUpMove lvMove in monster.levelUpMoves)
            {
                if (lvMove.move != null && lvMove.level <= level)
                {
                    sourceMoves.Add(lvMove.move);
                }
            }
        }

        foreach (MoveData move in sourceMoves.Distinct().Take(4))
        {
            state.moves.Add(new MoveState
            {
                move = move,
                currentPP = Mathf.Max(0, move.pp)
            });
        }

        if (state.moves.Count == 0)
        {
            state.moves.Add(new MoveState
            {
                move = ScriptableObject.CreateInstance<MoveData>(),
                currentPP = 99
            });
            state.moves[0].move.moveName = "Struggle";
            state.moves[0].move.power = 30;
            state.moves[0].move.accuracy = 100;
            state.moves[0].move.type = MonsterType.Normal;
            state.moves[0].move.category = MoveCategory.Physical;
        }

        return state;
    }

    private void EnsureUI()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("BattleCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
        }

        GameObject panel = CreateUIObject("BattlePanel", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        panel.GetComponent<RectTransform>().sizeDelta = Vector2.zero;

        enemyNameText = CreateText("EnemyName", panel.transform, new Vector2(20, -20), new Vector2(300, 30), 22, TextAnchor.MiddleLeft);
        enemyLevelText = CreateText("EnemyLevel", panel.transform, new Vector2(330, -20), new Vector2(120, 30), 18, TextAnchor.MiddleLeft);
        enemyHpSlider = CreateSlider("EnemyHP", panel.transform, new Vector2(20, -55), new Vector2(320, 24));
        enemyHpText = CreateText("EnemyHPText", panel.transform, new Vector2(350, -55), new Vector2(160, 24), 16, TextAnchor.MiddleLeft);

        allyNameText = CreateText("AllyName", panel.transform, new Vector2(20, -420), new Vector2(300, 30), 22, TextAnchor.MiddleLeft);
        allyLevelText = CreateText("AllyLevel", panel.transform, new Vector2(330, -420), new Vector2(120, 30), 18, TextAnchor.MiddleLeft);
        allyHpSlider = CreateSlider("AllyHP", panel.transform, new Vector2(20, -455), new Vector2(320, 24));
        allyHpText = CreateText("AllyHPText", panel.transform, new Vector2(350, -455), new Vector2(160, 24), 16, TextAnchor.MiddleLeft);

        logText = CreateText("BattleLog", panel.transform, new Vector2(20, -500), new Vector2(800, 100), 20, TextAnchor.UpperLeft);
        logText.horizontalOverflow = HorizontalWrapMode.Wrap;
        logText.verticalOverflow = VerticalWrapMode.Overflow;

        for (int i = 0; i < 4; i++)
        {
            int moveIndex = i;
            Button button = CreateButton($"MoveButton{i + 1}", panel.transform, new Vector2(860 + (i % 2) * 200, -500 - (i / 2) * 80), new Vector2(180, 60));
            Text txt = CreateText($"MoveButtonText{i + 1}", button.transform, Vector2.zero, new Vector2(170, 50), 18, TextAnchor.MiddleCenter);
            txt.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            txt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            txt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            txt.rectTransform.anchoredPosition = Vector2.zero;
            button.onClick.AddListener(() => OnClickMove(moveIndex));
            moveButtons.Add(button);
            moveButtonTexts.Add(txt);
        }
    }

    private void OnClickMove(int index)
    {
        if (battleEnded || inputLocked)
        {
            return;
        }

        if (index < 0 || index >= allyState.moves.Count)
        {
            return;
        }

        MoveState playerMove = allyState.moves[index];
        if (playerMove.currentPP <= 0)
        {
            SetLog($"{playerMove.move.moveName} のPPが足りない！");
            return;
        }

        StartCoroutine(ResolveTurn(playerMove));
    }

    private IEnumerator ResolveTurn(MoveState playerMove)
    {
        inputLocked = true;

        MoveState enemyMove = enemyState.moves[Random.Range(0, enemyState.moves.Count)];
        bool playerFirst = IsPlayerFirst(playerMove.move, enemyMove.move);

        if (playerFirst)
        {
            yield return ExecuteMove(allyState, enemyState, playerMove);
            if (!battleEnded) yield return ExecuteMove(enemyState, allyState, enemyMove);
        }
        else
        {
            yield return ExecuteMove(enemyState, allyState, enemyMove);
            if (!battleEnded) yield return ExecuteMove(allyState, enemyState, playerMove);
        }

        RefreshUI();
        RefreshMoveButtons();
        inputLocked = false;
    }

    private bool IsPlayerFirst(MoveData playerMove, MoveData enemyMove)
    {
        if (playerMove.priority != enemyMove.priority)
        {
            return playerMove.priority > enemyMove.priority;
        }

        int allySpeed = allyState.data.baseStats.speed;
        int enemySpeed = enemyState.data.baseStats.speed;
        if (allySpeed != enemySpeed)
        {
            return allySpeed > enemySpeed;
        }

        return Random.value > 0.5f;
    }

    private IEnumerator ExecuteMove(BattlerState attacker, BattlerState defender, MoveState moveState)
    {
        if (battleEnded)
        {
            yield break;
        }

        if (moveState.currentPP <= 0)
        {
            yield break;
        }

        moveState.currentPP--;
        MoveData move = moveState.move;
        SetLog($"{attacker.data.monsterName} の {move.moveName}！");
        yield return new WaitForSeconds(0.4f);

        int roll = Random.Range(1, 101);
        if (roll > Mathf.Clamp(move.accuracy, 1, 100))
        {
            SetLog("しかし こうげきは はずれた！");
            yield return new WaitForSeconds(0.4f);
            yield break;
        }

        float typeMultiplier = CalculateTypeMultiplier(move.type, defender.data);
        int damage = CalculateDamage(attacker, defender, move, typeMultiplier);
        defender.currentHp = Mathf.Max(0, defender.currentHp - damage);
        RefreshUI();

        if (typeMultiplier >= 2f)
        {
            SetLog("こうかは ばつぐんだ！");
        }
        else if (typeMultiplier > 0f && typeMultiplier < 1f)
        {
            SetLog("こうかは いまひとつのようだ...");
        }
        else if (Mathf.Approximately(typeMultiplier, 0f))
        {
            SetLog("こうかが ないようだ...");
        }

        yield return new WaitForSeconds(0.4f);

        if (defender.currentHp <= 0)
        {
            battleEnded = true;
            SetLog($"{defender.data.monsterName} は たおれた！");
            yield return new WaitForSeconds(0.5f);
            SetLog(attacker == allyState ? "あなたの勝ち！" : "あなたの負け...");
        }
    }

    private int CalculateDamage(BattlerState attacker, BattlerState defender, MoveData move, float typeMultiplier)
    {
        int power = Mathf.Max(1, move.power);
        int atk = move.category == MoveCategory.Special ? attacker.data.baseStats.spAttack : attacker.data.baseStats.attack;
        int def = move.category == MoveCategory.Special ? defender.data.baseStats.spDefense : defender.data.baseStats.defense;
        atk = Mathf.Max(1, atk);
        def = Mathf.Max(1, def);

        float levelFactor = (2f * attacker.level) / 5f + 2f;
        float baseDamage = ((levelFactor * power * atk / def) / 50f) + 2f;
        float stab = (attacker.data.type1 == move.type || attacker.data.type2 == move.type) ? 1.5f : 1f;
        float random = Random.Range(0.85f, 1f);
        float total = baseDamage * stab * typeMultiplier * random;

        if (Mathf.Approximately(typeMultiplier, 0f))
        {
            return 0;
        }

        return Mathf.Max(1, Mathf.FloorToInt(total));
    }

    private float CalculateTypeMultiplier(MonsterType attackType, MonsterData defender)
    {
        if (database == null || database.typeTable == null)
        {
            return 1f;
        }

        float result = database.typeTable.Get(attackType, defender.type1);
        if (defender.type2 != MonsterType.None)
        {
            result *= database.typeTable.Get(attackType, defender.type2);
        }
        return result;
    }

    private void RefreshUI()
    {
        allyNameText.text = allyState.data.monsterName;
        enemyNameText.text = enemyState.data.monsterName;
        allyLevelText.text = $"Lv {allyState.level}";
        enemyLevelText.text = $"Lv {enemyState.level}";

        allyHpSlider.maxValue = allyState.maxHp;
        allyHpSlider.value = allyState.currentHp;
        enemyHpSlider.maxValue = enemyState.maxHp;
        enemyHpSlider.value = enemyState.currentHp;

        allyHpText.text = $"{allyState.currentHp}/{allyState.maxHp}";
        enemyHpText.text = $"{enemyState.currentHp}/{enemyState.maxHp}";
    }

    private void RefreshMoveButtons()
    {
        for (int i = 0; i < moveButtons.Count; i++)
        {
            bool active = i < allyState.moves.Count;
            moveButtons[i].gameObject.SetActive(active);
            if (!active)
            {
                continue;
            }

            MoveState move = allyState.moves[i];
            moveButtonTexts[i].text = $"{move.move.moveName}\nPP {move.currentPP}/{move.move.pp}";
            moveButtons[i].interactable = !battleEnded && !inputLocked && move.currentPP > 0;
        }
    }

    private void SetLog(string message)
    {
        Debug.Log($"[Battle] {message}");
        if (logText != null)
        {
            logText.text = message;
        }
    }

    private static GameObject CreateUIObject(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;
        return obj;
    }

    private static Text CreateText(string name, Transform parent, Vector2 anchoredPos, Vector2 size, int fontSize, TextAnchor anchor)
    {
        GameObject obj = CreateUIObject(name, parent, anchoredPos, size, new Vector2(0f, 1f), new Vector2(0f, 1f));
        Text text = obj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.alignment = anchor;
        text.color = Color.white;
        return text;
    }

    private static Slider CreateSlider(string name, Transform parent, Vector2 anchoredPos, Vector2 size)
    {
        GameObject obj = CreateUIObject(name, parent, anchoredPos, size, new Vector2(0f, 1f), new Vector2(0f, 1f));
        Image bg = obj.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);

        Slider slider = obj.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;

        GameObject fillArea = CreateUIObject("FillArea", obj.transform, Vector2.zero, size, Vector2.zero, Vector2.one);
        RectTransform faRect = fillArea.GetComponent<RectTransform>();
        faRect.offsetMin = new Vector2(5f, 5f);
        faRect.offsetMax = new Vector2(-5f, -5f);

        GameObject fill = CreateUIObject("Fill", fillArea.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = new Color(0.2f, 0.85f, 0.2f, 1f);

        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.targetGraphic = fillImage;
        slider.value = 1f;

        return slider;
    }

    private static Button CreateButton(string name, Transform parent, Vector2 anchoredPos, Vector2 size)
    {
        GameObject obj = CreateUIObject(name, parent, anchoredPos, size, new Vector2(0f, 1f), new Vector2(0f, 1f));
        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.15f, 0.25f, 0.4f, 0.95f);
        Button button = obj.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = image.color;
        colors.highlightedColor = new Color(0.2f, 0.35f, 0.55f, 1f);
        colors.pressedColor = new Color(0.1f, 0.2f, 0.3f, 1f);
        button.colors = colors;
        return button;
    }
}
