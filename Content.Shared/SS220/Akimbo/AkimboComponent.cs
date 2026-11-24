namespace Content.Shared.SS220.Akimbo;

[RegisterComponent]
public sealed partial class AkimboComponent : Component
{
    [DataField]
    public bool IsOn = true;

    [DataField]
    public float SpreadMultiplier = 1.25f;
}
