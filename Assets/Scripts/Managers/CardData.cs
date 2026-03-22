using UnityEngine;

[CreateAssetMenu(fileName = "CardData", menuName = "Game/Card Data")]
public class CardData : ScriptableObject
{
    public string cardName;
    public Sprite cardIcon;
    public string description;
    public GameObject cardPrefab; // 对应的预制体（例如升级后的技能）
}