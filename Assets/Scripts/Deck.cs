using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewDeck", menuName = "Solitaire/Deck")]
public class Deck : ScriptableObject
{
    public List<CardData> cards = new List<CardData>();
}
