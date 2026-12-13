using PurrNet;

public struct AC_AttackGroupCommand : IActionCommand
{
    public PlayerID PlayerID { get; set; }
    public string DefaultGUID;
    public string TargetGUID;
}
