using System.Collections.Generic;
using UnityEngine;

public interface ISolitaireCommand
{
    void Execute();
    void Undo();
}

public class SolitaireHistory
{
    private Stack<ISolitaireCommand> history = new Stack<ISolitaireCommand>();

    public int Count => history.Count;
    public bool CanUndo => history.Count > 0;

    public void Clear() => history.Clear();

    public void PushAndExecute(ISolitaireCommand command)
    {
        if (command == null) return;
        command.Execute();
        // Commands that refuse to run (empty move, null piles) must no-op Undo via their own guards
        history.Push(command);
    }

    public void Undo()
    {
        if (history.Count == 0) return;
        ISolitaireCommand command = history.Pop();
        command.Undo();
    }
}
