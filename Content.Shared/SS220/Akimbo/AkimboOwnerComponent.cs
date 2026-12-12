using Robust.Shared.GameStates;

namespace Content.Shared.SS220.Akimbo;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class AkimboOwnerComponent : Component
{
    [DataField, AutoNetworkedField]
    public int Level;
}
