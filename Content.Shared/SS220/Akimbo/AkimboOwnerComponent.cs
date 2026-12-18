// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using Robust.Shared.GameStates;

namespace Content.Shared.SS220.Akimbo;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class AkimboOwnerComponent : Component
{
    /// <summary>
    /// The skill level of the user that is compared to <see cref="AkimboComponent.RequiredLevel"/>
    /// </summary>
    [DataField, AutoNetworkedField]
    public int Level;
}
