namespace Content.Shared.SS220.Akimbo;

[RegisterComponent]
public sealed partial class AkimboComponent : Component
{
    [DataField]
    public bool IsOn = true;

    [DataField]
    public float SpreadMultiplier = 1.75f;

    [DataField]
    public bool NeedSkill = true;

    [DataField]
    public int RequiredLevel = 5;
}
