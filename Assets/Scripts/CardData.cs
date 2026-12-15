using UnityEngine;

[CreateAssetMenu(fileName = "NewCard", menuName = "Solitaire/CardData")]
public class CardData : ScriptableObject
{
    public CardCategory category;
    [Range(1, 13)]
    public int rank;
    [TextArea]
    public string fact;
    public Sprite icon;
    public AnomalyType anomaly = AnomalyType.None;

    public string GetRankString()
    {
        switch (rank)
        {
            case 1: return "A";
            case 11: return "J";
            case 12: return "Q";
            case 13: return "K";
            default: return rank.ToString();
        }
    }
}
