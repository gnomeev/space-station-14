using Robust.Shared.GameStates;

namespace Content.Shared.SS220.Akimbo;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class AkimboOwnerComponent : Component
{
    /// <summary>
    /// Current akimbo skill level, compared against <see cref="AkimboComponent.RequiredLevel"/>
    /// when checking whether the owner can use akimbo with a weapon.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int Level;
}
