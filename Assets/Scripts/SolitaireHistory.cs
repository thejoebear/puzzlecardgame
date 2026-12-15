using System.Collections.Generic;
using UnityEngine;

public interface ISolitaireCommand
{
    void Execute();
    void Undo();
    /// <summary>False when Execute aborted (no board change) — history must not push these.</summary>
    bool WasExecuted { get; }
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
        // Skip no-op executes so Undo does not burn a real prior move
        if (!command.WasExecuted) return;
        history.Push(command);
    }

    public void Undo()
    {
        if (history.Count == 0) return;
        ISolitaireCommand command = history.Pop();
        command.Undo();
    }
}
