using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LevelUpSystem : MonoBehaviour
{
    public static LevelUpSystem Instance;

    [System.Serializable]
    public class LevelSegment
    {
        [Header("分段设置")]
        public string segmentName = "新手期";     // 分段名称
        public int startLevel = 0;               // 开始等级
        public int endLevel = 10;                // 结束等级
        public int baseScoreRequirement = 80;    // 基础分数需求
        public float growthRate = 1.15f;         // 增长率

        [Header("卡片稀有度权重")]
        [Range(0, 100)] public int commonWeight = 80;   // 普通卡权重
        [Range(0, 100)] public int rareWeight = 18;     // 稀有卡权重
        [Range(0, 100)] public int epicWeight = 2;      // 史诗卡权重

        public bool IsInSegment(int level)
        {
            return level >= startLevel && level <= endLevel;
        }
    }

    [Header("UI组件")]
    public GameObject levelUpPanel;
    public Button[] cardButtons; // 3个按钮

    [Header("信息显示")]
    public Text levelText;
    public Text segmentText;

    [Header("卡片配置")]
    public List<CardData> allCards; // 所有卡片
    public List<CardData> commonCards = new List<CardData>();
    public List<CardData> rareCards = new List<CardData>();
    public List<CardData> epicCards = new List<CardData>();

    [Header("分段设置")]
    public LevelSegment[] levelSegments = new LevelSegment[3];
    public int maxLevel = 50;

    // 私有变量
    private List<CardData> currentChoices = new List<CardData>();
    private int currentLevel = 0;
    private int currentScoreInLevel = 0; // 当前等级已获得的分数
    private int nextLevelScore = 0; // 升到下一级需要的分数增量
    private int lastProcessedScore = 0; // 上一次处理的总分数
    private int totalScoreToNextLevel = 0; // 升到下一级需要的总分数
    private AudioSource audioSource;
    private List<CardData> selectedCardsHistory = new List<CardData>();

    // 属性
    public int CurrentLevel { get { return currentLevel; } }
    public int NextLevelScore { get { return nextLevelScore; } }
    public int TotalScoreToNextLevel { get { return totalScoreToNextLevel; } }
    public LevelSegment CurrentSegment { get { return GetCurrentSegment(); } }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        InitializeSegments();
        InitializeCardPools();
        CalculateNextLevelRequirement();
        UpdateTotalScoreToNextLevel();
    }

    private void Start()
    {
        UpdateUI();
    }

    private void Update()
    {
        int currentScore = PlayerScore.Score;

        // 避免重复检测同一分数
        if (currentScore <= lastProcessedScore) return;

        // 计算当前等级已获得的分数（从上一级升级后的累计）
        currentScoreInLevel = currentScore - lastProcessedScore;

        // 检查是否达到升级条件
        if (currentScore >= totalScoreToNextLevel && currentLevel < maxLevel)
        {
            LevelUp();
        }
    }

    #region 分段系统

    private void InitializeSegments()
    {
        // 确保有三个分段
        if (levelSegments.Length < 3)
            levelSegments = new LevelSegment[3];

        // 分段1：新手期（等级0-10）
        if (levelSegments[0] == null) levelSegments[0] = new LevelSegment();
        levelSegments[0].segmentName = "新手期";
        levelSegments[0].startLevel = 0;
        levelSegments[0].endLevel = 10;
        levelSegments[0].baseScoreRequirement = 80;
        levelSegments[0].growthRate = 1.15f;
        levelSegments[0].commonWeight = 85;
        levelSegments[0].rareWeight = 14;
        levelSegments[0].epicWeight = 1;

        // 分段2：成长期（等级11-25）
        if (levelSegments[1] == null) levelSegments[1] = new LevelSegment();
        levelSegments[1].segmentName = "成长期";
        levelSegments[1].startLevel = 11;
        levelSegments[1].endLevel = 25;
        levelSegments[1].baseScoreRequirement = 150;
        levelSegments[1].growthRate = 1.3f;
        levelSegments[1].commonWeight = 70;
        levelSegments[1].rareWeight = 25;
        levelSegments[1].epicWeight = 5;

        // 分段3：专家期（等级26-50）
        if (levelSegments[2] == null) levelSegments[2] = new LevelSegment();
        levelSegments[2].segmentName = "专家期";
        levelSegments[2].startLevel = 26;
        levelSegments[2].endLevel = maxLevel;
        levelSegments[2].baseScoreRequirement = 250;
        levelSegments[2].growthRate = 1.45f;
        levelSegments[2].commonWeight = 55;
        levelSegments[2].rareWeight = 35;
        levelSegments[2].epicWeight = 10;
    }

    private void LevelUp()
    {
        currentLevel++;

        // 记录当前总分数作为下次升级的基准
        lastProcessedScore = PlayerScore.Score;

        // 重置当前等级累计分数（因为已升级）
        currentScoreInLevel = 0;

        // 计算下一级需求（相对值，不是累计值）
        CalculateNextLevelRequirement();
        UpdateTotalScoreToNextLevel();

        // 显示升级卡片
        ShowLevelUpCards();

        // 更新UI
        UpdateUI();

        Debug.Log($"升级！当前等级: {currentLevel}，分段: {GetCurrentSegment().segmentName}，" +
                 $"下一级需要: {nextLevelScore}分（增量），总需求: {totalScoreToNextLevel}分");
    }

    private void CalculateNextLevelRequirement()
    {
        LevelSegment segment = GetCurrentSegment();

        // 计算在分段内的相对等级
        int relativeLevel = currentLevel - segment.startLevel;

        // 使用分段设置计算需求（下一级需要的增量分数）
        nextLevelScore = Mathf.RoundToInt(
            segment.baseScoreRequirement * Mathf.Pow(segment.growthRate, relativeLevel)
        );
    }

    private void UpdateTotalScoreToNextLevel()
    {
        // 计算升到下一级需要的总分数
        totalScoreToNextLevel = lastProcessedScore + nextLevelScore;
    }

    private LevelSegment GetCurrentSegment()
    {
        foreach (LevelSegment segment in levelSegments)
        {
            if (segment.IsInSegment(currentLevel))
                return segment;
        }

        // 默认返回最后一个分段
        return levelSegments[levelSegments.Length - 1];
    }

    #endregion

    #region 卡片系统

    private void InitializeCardPools()
    {
        // 如果卡片没有预先分配，自动分配（根据名称或类型）
        // 这里需要你根据实际情况调整

        // 示例：根据卡片名称分配
        foreach (CardData card in allCards)
        {
            // 如果卡片已经手动分配过了，跳过
            if (commonCards.Contains(card) || rareCards.Contains(card) || epicCards.Contains(card))
                continue;

            // 根据名称判断（你可以修改这个逻辑）
            if (card.cardName.Contains("史诗") || card.cardName.Contains("Boss") || card.cardName.Contains("终极"))
            {
                epicCards.Add(card);
            }
            else if (card.cardName.Contains("稀有") || card.cardName.Contains("精英") || card.cardName.Contains("高级"))
            {
                rareCards.Add(card);
            }
            else
            {
                commonCards.Add(card);
            }
        }
    }

    private void ShowLevelUpCards()
    {
        // 暂停游戏
        Time.timeScale = 0f;

        // 获取当前分段的可用卡片
        List<CardData> availableCards = GetAvailableCardsForCurrentSegment();

        // 智能选择3张不同的卡片
        currentChoices = SelectSmartCards(availableCards, 3);

        // 更新卡片按钮
        for (int i = 0; i < cardButtons.Length; i++)
        {
            if (i < currentChoices.Count)
            {
                CardData card = currentChoices[i];

                // 设置按钮内容
                cardButtons[i].image.sprite = card.cardIcon;

                // 设置文本（名称 + 描述）
                Text[] texts = cardButtons[i].GetComponentsInChildren<Text>();
                if (texts.Length > 0) texts[0].text = card.cardName;
                if (texts.Length > 1) texts[1].text = card.description;

                // 设置按钮颜色（根据稀有度）
                SetButtonRarity(cardButtons[i], card);

                // 设置点击事件
                int index = i; // 闭包需要局部变量
                cardButtons[i].onClick.RemoveAllListeners();
                cardButtons[i].onClick.AddListener(() => OnCardSelected(index));

                cardButtons[i].gameObject.SetActive(true);
            }
            else
            {
                cardButtons[i].gameObject.SetActive(false);
            }
        }

        // 显示面板
        levelUpPanel.SetActive(true);

        // 更新面板中的信息
        UpdateLevelUpPanelInfo();
    }

    private List<CardData> GetAvailableCardsForCurrentSegment()
    {
        List<CardData> availableCards = new List<CardData>();
        LevelSegment segment = GetCurrentSegment();

        // 根据权重决定添加哪些卡片的副本
        int totalWeight = segment.commonWeight + segment.rareWeight + segment.epicWeight;

        // 添加普通卡
        if (segment.commonWeight > 0 && commonCards.Count > 0)
        {
            int commonCount = Mathf.CeilToInt(commonCards.Count * (segment.commonWeight / 100f));
            AddRandomCards(availableCards, commonCards, commonCount);
        }

        // 添加稀有卡
        if (segment.rareWeight > 0 && rareCards.Count > 0)
        {
            int rareCount = Mathf.CeilToInt(rareCards.Count * (segment.rareWeight / 100f));
            AddRandomCards(availableCards, rareCards, rareCount);
        }

        // 添加史诗卡
        if (segment.epicWeight > 0 && epicCards.Count > 0)
        {
            int epicCount = Mathf.CeilToInt(epicCards.Count * (segment.epicWeight / 100f));
            AddRandomCards(availableCards, epicCards, epicCount);
        }

        return availableCards;
    }

    private void AddRandomCards(List<CardData> target, List<CardData> source, int count)
    {
        count = Mathf.Min(count, source.Count);

        // 创建副本避免修改原列表
        List<CardData> tempList = new List<CardData>(source);

        for (int i = 0; i < count; i++)
        {
            if (tempList.Count == 0) break;

            int randomIndex = Random.Range(0, tempList.Count);
            target.Add(tempList[randomIndex]);
            tempList.RemoveAt(randomIndex);
        }
    }

    private List<CardData> SelectSmartCards(List<CardData> availableCards, int count)
    {
        List<CardData> selected = new List<CardData>();

        if (availableCards.Count == 0 || count <= 0)
            return selected;

        // 避免重复选择最近选过的卡片
        List<CardData> filteredCards = new List<CardData>(availableCards);

        // 移除最近选择过的卡片（防止连续出现相同卡片）
        if (selectedCardsHistory.Count > 0)
        {
            filteredCards.RemoveAll(card => selectedCardsHistory.Contains(card));

            // 如果过滤后卡片不够，恢复原列表
            if (filteredCards.Count < count)
                filteredCards = new List<CardData>(availableCards);
        }

        // 随机选择
        while (selected.Count < count && filteredCards.Count > 0)
        {
            int randomIndex = Random.Range(0, filteredCards.Count);
            selected.Add(filteredCards[randomIndex]);
            filteredCards.RemoveAt(randomIndex);
        }

        return selected;
    }

    private void SetButtonRarity(Button button, CardData card)
    {
        Image background = button.GetComponent<Image>();
        if (background == null) return;

        // 根据卡片所属的卡池设置颜色
        if (epicCards.Contains(card))
        {
            background.color = new Color(0.8f, 0.2f, 0.8f, 0.9f); // 紫色 - 史诗
        }
        else if (rareCards.Contains(card))
        {
            background.color = new Color(0.2f, 0.5f, 1f, 0.9f);   // 蓝色 - 稀有
        }
        else
        {
            background.color = new Color(0.8f, 0.8f, 0.8f, 0.9f); // 灰色 - 普通
        }
    }

    private void OnCardSelected(int choiceIndex)
    {
        if (choiceIndex >= currentChoices.Count) return;

        CardData selectedCard = currentChoices[choiceIndex];

        // 记录选择历史
        selectedCardsHistory.Add(selectedCard);

        // 只保留最近5次选择
        if (selectedCardsHistory.Count > 5)
            selectedCardsHistory.RemoveAt(0);

        // 应用卡片效果
        ApplyCardEffect(selectedCard);

        // 关闭升级面板
        CloseLevelUpPanel();

        Debug.Log($"选择卡片: {selectedCard.cardName}");
    }

    private void ApplyCardEffect(CardData card)
    {
        if (card.cardPrefab == null)
        {
            Debug.LogWarning($"卡片 '{card.cardName}' 没有预制体！");
            return;
        }

        // 查找玩家
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("找不到玩家！");
            return;
        }

        // 实例化卡片效果
        GameObject cardEffect = Instantiate(card.cardPrefab, player.transform.position, Quaternion.identity);

        // 如果是环绕武器等需要附加到玩家的效果
        //if (cardEffect.GetComponent<OrbitingWeapon>() != null)
        //{
        //    cardEffect.transform.SetParent(player.transform);
        //    cardEffect.transform.localPosition = Vector3.zero;
        //}

        // 添加自动销毁（如果预制体没有自动销毁脚本）
        if (cardEffect.GetComponent<AutoDestroy>() == null)
        {
            cardEffect.AddComponent<AutoDestroy>().destroyDelay = 0.1f;
        }
    }

    private void CloseLevelUpPanel()
    {
        levelUpPanel.SetActive(false);
        currentChoices.Clear();
        Time.timeScale = 1f; // 恢复游戏
    }

    #endregion

    #region UI系统

    private void UpdateUI()
    {
        if (levelText != null)
            levelText.text = $"等级: {currentLevel}";

        if (segmentText != null)
            segmentText.text = GetCurrentSegment().segmentName;
    }

    private void UpdateLevelUpPanelInfo()
    {
        // 在升级面板中显示额外信息（如果有需要的话）
        // 例如：当前分段信息、升级奖励等
    }

    #endregion

    #region 公共方法

    public void ResetSystem()
    {
        currentLevel = 0;
        currentScoreInLevel = 0;
        lastProcessedScore = 0;
        totalScoreToNextLevel = 0;
        selectedCardsHistory.Clear();
        CalculateNextLevelRequirement();
        UpdateTotalScoreToNextLevel();
        UpdateUI();

        Debug.Log("升级系统已重置");
    }

    public float GetLevelProgress()
    {
        if (nextLevelScore == 0) return 0f;
        return Mathf.Clamp01((float)currentScoreInLevel / nextLevelScore);
    }

    public string GetCurrentSegmentName()
    {
        return GetCurrentSegment().segmentName;
    }

    public int GetRequiredScoreForLevel(int targetLevel)
    {
        if (targetLevel <= currentLevel) return 0;

        // 计算从当前等级到目标等级需要的总分数
        int totalScoreNeeded = 0;
        int tempLevel = currentLevel;
        int tempLastScore = lastProcessedScore;

        while (tempLevel < targetLevel && tempLevel < maxLevel)
        {
            LevelSegment segment = GetSegmentForLevel(tempLevel);
            int relativeLevel = tempLevel - segment.startLevel;
            int levelScore = Mathf.RoundToInt(
                segment.baseScoreRequirement * Mathf.Pow(segment.growthRate, relativeLevel)
            );

            totalScoreNeeded += levelScore;
            tempLastScore += levelScore;
            tempLevel++;
        }

        return totalScoreNeeded;
    }

    private LevelSegment GetSegmentForLevel(int level)
    {
        foreach (LevelSegment segment in levelSegments)
        {
            if (segment.IsInSegment(level))
                return segment;
        }
        return levelSegments[levelSegments.Length - 1];
    }

    public int GetTotalScoreForLevel(int level)
    {
        if (level <= 0) return 0;

        int totalScore = 0;
        for (int i = 0; i < level; i++)
        {
            LevelSegment segment = GetSegmentForLevel(i);
            int relativeLevel = i - segment.startLevel;
            int levelScore = Mathf.RoundToInt(
                segment.baseScoreRequirement * Mathf.Pow(segment.growthRate, relativeLevel)
            );
            totalScore += levelScore;
        }

        return totalScore;
    }

    public void AddScore(int score)
    {
        // 这个方法可以用于测试或特殊情况下直接添加分数
        PlayerScore.Score += score;
    }

    #endregion
}

// 辅助脚本：自动销毁
public class AutoDestroy : MonoBehaviour
{
    public float destroyDelay = 1f;

    void Start()
    {
        Destroy(gameObject, destroyDelay);
    }
}