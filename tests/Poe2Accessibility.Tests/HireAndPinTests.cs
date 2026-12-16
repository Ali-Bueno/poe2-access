namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The Conquerors' hire box and mission pins' tooltips, as read live on 2026-12-13 (docs/research/conquerors-league.md).</summary>
    public static class HireAndPinTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheHireBoxIsReadByWhatEachTextIs), () => InSpanish(TheHireBoxIsReadByWhatEachTextIs)),
            (nameof(HireRanksStayWithTheTroop), () => InSpanish(HireRanksStayWithTheTroop)),
            (nameof(TheHireOffersSayWhatIsHiredAndDone), () => InSpanish(TheHireOffersSayWhatIsHiredAndDone)),
            (nameof(AMissionPinSaysItsNameFirstAndWhetherTheBarCoversIt), () => InSpanish(AMissionPinSaysItsNameFirstAndWhetherTheBarCoversIt)),
            (nameof(ARecruitmentPinSaysHowManyTroopsItOffers), () => InSpanish(ARecruitmentPinSaysHowManyTroopsItOffers)),
            (nameof(TheTitleIsTheTextInAFaceOfItsOwn), TheTitleIsTheTextInAFaceOfItsOwn),
        };

        private static void InSpanish(Action test)
        {
            Localization.Set("es", new());
            try
            {
                test();
            }
            finally
            {
                Localization.Set("en", new());
            }
        }

        private static void TheHireBoxIsReadByWhatEachTextIs()
        {
            var window = HireWindow.From(new[]
            {
                new HireText("Arenas del cambio", HirePart.Title),
                new HireText("Lanzadora de jabalina faridun", HirePart.Troop),
                new HireText("15", HirePart.Troop),
                new HireText("Poder:", HirePart.Troop),
                new HireText("5 (75)", HirePart.Troop),
                new HireText("Costo:", HirePart.Troop, InCostFrame: true),
                new HireText("19", HirePart.Troop, InCostFrame: true),
                new HireText("Alcance limitado pero cuenta como cuerpo a cuerpo", HirePart.Troop),
                new HireText("15 unidades", HirePart.Amount),
                new HireText("285", HirePart.Amount),
                new HireText("contratar", HirePart.Amount),
            });
            Equal("Arenas del cambio. Lanzadora de jabalina faridun: 15 disponibles, poder 5 cada una, 19 oro cada una", window.Intro, "the pin, the troop and what the window gives");
            Equal("Contratar 15 unidades por 285 oro", window.Offer, "the amount and its total");
            Equal(15, window.Count, "the amount as a number");
            Equal(1, window.Notes.Count, "the properties follow");
        }

        // Synthetic layouts for ranks announced in GGG post 11223. Use only what the box displays.
        private static void HireRanksStayWithTheTroop()
        {
            foreach (var rank in new[] { "Veterana", "Élite" })
            {
                var window = HireWindow.From(new[]
                {
                    new HireText("Lancera", HirePart.Troop),
                    new HireText("Rango:", HirePart.Troop),
                    new HireText(rank, HirePart.Troop),
                    new HireText("4", HirePart.Troop),
                    new HireText("Poder:", HirePart.Troop),
                    new HireText("9 (36)", HirePart.Troop),
                    new HireText("Costo:", HirePart.Troop),
                    new HireText("57", HirePart.Troop),
                    new HireText("4 unidades", HirePart.Amount),
                    new HireText("228", HirePart.Amount),
                });
                Equal($"Lancera Rango: {rank}: 4 disponibles, poder 9 cada una, 57 oro cada una", window.Intro, "rank is neither power nor cost");
                Equal("Contratar 4 unidades por 228 oro", window.Offer, "read the displayed total");
                Equal(0, window.Notes.Count, "never repeat the rank");
            }

            var countFirst = HireWindow.From(new[] { new HireText("7", HirePart.Troop), new HireText("Guard", HirePart.Troop) });
            Equal("Guard", countFirst.Troop, "a count before the name does not hide it");

            var split = HireWindow.From(new[]
            {
                new HireText("Elite", HirePart.Troop),
                new HireText("Guard", HirePart.Troop),
                new HireText("3", HirePart.Troop),
                new HireText("Power:", HirePart.Troop),
                new HireText("10 (30)", HirePart.Troop),
                new HireText("Bonus:", HirePart.Troop),
                new HireText("50%", HirePart.Troop),
                new HireText("Cost:", HirePart.Troop),
                new HireText("21", HirePart.Troop),
            });
            Equal("Elite Guard", split.Troop, "separate title fragments in screen order");
            Equal("21", split.Cost, "a percentage is not a price");
            Equal("Bonus: 50%", split.Notes[0], "keep extra properties");
        }

        private static void TheHireOffersSayWhatIsHiredAndDone()
        {
            Equal("Contratadas 15 Lanzadora de jabalina faridun. Oro: 3.365", Announcements.HireDone(15, "Lanzadora de jabalina faridun", "3.365"), "after the box closes");
            Equal("Quitar todas", Announcements.HireButton(-2), "the first button before the field");
            Equal("Añadir el máximo", Announcements.HireButton(2), "the last button after it");
            Equal(null, Announcements.HireButton(0), "the field itself");
        }

        private static IReadOnlyDictionary<string, long> Bar(long supplies, long power) =>
            new Dictionary<string, long> { [Announcements.SuppliesUnit] = supplies, [Announcements.PowerUnit] = power };

        private static string? Mission(long supplies, long power) => MissionPinLine.Build(
            new[] { "Nivel de monstruos: 23", "Una puerta bien defendida.", "Se requiere:", "125 suministros, 261 poder de ejército", "Poder del enemigo: 409", "7", "7", "18", "Puerta fortificada" },
            8, "Nivel de monstruos:", Bar(supplies, power));

        private static void AMissionPinSaysItsNameFirstAndWhetherTheBarCoversIt()
        {
            Equal("Puerta fortificada. Se requiere: 125 suministros, 261 poder de ejército: tienes suficiente. Poder del enemigo: 409. Nivel de monstruos: 23. Una puerta bien defendida.",
                Mission(403, 950), "enough of both");
            Equal(true, Mission(95, 950)!.Contains("te faltan 30 suministros"), "short of supplies");
            Equal(true, Mission(403, 210)!.Contains("te falta poder (tienes 210)"), "short of power");
            Equal(false, Mission(403, 950)!.Contains("falta"), "nothing short");
            Equal(null, MissionPinLine.Build(new[] { "uno", "dos" }, -1, string.Empty, Bar(1, 1)), "texts that are no pin's keep their order");
        }

        private static void ARecruitmentPinSaysHowManyTroopsItOffers()
        {
            Equal("El descanso de los huesos: 16 tropas para contratar", MissionPinLine.Build(new[] { "El descanso de los huesos", "16" }, -1, string.Empty, Bar(0, 0)), "troops");
            Equal("El descanso de los huesos: sin tropas para contratar", MissionPinLine.Build(new[] { "El descanso de los huesos", "0" }, -1, string.Empty, Bar(0, 0)), "none");
        }

        private static void TheTitleIsTheTextInAFaceOfItsOwn()
        {
            var texts = new[] { "Nivel de monstruos: 23", "descripción", "7", "Puerta fortificada" };
            Equal(3, MissionPinLine.TitleByFont(texts, new[] { "Fontin", "Fontin", "Fontin", "OptimusPrincepsSemiBold" }), "the odd face");
            Equal(-1, MissionPinLine.TitleByFont(texts, new[] { "Fontin", "Fontin", "Fontin", "Fontin" }), "one face for all");
        }
    }
}
