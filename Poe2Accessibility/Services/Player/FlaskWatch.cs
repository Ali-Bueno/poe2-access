namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using GameReader;
    using GameReader.RemoteEnums;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;

    /// <summary>
    ///     The flasks on the belt (D2R belt readout): the uses each has left, from its charges and what a drink of it was
    ///     seen to cost, for the vitals readout and whenever they change during play (<see cref="FlaskDrinks"/>).
    /// </summary>
    public sealed class FlaskWatch
    {
        private const int PollMs = 500;

        private readonly InventoryReader inventory;
        private readonly IAccessibilityOutputService output;
        private readonly FlaskDrinks drinks = new();
        private long lastPoll;
        private bool baseline = true;

        private Inventory? secondBelt;

        public FlaskWatch(InventoryReader inventory, IAccessibilityOutputService output)
        {
            this.inventory = inventory;
            this.output = output;
        }

        /// <summary>Whose belt is watched, local player 1 or 2 (<see cref="LocalInventories"/>).</summary>
        public Func<int> Seat { get; init; } = () => 1;

        public PluginLog? Log { get; init; }

        /// <summary>The flasks in belt order, each as it is said: by the uses it has left (<see cref="FlaskDrinks.Uses"/>).</summary>
        public IEnumerable<string> Readout() =>
            this.Flasks().Select(flask => Announcements.Flask(flask.Name, flask.Charges, this.drinks.Uses(flask.Slot, flask.Name, flask.Charges, flask.BaseCost)));

        /// <summary>The flasks in belt order, by their column, with the charges they hold now and what a drink costs by the base type.</summary>
        public IReadOnlyList<(int Slot, string Name, int Charges, int BaseCost)> Flasks()
        {
            // A flask fills a column of the belt's cells (5x2 in 0.5.5e): each is read once.
            var flasks = new List<(int, string, int, int)>();
            if (this.Belt() is not { } belt)
            {
                return flasks;
            }

            var seen = new HashSet<IntPtr>();
            for (var x = 0; x < belt.TotalBoxes.X; x++)
            {
                for (var y = 0; y < belt.TotalBoxes.Y; y++)
                {
                    var item = belt[y, x];
                    if (seen.Add(item.Address) && Read(item, this.inventory) is { } flask)
                    {
                        flasks.Add((x, flask.Name, flask.Charges, flask.BaseCost));
                    }
                }
            }

            return flasks;
        }

        /// <summary>Per frame: a flask drunk or refilled says the uses it has, one run dry or put on the belt says so (an area's first read is silent).</summary>
        public void Tick(bool playing, bool enabled)
        {
            var now = Environment.TickCount64;
            if (!playing || now - this.lastPoll < PollMs)
            {
                return;
            }

            this.lastPoll = now;
            var flasks = this.Flasks();
            var draining = this.Draining();
            foreach (var (slot, name, charges, baseCost) in flasks)
            {
                var cost = this.drinks.PerUse(slot, name);
                var told = this.drinks.Update(slot, name, charges, now, draining, baseCost);
                var uses = this.drinks.Uses(slot, name, charges, baseCost);
                if (this.drinks.PerUse(slot, name) is { } learnt && learnt != cost)
                {
                    this.Log?.Info($"Flask cost: {name} in slot {slot}, {learnt} charges a drink as seen (was {cost?.ToString() ?? "unknown"}), {charges} charges now");
                }

                var news = told switch
                {
                    FlaskNews.Drunk => Announcements.Flask(name, charges, uses),
                    FlaskNews.Refilled => uses is { } gained ? Announcements.FlaskRefilled(name, gained) : Announcements.FlaskRefilledCharges(name, charges),
                    FlaskNews.New => Announcements.FlaskArrived(Announcements.Flask(name, charges, uses)),
                    _ => string.Empty,
                };
                if (news.Length > 0 && !this.baseline && enabled)
                {
                    this.output.Say(SpeechKind.LifeAndMana, news, happened: true);
                }
            }

            // The belt can read empty right after an area loads: the silent first read waits for flasks.
            this.baseline &= flasks.Count == 0;
        }

        /// <summary>A new area: the first read is the baseline again.</summary>
        public void Reset()
        {
            this.drinks.Clear();
            this.baseline = true;
        }

        /// <summary>Character selection: the next belt may be another character's.</summary>
        public void ForgetCosts() => this.drinks.ForgetCosts();

        /// <summary>Research (dev command "flasks"): every belt cell with what it holds.</summary>
        public string Diagnose()
        {
            if (this.Belt() is not { } belt)
            {
                return "Flasks: no belt";
            }

            var cells = new List<string>();
            for (var x = 0; x < belt.TotalBoxes.X; x++)
            {
                for (var y = 0; y < belt.TotalBoxes.Y; y++)
                {
                    var item = belt[y, x];
                    var name = this.inventory.ItemBaseName(item.Address);
                    var charges = item.TryGetComponent<Charges>(out var c)
                        ? $"{c.Current} charges (Charges@0x{c.Address.ToInt64():X}), base type {c.PerUseCharge} a drink, seen {this.drinks.PerUse(x, name)?.ToString() ?? "none yet"}"
                        : "no charges";
                    cells.Add($"({x},{y}) 0x{item.Address.ToInt64():X} {item.Path} {name} {charges}");
                }
            }

            return $"Flasks: {belt.TotalBoxes.X}x{belt.TotalBoxes.Y} at 0x{belt.Address.ToInt64():X}, {belt.Items.Count} items; {string.Join("; ", cells)}";
        }

        /// <summary>The watched player's belt: GameHelper's for player 1, one made here (once) for player 2.</summary>
        private Inventory? Belt()
        {
            if (this.Seat() != 2)
            {
                return Core.States.InGameStateObject.CurrentAreaInstance.ServerDataObject.FlaskInventory;
            }

            if (this.inventory.Locals?.Of(2) is not { } inventories || !inventories.TryGetValue(InventoryName.Flask1, out var address))
            {
                return null;
            }

            if (this.secondBelt == null)
            {
                this.secondBelt = (Inventory)Activator.CreateInstance(typeof(Inventory), BindingFlags.Instance | BindingFlags.NonPublic, null,
                    new object[] { address, "Poe2Accessibility player 2 flasks" }, null)!;
            }
            else if (this.secondBelt.Address != address)
            {
                this.secondBelt.Address = address;
            }

            return this.secondBelt;
        }

        /// <summary>Whether one of the game's flask-drain effects is on the watched player (BuffDefinitions: generic_flask_drain, monster_flask_drain_aura, flask_draining_lasso).</summary>
        private bool Draining() =>
            Seats.Of(this.Seat()).TryGetComponent<Buffs>(out var buffs) && buffs.StatusEffects.Keys.Any(BuffIds.IsFlaskDrain);

        private static (string Name, int Charges, int BaseCost)? Read(Item item, InventoryReader inventory)
        {
            if (item.Address == IntPtr.Zero || !item.TryGetComponent<Charges>(out var charges) || charges.Current < 0 ||
                inventory.ItemBaseName(item.Address) is not { Length: > 0 } name)
            {
                return null;
            }

            return (name, charges.Current, charges.PerUseCharge);
        }
    }
}
