using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "MonsterSystem/ItemData")]
public class ItemData : ScriptableObject
{
    [Header("ID")] [SerializeField] public int id;
    [Header("Name")] [SerializeField] public string itemName;
    [Header("Type")] [SerializeField] public ItemType itemType = ItemType.Consumable;
    [Header("Price")] [SerializeField] public int price = 100;
    [Header("Effect Value")] [SerializeField] public int effectValue = 0;
    [Header("Icon")] [SerializeField] public Sprite icon;
    [Header("Description")] [SerializeField] [TextArea(2, 4)] public string description;
}
