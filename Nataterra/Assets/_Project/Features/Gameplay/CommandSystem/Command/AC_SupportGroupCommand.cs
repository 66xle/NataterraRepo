using PurrNet;

public struct AC_SupportGroupCommand : IActionCommand
{
    public PlayerID PlayerID { get; set; }
    public string DefaultGUID;
    public string TargetGUID;
    public bool IsAttack;
}
