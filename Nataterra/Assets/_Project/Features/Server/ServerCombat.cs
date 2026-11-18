using UnityEngine;

public class ServerCombat
{
    ServerCombatWrapper _combat;
    GameplaySystem _gs;

    private CommandProcessor _commandProcessor = new();

    public void Init(ServerCombatWrapper wrapper, GameplaySystem GS)
    {
        _combat = wrapper;
        _gs = GS;
    }

    public void HandleCommand(IActionCommand command)
    {
        _commandProcessor.Process(command);
    }
}
