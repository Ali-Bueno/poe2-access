namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>Where in the game's files a name the plugin matches lives.</summary>
    public enum GameNameKind
    {
        /// <summary>A BuffDefinitions Id.</summary>
        Buff,

        /// <summary>An Animation Id.</summary>
        Animation,

        /// <summary>The start of one Animation Id or more.</summary>
        AnimationStart,

        /// <summary>Part of the last segment of a MonsterVarieties Id.</summary>
        Monster,

        /// <summary>An object's script (.ot) and, when given, a state its StateMachine declares there or in a script it extends.</summary>
        ObjectFile,

        /// <summary>A MinimapIcons Id.</summary>
        MinimapIcon,

        /// <summary>Part of the name of a UI image (Art/UIImages1.txt).</summary>
        UiArt,

        /// <summary>A Rulesets Id.</summary>
        Ruleset,

        /// <summary>The start of a file's path, from the list of those the source matches (<see cref="PathNames"/>); its rule is the source file.</summary>
        Path,
    }

    /// <param name="State">For an object's script, the state matched on it; null when only the file is.</param>
    /// <param name="Rule">The rule that matches the name, said when the name is gone.</param>
    public readonly record struct GameName(GameNameKind Kind, string Value, string? State, string Rule);

    /// <summary>
    ///     The game's names the plugin's rules match by their text, each with its rule: the data step "game names" checks each
    ///     is still in the game's files after a patch, so a rename fails that step and is said instead of a rule falling
    ///     silent (docs/patch-day.md). Pure.
    /// </summary>
    public static class GameNames
    {
        /// <summary>The tail the weak-point rule was made from (MonsterVarieties), with WeakPoints.TailWord in it; 1.0 took the other, DevourerBossDuoTail, out of the game.</summary>
        public static readonly string[] KnownTails = { "MudBurrowerTailBoss" };

        public static IEnumerable<GameName> All() =>
            EnemyStates.BuffIdsMatched.Select(id => new GameName(GameNameKind.Buff, id, null, nameof(EnemyStates)))
                .Concat(GroundEmpowers.IdsMatched.Select(id => new GameName(GameNameKind.Buff, id, null, nameof(GroundEmpowers))))
                .Concat(StealthNews.IdsMatched.Select(id => new GameName(GameNameKind.Buff, id, null, nameof(StealthNews))))
                .Concat(SteadyBuffs.IdsMatched.Select(id => new GameName(GameNameKind.Buff, id, null, nameof(SteadyBuffs))))
                .Concat(EnemyStates.AnimationsMatched.Select(id => new GameName(GameNameKind.Animation, id, null, nameof(EnemyStates))))
                .Concat(new[] { ShieldStance.HeldPrefix, ShieldStance.EndPrefix }.Select(start => new GameName(GameNameKind.AnimationStart, start, null, nameof(ShieldStance))))
                .Concat(PerfectTimingChannel.Channels.Select(id => new GameName(GameNameKind.Animation, id, null, nameof(PerfectTimingChannel))))
                .Concat(KnownTails.Select(tail => new GameName(GameNameKind.Monster, tail, null, "WeakPoints")))
                .Concat(TrialTraps.FilesMatched.SelectMany(trap => trap.Firing.Count == 0
                    ? new[] { new GameName(GameNameKind.ObjectFile, trap.File, null, nameof(TrialTraps)) }
                    : trap.Firing.Select(state => new GameName(GameNameKind.ObjectFile, trap.File, state, nameof(TrialTraps)))))
                .Concat(TrialTraps.VarietiesMatched.Select(id => new GameName(GameNameKind.Monster, id, null, nameof(TrialTraps))))
                .Concat(ChaosTrial.FilesMatched.Select(piece => new GameName(GameNameKind.ObjectFile, piece.File, piece.State, nameof(ChaosTrial))))
                .Concat(new[] { ChaosTrial.HoldingCoreBuff, ChaosTrial.RuinBuff }.Select(id => new GameName(GameNameKind.Buff, id, null, nameof(ChaosTrial))))
                .Append(new GameName(GameNameKind.ObjectFile, TrialDoors.DoorFile, TrialDoors.OpenState, nameof(TrialDoors)))
                .Append(new GameName(GameNameKind.ObjectFile, TrialWater.DropFile, null, nameof(TrialWater)))
                .Concat(MinimapIconIds.All.Select(icon => new GameName(GameNameKind.MinimapIcon, icon, null, nameof(MinimapIconIds))))
                .Concat(TrialArt.CounterMarkers.Append(TrialArt.CurrentRoomMarker).Append(TrialArt.EffectSlotMarker)
                    .Select(marker => new GameName(GameNameKind.UiArt, marker, null, nameof(TrialArt))))
                .Concat(LeaguePieces.NamesMatched())
                .Append(new GameName(GameNameKind.Buff, EssencePrison.FreedBuff, null, nameof(EssencePrison)))
                .Concat(RulesetNames.All.Select(id => new GameName(GameNameKind.Ruleset, id, null, nameof(RulesetNames))))
                .Concat(RollStance.Prefixes.Select(start => new GameName(GameNameKind.AnimationStart, start, null, nameof(RollStance))));
    }
}
