using PurrNet;
using System.Collections.Generic;

public struct AC_ClientReadyCommand : IActionCommand
{
    public PlayerID PlayerID { get; set; }
    public Dictionary<string, Group> DictGroups;
}
