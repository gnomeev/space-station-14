namespace Content.Shared.SS220.Akimbo;

using Content.Shared.CombatMode;
using Content.Shared.Examine;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.SS220.Experience.Components;
using Content.Shared.Verbs;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Network;

public sealed partial class AkimboSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedCombatModeSystem _combatMode = default!;
    [Dependency] private INetManager _netManager = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeAllEvent<RequestShootEvent>(OnRequestShoot);

        SubscribeLocalEvent<AkimboComponent, EntGotInsertedIntoContainerMessage>(OnInsert);
        SubscribeLocalEvent<AkimboComponent, EntGotRemovedFromContainerMessage>(OnRemove);

        SubscribeLocalEvent<AkimboComponent, GunRefreshModifiersEvent>(OnGunRefresh);
        SubscribeLocalEvent<AkimboComponent, GetVerbsEvent<Verb>>(OnGetVerb);
        SubscribeLocalEvent<AkimboComponent, ExaminedEvent>(OnExamined);
    }

    private void OnExamined(Entity<AkimboComponent> ent, ref ExaminedEvent args)
    {
        var loc = Loc.GetString("akimbo-examined", ("level", ent.Comp.RequiredLevel));
        args.PushMarkup(loc, 10);
    }

    private void OnInsert(Entity<AkimboComponent> ent, ref EntGotInsertedIntoContainerMessage args)
    {
        _gun.RefreshModifiers(ent.Owner);
    }

    private void OnRemove(Entity<AkimboComponent> ent, ref EntGotRemovedFromContainerMessage args)
    {
        _gun.RefreshModifiers(ent.Owner);
    }

    private void OnGunRefresh(Entity<AkimboComponent> ent, ref GunRefreshModifiersEvent args)
    {
        if (!ent.Comp.IsOn)
            return;

        args.MinAngle *= ent.Comp.SpreadMultiplier;
        args.MaxAngle *= ent.Comp.SpreadMultiplier;
    }

    private void OnGetVerb(Entity<AkimboComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (!args.CanInteract || !args.CanAccess)
            return;

        if (!TryComp<ExperienceComponent>(args.User, out var expComp))
            return;

        var skillEntity = expComp.SkillEntityContainer.ContainedEntity; // it's looks wrong to do idk

        if (!TryComp<AkimboOwnerComponent>(skillEntity, out var userComp))
            return;

        if (userComp.Level < ent.Comp.RequiredLevel)
            return;

        var verb = new Verb
        {
            Text = Loc.GetString("akimbo-verb"),
            Act = () =>
            {
                ent.Comp.IsOn = !ent.Comp.IsOn;
                _gun.RefreshModifiers(ent.Owner);
            },
        };

        args.Verbs.Add(verb);
    }

    private void OnRequestShoot(RequestShootEvent ev, EntitySessionEventArgs args)
    {
        var user = args.SenderSession.AttachedEntity;

        if (!TryComp<ExperienceComponent>(user, out var expComp))
            return;

        var skillEntity = expComp.SkillEntityContainer.ContainedEntity; // it's looks wrong to do idk

        if (!TryComp<AkimboOwnerComponent>(skillEntity, out var ownerComp))
            return;

        if (user == null || !_combatMode.IsInCombatMode(user))
            return;

        var hands = _hands.EnumerateHeld(user.Value);
        List<Entity<GunComponent>> gunList = new();

        foreach (var held in hands)
        {
            if (held == GetEntity(ev.Gun))
                continue;

            if (!TryComp<AkimboComponent>(held, out var akimboComponent))
                continue;

            if (!TryComp<GunComponent>(held, out var gunComponent))
                continue;

            if (akimboComponent.IsOn && ownerComp.Level >= akimboComponent.RequiredLevel)
                gunList.Add((held, gunComponent));
        }

        foreach (var gun in gunList)
        {
            _gun.AttemptShoot(user.Value, gun, GetCoordinates(ev.Coordinates), GetEntity(ev.Target));
        }
    }
}
