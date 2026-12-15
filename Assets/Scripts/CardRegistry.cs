using System.Collections.Generic;

public class CardRegistry : SceneSingleton<CardRegistry>
{
    private readonly List<CardDisplay> activeCards = new List<CardDisplay>();

    public void Register(CardDisplay card)
    {
        if (!activeCards.Contains(card))
            activeCards.Add(card);
    }

    public void Unregister(CardDisplay card)
    {
        activeCards.Remove(card);
    }

    public List<CardDisplay> GetAllCards() => activeCards;
}
