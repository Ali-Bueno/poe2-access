namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteEnums;
    using GameReader.RemoteEnums.Entity;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;
    using Poe2Accessibility.Models;

    /// <summary>The quest marker, the ground items and the target the game aims at.</summary>
    public sealed partial class EntityCatalog
    {
        /// <summary>The NPC shows the quest indicator over its head (<see cref="GameLayout.NpcComponent"/>).</summary>
        private bool HasQuestMarker(Entity entity) =>
            entity.TryGetComponent<NPC>(out var npc) && (this.Fields?.HasMarkerAt(npc.Address, GameLayout.NpcComponent.MarkerRowOffset) ?? false);

        /// <summary>Ids of the items lying on the ground (no names read): an item that leaves the inventory and lands here was dropped.</summary>
        public IReadOnlyCollection<uint> GroundItemIds()
        {
            var ids = new HashSet<uint>();
            foreach (var (_, entity) in Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities)
            {
                if (entity.IsValid && entity.TryGetComponent<WorldItem>(out _))
                {
                    ids.Add(entity.Id);
                }
            }

            return ids;
        }

        /// <summary>The name of the ground item with this id, as the inventory names it; null when it is not there.</summary>
        public string? GroundItemName(uint id)
        {
            foreach (var (_, entity) in Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities)
            {
                if (entity.Id == id && entity.IsValid && entity.TryGetComponent<WorldItem>(out var item))
                {
                    return this.inventory.DescribeItemEntity(item.ItemEntityAddress);
                }
            }

            return null;
        }

        /// <summary>For the log as A goes down: every entity the game flags as targeted, by file, minimap icon and script states.</summary>
        public string TargetTrace()
        {
            var targets = Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities.Values
                .Where(entity => entity.IsValid && this.IsTargeted(entity))
                .Select(entity =>
                {
                    var icon = entity.TryGetComponent<MinimapIcon>(out var minimap) ? minimap.IconName ?? string.Empty : string.Empty;
                    var states = string.Join(",", StatesOf(entity).Select(state => $"{state.Name}={state.Value}"));
                    return $"{entity.Id} {entity.Path} icon \"{icon}\" states [{states}]";
                })
                .ToList();
            return targets.Count == 0 ? "nothing targeted" : string.Join("; ", targets);
        }

        /// <summary>The game flags the entity as the player's target (<see cref="GameLayout.TargetableComponent.IsTargetedOffset"/>).</summary>
        private bool IsTargeted(Entity entity) =>
            entity.TryGetComponent<Targetable>(out var target) &&
            this.memory.TryRead<byte>(target.Address + GameLayout.TargetableComponent.IsTargetedOffset, out var flag) && flag != 0;

        /// <summary>An item on the ground as it reads now, for its tooltip; null for anything else.</summary>
        private GroundTooltip.Item? GroundItemOf(Entity entity)
        {
            if (!entity.IsValid || !entity.TryGetComponent<WorldItem>(out var worldItem) || !entity.TryGetComponent<Render>(out var render))
            {
                return null;
            }

            var label = this.elements.ReadWStringStructAt(render.Address + GameLayout.RenderComponent.NameOffset) ?? string.Empty;
            var spoken = this.inventory.DescribeItemEntity(worldItem.ItemEntityAddress, label) ?? label;
            var gold = this.inventory.ItemKind(worldItem.ItemEntityAddress).Kind == "gold";
            return new GroundTooltip.Item(GroundTooltip.TitleOf(spoken), this.inventory.ItemBaseName(worldItem.ItemEntityAddress), gold ? string.Empty : spoken);
        }

        /// <summary>
        ///     What the L3 hold says next to a ground item the game targets: its HUD tooltip, briefly
        ///     (<see cref="GroundItemTooltip"/>); null when the target is no ground item or its tooltip is not found on
        ///     <paramref name="hud"/>, so the hold reads the screen as before. <paramref name="outside"/> tells the HUD's own texts.
        ///     Each hold beside an item logs what was taken, or why nothing was: evidence for the container, which no dump has
        ///     shown yet (a press of the player's, never a frame's).
        /// </summary>
        public string? TargetTooltipSpeech(ScreenLayer? hud, Func<ScreenText, bool> outside)
        {
            if (hud == null || hud.Texts.Count == 0)
            {
                return null;
            }

            GroundTooltip.Item? target = null;
            foreach (var (_, entity) in Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities)
            {
                if (this.IsTargeted(entity) && this.GroundItemOf(entity) is { } item)
                {
                    target = item;
                    break;
                }
            }

            if (target is not { } aimed)
            {
                return null;
            }

            var texts = hud.Texts;
            var title = Enumerable.Range(0, texts.Count).FirstOrDefault(index => GroundItemTooltip.IsTitle(texts[index].Text, aimed), -1);
            if (title < 0)
            {
                this.log.Info($"Ground item tooltip: no title of {aimed.Title} on the HUD, the screen is read");
                return null;
            }

            var chains = texts.Select(text => (IReadOnlyList<IntPtr>)this.elements.Ancestors(text.Address, hud.Address)).ToList();
            var outsiders = Enumerable.Range(0, texts.Count).Where(index => index != title && outside(texts[index])).ToList();
            var numbers = Enumerable.Range(0, texts.Count).Where(index => ScreenReadout.IsNumber(texts[index].Text)).ToList();
            var members = GroundItemTooltip.Members(chains, title, outsiders, numbers, hud.Address);
            if (members.Count == 0)
            {
                this.log.Info($"Ground item tooltip: no container for {texts[title].Text} ({outsiders.Count} HUD texts known as the HUD's own), the screen is read");
                return null;
            }

            var lines = members.Select(index => new GroundItemTooltip.Line(
                texts[index].Text,
                this.elements.TryReadText(texts[index].Address, out _, out var tagged) && tagged.Length > 0 ? tagged : texts[index].Text)).ToList();
            this.log.Info($"Ground item tooltip: {string.Join(" | ", lines.Select(line => line.Tagged))}");
            return GroundItemTooltip.Speech(aimed, texts[title].Text, lines);
        }

        /// <summary>
        ///     What A uses now: the entity the game flags as the player's target (<see
        ///     cref="GameLayout.TargetableComponent.IsTargetedOffset"/>), named as the scanner names it; monsters are the
        ///     target bar's.
        /// </summary>
        public ScanEntry? InteractTarget()
        {
            foreach (var (_, entity) in Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities)
            {
                if (!entity.IsValid || !this.IsTargeted(entity) || !entity.TryGetComponent<Render>(out var render))
                {
                    continue;
                }

                // The game keeps a Trial of Chaos lever targeted while it is shut (the lift away): "Interruptor, A" and A did
                // nothing (the owner, 2026-11-19).
                // Nor is a lever whose lift already stands by it: pulling it does nothing.
                var piece = ChaosTrial.PieceOf(entity.Path ?? string.Empty);
                if ((piece is ChaosPiece.LiftLever or ChaosPiece.Selector && !ChaosTrial.IsEnabled(StatesOf(entity))) ||
                    (piece == ChaosPiece.LiftLever && this.LiftAwayFrom(render) == false))
                {
                    continue;
                }

                // The game targets the monster an essence holds, and A frees it: said as the essence. Held, it is out of play for
                // every other reader (EssencePrison), so it is asked first.
                if (EssencePrison.Holds(entity.Id) && this.EssenceHolding(render) is { } holding)
                {
                    return holding;
                }

                if (this.Classify(entity, render) is { } entry)
                {
                    if (entry.Category is not ScanCategory.Enemies)
                    {
                        return entry;
                    }

                    // The game targets the monster an essence holds, and A frees it: said as the essence, not left silent as a foe.
                    if (this.EssenceHolding(render) is { } essence)
                    {
                        return essence;
                    }
                }
            }

            return null;
        }
    }
}
