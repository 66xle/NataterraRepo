using PurrNet;

public struct AC_EndRoundCommand : IActionCommand
{
    public PlayerID PlayerID { get; set; }
    public bool IsContinue;
}
