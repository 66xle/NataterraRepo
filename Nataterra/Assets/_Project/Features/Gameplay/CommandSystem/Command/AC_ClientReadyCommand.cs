using PurrNet;
using System.Collections.Generic;

public struct AC_ClientReadyCommand : IActionCommand
{
    public PlayerID PlayerID { get; set; }
    public List<string> ListMelee;
    public List<string> ListRanged;
}
