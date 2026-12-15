namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>A world object's choice boxes in reading order, each with the text beside it (<see cref="WorldChoices"/>).</summary>
    public static class WorldChoicesTests
    {
        // The Medallion's panel as the dump of 2026-12-13 17:27:48 placed it: the right half first in the tree.
        private static readonly RectangleF RightHalf = new(1245, 314, 85, 169);
        private static readonly RectangleF LeftHalf = new(1161, 314, 85, 169);
        private static readonly RectangleF RightText = new(1348, 336, 308, 127);
        private static readonly RectangleF LeftText = new(835, 350, 308, 98);

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AStrongboxLabelSaysItsNameAndGuards), AStrongboxLabelSaysItsNameAndGuards),
            (nameof(MedallionHalvesReadLeftToRight), MedallionHalvesReadLeftToRight),
            (nameof(EachHalfTakesTheTextOnItsSide), EachHalfTakesTheTextOnItsSide),
            (nameof(StackedChoicesReadTopToBottom), StackedChoicesReadTopToBottom),
            (nameof(ABoxWithoutTextLeftHasNoCaption), ABoxWithoutTextLeftHasNoCaption),
            (nameof(TheSharedLineComesLast), TheSharedLineComesLast),
            (nameof(OneChoiceKeepsItsOrder), OneChoiceKeepsItsOrder),
        };

        private static void AStrongboxLabelSaysItsNameAndGuards()
        {
            Equal("Caja fuerte del investigador, Protegida por 5 grupos de monstruos", WorldChoices.LabelLine("Caja fuerte del investigador", new[] { "Caja fuerte", "Protegida por 5 grupos de monstruos", "Protegida por 5 grupos de monstruos" }), "the generic title and the repeats fall away");
            Equal("Caja fuerte del investigador, Protegida por 5 grupos de monstruos", WorldChoices.LabelLine(string.Empty, new[] { "Caja fuerte", "Caja fuerte del investigador", "Protegida por 5 grupos de monstruos" }), "a fuller title replaces the short one");
            Equal(string.Empty, WorldChoices.LabelLine(string.Empty, new[] { " " }), "nothing to say");
        }

        private static void MedallionHalvesReadLeftToRight() =>
            Equal("1,0", string.Join(",", WorldChoices.ReadingOrder(new[] { RightHalf, LeftHalf })), "the left half is the first choice");

        private static void EachHalfTakesTheTextOnItsSide()
        {
            var captions = WorldChoices.Captions(new[] { RightHalf, LeftHalf }, new[] { RightText, LeftText });
            Equal(0, captions[0], "the right half reads the right text");
            Equal(1, captions[1], "the left half reads the left text");
        }

        private static void StackedChoicesReadTopToBottom()
        {
            var lower = new RectangleF(100, 300, 40, 40);
            var upper = new RectangleF(110, 200, 40, 40);
            var upperRight = new RectangleF(300, 205, 40, 40);
            Equal("1,2,0", string.Join(",", WorldChoices.ReadingOrder(new[] { lower, upper, upperRight })), "rows from the top, each from the left");
        }

        private static void ABoxWithoutTextLeftHasNoCaption()
        {
            var captions = WorldChoices.Captions(new[] { RightHalf, LeftHalf }, new[] { RightText });
            Equal(0, captions[0], "the nearer box keeps the one text");
            Equal(-1, captions[1], "the other has none");
        }
    
        /// <summary>Both halves of the Medallion give the charm slot (game text, 2026-12-13): the bonus that differs is said first.</summary>
        private static void TheSharedLineComesLast()
        {
            var lines = WorldChoices.DifferenceFirst(new[]
            {
                new[] { "+1 espacio para viales", "Cargas de viales ganadas aumentadas un 30%" },
                new[] { "Duración del efecto de los viales aumentada un 30%", "+1 espacio para viales" },
            });
            Equal("Cargas de viales ganadas aumentadas un 30% | +1 espacio para viales", string.Join(" | ", lines[0]), "left half");
            Equal("Duración del efecto de los viales aumentada un 30% | +1 espacio para viales", string.Join(" | ", lines[1]), "right half");
        }

        private static void OneChoiceKeepsItsOrder() =>
            Equal("b | a", string.Join(" | ", WorldChoices.DifferenceFirst(new[] { new[] { "b", "a" } })[0]), "nothing is shared with a single choice");
    }
}
