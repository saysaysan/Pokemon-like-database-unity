using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "NewTileset", menuName = "MonsterSystem/TilesetData")]
public class TilesetData : ScriptableObject
{
    [Serializable]
    public class TilePassability
    {
        [SerializeField] public TileBase tile;
        [SerializeField] public bool passable = true;
    }

    [Header("Name")]
    [SerializeField] public string tilesetName;

    [Header("Tile Assets")]
    [SerializeField] public List<TileBase> tiles = new List<TileBase>();

    [Header("Passability Metadata")]
    [SerializeField] public List<TilePassability> passabilityTable = new List<TilePassability>();
}
