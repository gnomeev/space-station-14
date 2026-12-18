// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

namespace Content.Shared.SS220.Akimbo;

using System.Diagnostics.CodeAnalysis;
using Content.Shared.CombatMode;
using Content.Shared.Examine;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.SS220.Experience.Components;
using Content.Shared.Verbs;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Containers;

public sealed partial class AkimboSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedCombatModeSystem _combatMode = default!;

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
        if (ent.Comp.RequiredLevel == null)
        {
            var noLevelLoc = Loc.GetString("akimbo-examined-no-level");
            args.PushMarkup(noLevelLoc, 100);
            return;
        }

        var loc = Loc.GetString("akimbo-examined", ("level", ent.Comp.RequiredLevel.Value));
        args.PushMarkup(loc, 100);
    }

    private void OnInsert(Entity<AkimboComponent> ent, ref EntGotInsertedIntoContainerMessage args)
    {
        RefreshAkimboModifiers(args.Container.Owner);
    }

    private void OnRemove(Entity<AkimboComponent> ent, ref EntGotRemovedFromContainerMessage args)
    {
        RefreshAkimboModifiers(args.Container.Owner);
    }

    private void OnGunRefresh(Entity<AkimboComponent> ent, ref GunRefreshModifiersEvent args)
    {
        if (!ent.Comp.IsOn)
            return;

        if (!HasAnotherAkimbo(ent))
            return;

        args.MinAngle = (args.MinAngle + ent.Comp.MinAngle) * ent.Comp.SpreadMultiplier;
        args.MaxAngle = (args.MaxAngle + ent.Comp.MaxAngle) * ent.Comp.SpreadMultiplier;
    }

    private void OnGetVerb(Entity<AkimboComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (!args.CanInteract || !args.CanAccess)
            return;

        if (!MeetsSkillRequirement(ent.Comp, args.User))
            return;

        var verbText = ent.Comp.IsOn ? Loc.GetString("akimbo-verb-disable") : Loc.GetString("akimbo-verb-enable");
        var user = args.User;
        var verb = new Verb
        {
            Text = verbText,
            Act = () =>
            {
                ent.Comp.IsOn = !ent.Comp.IsOn;
                RefreshAkimboModifiers(user);
            },
        };

        args.Verbs.Add(verb);
    }

    private void OnRequestShoot(RequestShootEvent ev, EntitySessionEventArgs args)
    {
        var user = args.SenderSession.AttachedEntity;
        if (user == null)
            return;

        if (!TryGetEntity(ev.Gun, out var gun))
            return;

        if (!TryComp<AkimboComponent>(gun, out var akimboComponent))
            return;

        if (!akimboComponent.IsOn)
            return;

        if (!_combatMode.IsInCombatMode(user))
            return;

        if (!MeetsSkillRequirement(akimboComponent, user.Value))
            return;

        var hands = _hands.EnumerateHeld(user.Value);
        var coords = GetCoordinates(ev.Coordinates);
        var target = GetEntity(ev.Target);

        foreach (var held in hands)
        {
            if (!TryComp<AkimboComponent>(held, out var heldAkimboComponent))
                continue;

            if (!TryComp<GunComponent>(held, out var gunComponent))
                continue;

            if (!heldAkimboComponent.IsOn)
                continue;

            if (!MeetsSkillRequirement(heldAkimboComponent, user.Value))
                continue;

            _gun.AttemptShoot(user.Value, (held, gunComponent), coords, target);
        }
    }

    private bool TryGetAkimboOwner(EntityUid user, [NotNullWhen(true)] out AkimboOwnerComponent? owner)
    {
        owner = null;

        if (!TryComp<ExperienceComponent>(user, out var experienceComp))
            return false;

        if (experienceComp.SkillEntityContainer.ContainedEntity is not { } skillEntity)
            return false;

        return TryComp(skillEntity, out owner);
    }

    private bool MeetsSkillRequirement(AkimboComponent akimbo, EntityUid user)
    {
        if (akimbo.RequiredLevel == null)
            return true;

        if (!TryGetAkimboOwner(user, out var akimboOwner))
            return false;

        return akimboOwner.Level >= akimbo.RequiredLevel.Value;
    }

    private bool HasAnotherAkimbo(Entity<AkimboComponent> ent)
    {
        var user = Transform(ent.Owner).ParentUid;
        if (!HasComp<HandsComponent>(user))
            return false;

        if (!_hands.IsHolding(user, ent.Owner))
            return false;

        var hands = _hands.EnumerateHeld(user);
        foreach (var held in hands)
        {
            if (held == ent.Owner)
                continue;

            if (TryComp<AkimboComponent>(held, out var akimbo)
             && akimbo.IsOn
             && MeetsSkillRequirement(akimbo, user))
                return true;
        }

        return false;
    }

    private void RefreshAkimboModifiers(EntityUid ent)
    {
        if (!HasComp<HandsComponent>(ent))
            return;

        var hands = _hands.EnumerateHeld(ent);
        foreach (var held in hands)
        {
            if (HasComp<AkimboComponent>(held))
                _gun.RefreshModifiers(held);
        }
    }
}
