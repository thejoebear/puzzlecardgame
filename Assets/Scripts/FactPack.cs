using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewFactPack", menuName = "Solitaire/FactPack")]
public class FactPack : ScriptableObject
{
    public CardCategory category;
    public List<string> facts = new List<string>();
}
