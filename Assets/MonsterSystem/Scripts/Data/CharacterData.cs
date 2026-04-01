using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacter", menuName = "MonsterSystem/CharacterData")]
public class CharacterData : ScriptableObject
{
    [Header("Name")]
    [SerializeField] public string characterName;

    [Header("Move Speed")]
    [SerializeField] public float moveSpeed = 3f;

    [Header("Down Walk Frames")]
    [SerializeField] public List<Sprite> downFrames = new List<Sprite>();

    [Header("Left Walk Frames")]
    [SerializeField] public List<Sprite> leftFrames = new List<Sprite>();

    [Header("Right Walk Frames")]
    [SerializeField] public List<Sprite> rightFrames = new List<Sprite>();

    [Header("Up Walk Frames")]
    [SerializeField] public List<Sprite> upFrames = new List<Sprite>();
}
