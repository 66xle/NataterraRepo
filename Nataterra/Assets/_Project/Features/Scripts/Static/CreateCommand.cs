using PurrNet;
using System.Collections.Generic;
using UnityEngine;

public static class CreateCommand 
{
    public static AC_UnitInitialSpawnCommand UnitInitialSpawn()
    {
        AC_UnitInitialSpawnCommand command = new();

        return command;
    }

    public static AC_UnitMoveCommand? UnitMove(int origin, int destination, List<Unit> selectedUnits)
    {
        List<string> guids = new();
        List<UnitType> type = new();

        if (selectedUnits.Count == 0)
        {
            Debug.LogError("CreateCommand: UnitMove() - No units selected!");
            return null;
        }

        foreach (Unit unit in selectedUnits)
        {
            guids.Add(unit.GUID);
            type.Add(unit.UnitType);
        }

        // Send Command
        AC_UnitMoveCommand command = new AC_UnitMoveCommand()
        {
            ListOfUnitType = type,
            ListOfUnitGUID = guids,
            SelectedIndex = origin,
            Destination = destination
        };

        return command;
    }

    public static AC_PhaseEndPhaseCommand EndPhase()
    {
        AC_PhaseEndPhaseCommand command = new AC_PhaseEndPhaseCommand();

        return command;
    }

    public static AC_ClientReadyCommand ClientReady(List<string> melee, List<string> ranged)
    {
        AC_ClientReadyCommand command = new AC_ClientReadyCommand();
        command.ListMelee = melee;
        command.ListRanged = ranged;

        return command;
    }

    public static AC_AttackGroupCommand AttackGroup(string defaultGUID, string targetGUID)
    {
        AC_AttackGroupCommand command = new AC_AttackGroupCommand();
        command.DefaultGUID = defaultGUID;
        command.TargetGUID = targetGUID;
        return command;
    }

    public static AC_SupportGroupCommand SupportGroup(string defaultGUID, string targetGUID, bool attack)
    {
        AC_SupportGroupCommand command = new AC_SupportGroupCommand();
        command.DefaultGUID = defaultGUID;
        command.TargetGUID = targetGUID;
        command.IsAttack = attack;
        return command;
    }

    public static AC_EndRoundCommand EndRound(bool isContinue)
    {
        AC_EndRoundCommand command = new AC_EndRoundCommand();
        command.IsContinue = isContinue;
        return command;
    }
}
