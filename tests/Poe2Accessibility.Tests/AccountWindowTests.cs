namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;
    using Poe2Accessibility.Services;
    using static Check;
    using static ScreenFixtures;

    /// <summary>
    ///     A Steam account's first start with no Path of Exile account (1.0, live 2026-12-11 on a second Steam account): the
    ///     terms of use, the account window and its link, with the texts the game showed (docs/research/ui-layers.md).
    /// </summary>
    public static class AccountWindowTests
    {
        /// <summary>Each test speaks Spanish, as live; the language goes back to English for the tests after it.</summary>
        public static IEnumerable<(string Name, Action Test)> All() => Tests().Select(test => (test.Name, (Action)(() =>
        {
            try
            {
                test.Test();
            }
            finally
            {
                Localization.Set("en", new());
            }
        })));

        private static IEnumerable<(string Name, Action Test)> Tests() => new (string, Action)[]
        {
            (nameof(TheAccountWindowIsReadSideBySideWithItsButtons), TheAccountWindowIsReadSideBySideWithItsButtons),
            (nameof(CreateTurningUsableSaysItsButton), CreateTurningUsableSaysItsButton),
            (nameof(TheLinkGoesToTheClipboard), TheLinkGoesToTheClipboard),
            (nameof(ALinkThatCouldNotBeCopiedIsReadOut), ALinkThatCouldNotBeCopiedIsReadOut),
            (nameof(TheTermsSayTheirTitleBeforeTheirButtons), TheTermsSayTheirTitleBeforeTheirButtons),
            (nameof(TickingAcceptIsSaid), TickingAcceptIsSaid),
            (nameof(LoggingInSaysOnlyThatItConnects), LoggingInSaysOnlyThatItConnects),
            (nameof(TheLeftStickScrollsBeforeTheGame), TheLeftStickScrollsBeforeTheGame),
        };

        private static ScreenText Label(long address, string text) => new((IntPtr)address, text, string.Empty, false, true);

        private static ScreenText Button(long address, string text, bool enabled = true, string button = "") => new((IntPtr)address, text, string.Empty, true, enabled, button);

        private static ScreenLayer Window(params ScreenText[] texts) => new((IntPtr)12, 12, texts, true, false, Name: ScreenNarrator.AccountWindowName);

        /// <summary>The window as the tree holds it (dump 2026-12-11): each side's button before its field and message.</summary>
        private static ScreenText[] Opened(bool create = false) => new[]
        {
            Label(1, "Cuenta"), Label(2, "Crear cuenta"), Button(3, "crear", create), Label(4, "Nombre de cuenta"),
            Label(5, "Para poder iniciar sesión con Steam, primero debes crear una cuenta de Path of Exile de Steam."),
            Label(6, "Vincular cuenta"), Button(7, "vincular"), Label(8, "Inicia sesión vinculando una cuenta de Path of Exile existente con Steam."),
        };

        private const string Link = "https://www.pathofexile.com/login/link/A_o74KkaHyLdWugThNqS6?theme=poe2";

        private static (ScreenNarrator Narrator, Recorder Output) PreGame(Func<string, bool>? copy = null)
        {
            Localization.Set("es", new());
            var output = new Recorder();
            var narrator = new ScreenNarrator(output, Log(), _ => string.Empty) { CopyToClipboard = copy };
            narrator.Reset(false);
            return (narrator, output);
        }

        private static void Show(ScreenNarrator narrator, ScreenChangeKind kind, ScreenLayer layer, params ScreenText[] texts) =>
            narrator.OnScreenChange(new ScreenChange(kind, layer, texts.Length > 0 ? texts : layer.Texts), Snapshot(layer), null, IntPtr.Zero);

        private static void TheAccountWindowIsReadSideBySideWithItsButtons()
        {
            var (narrator, output) = PreGame();
            Show(narrator, ScreenChangeKind.TopLayerChanged, Window(Opened()));
            Equal(
                "Cuenta. Crear cuenta. Para poder iniciar sesión con Steam, primero debes crear una cuenta de Path of Exile de Steam. " +
                "Nombre de cuenta, campo de texto, Y para escribirlo. Crear, LB, no disponible. Vincular cuenta. " +
                "Inicia sesión vinculando una cuenta de Path of Exile existente con Steam. Vincular, RB. Cerrar, B",
                string.Join(" | ", output.Said), "the window, each side top to bottom, with the buttons it draws no glyph for");
        }

        private static void CreateTurningUsableSaysItsButton()
        {
            var (narrator, output) = PreGame();
            var window = Window(Opened());
            Show(narrator, ScreenChangeKind.TopLayerChanged, window);
            output.Said.Clear();
            Show(narrator, ScreenChangeKind.TextsAppeared, Window(Opened(create: true)), Button(3, "crear"));
            Equal("Crear, LB", string.Join(" | ", output.Said), "a name typed: Create usable, with its button");
        }

        private static void TheLinkGoesToTheClipboard()
        {
            var copied = new List<string>();
            var (narrator, output) = PreGame(text =>
            {
                copied.Add(text);
                return true;
            });
            Show(narrator, ScreenChangeKind.TopLayerChanged, Window(Opened()));
            output.Said.Clear();
            var linkView = Window(Label(1, "Cuenta"), Label(6, "Vincular cuenta"), Button(9, "finalizado"), Button(10, Link));
            Show(narrator, ScreenChangeKind.TextsAppeared, linkView, Button(9, "finalizado"), Button(10, Link));
            Equal(Link, string.Join(" | ", copied), "the address, in the clipboard");
            Equal(
                "Vincular cuenta: el juego muestra un enlace web, ya copiado al portapapeles. Pégalo en un navegador, inicia sesión allí con tu cuenta de Path of Exile y vuelve al juego. Finalizado, A",
                string.Join(" | ", output.Said), "what to do with it, never the address itself");
            output.Said.Clear();
            Show(narrator, ScreenChangeKind.TopLayerChanged, linkView);
            Equal(string.Empty, string.Join(" | ", output.Said), "the same link back on top is not copied and said again");
            Equal(1, copied.Count, "copied once");
        }

        private static void ALinkThatCouldNotBeCopiedIsReadOut()
        {
            var (narrator, output) = PreGame(_ => false);
            var linkView = Window(Label(1, "Cuenta"), Label(6, "Vincular cuenta"), Button(9, "finalizado"), Button(10, Link));
            Show(narrator, ScreenChangeKind.TextsAppeared, linkView, Button(9, "finalizado"), Button(10, Link));
            Equal(
                $"Vincular cuenta: abre este enlace web en un navegador e inicia sesión allí con tu cuenta de Path of Exile: {Link}. Finalizado, A",
                string.Join(" | ", output.Said), "no clipboard: the address is read");
        }

        /// <summary>The 1.0 terms of use as the tree holds them: the button row first, then the title and the message.</summary>
        private static ScreenText[] Terms(bool ticked) => new[]
        {
            new ScreenText((IntPtr)20, ticked ? "Aceptar, marcado" : "Aceptar, desmarcado", string.Empty, true, true, "clic del stick derecho"),
            Button(21, "Continuar A", ticked), new ScreenText((IntPtr)22, "Atrás", string.Empty, false, true, "B"),
            Label(23, "Términos de uso"),
            Label(24, "Debes aceptar los Términos de Uso, el Aviso de Privacidad y el Aviso de Cookies antes de poder jugar a Path of Exile. Por favor, léelos detenidamente."),
        };

        private static void TheTermsSayTheirTitleBeforeTheirButtons()
        {
            var (narrator, output) = PreGame();
            var terms = new ScreenLayer((IntPtr)13, 13, Terms(false), true, false);
            Show(narrator, ScreenChangeKind.TopLayerChanged, terms);
            Equal(
                "Términos de uso. Debes aceptar los Términos de Uso, el Aviso de Privacidad y el Aviso de Cookies antes de poder jugar a Path of Exile. Por favor, léelos detenidamente. " +
                "Aceptar, desmarcado, clic del stick derecho. Atrás, B. Continuar A, no disponible",
                string.Join(" | ", output.Said), "title and message, the window's buttons, then Continue");
        }

        private static void TickingAcceptIsSaid()
        {
            var (narrator, output) = PreGame();
            Show(narrator, ScreenChangeKind.TopLayerChanged, new ScreenLayer((IntPtr)13, 13, Terms(false), true, false));
            output.Said.Clear();
            var ticked = Terms(true);
            Show(narrator, ScreenChangeKind.TextsAppeared, new ScreenLayer((IntPtr)13, 13, ticked, true, false), ticked[0], ticked[1]);
            Equal("Aceptar, marcado, clic del stick derecho. Continuar A", string.Join(" | ", output.Said), "R3: the box's state, then Continue usable");
        }

        private static void LoggingInSaysOnlyThatItConnects()
        {
            var (narrator, output) = PreGame();
            var texts = new[]
            {
                Button(30, "Conectarse", false), Button(31, "notas del parche", false), Button(32, "créditos", false),
                Label(33, "Conectando con el servidor..."), Button(34, "Sao Paulo (BR)", false),
            };
            var login = new ScreenLayer((IntPtr)5, 5, texts, true, false);
            Show(narrator, ScreenChangeKind.TextsAppeared, login);
            Equal("Conectando con el servidor...", string.Join(" | ", output.Said), "the screen greys out while it connects: only what it is doing");

            (narrator, output) = PreGame();
            var greyed = new ScreenLayer((IntPtr)5, 5, texts.Where(text => text.IsControl).ToArray(), true, false);
            var notices = new ScreenLayer((IntPtr)1, 1, new[] { Label(40, "> Conectando al servidor...") }, false, false, Name: "visible_area");
            narrator.OnScreenChange(new ScreenChange(ScreenChangeKind.TextsAppeared, greyed, greyed.Texts), Snapshot(notices, greyed), null, IntPtr.Zero);
            Equal("Conectando al servidor...", string.Join(" | ", output.Said), "with no line of its own, the notice corner's");
        }

        private static void TheLeftStickScrollsBeforeTheGame()
        {
            Localization.Set("es", new());
            Equal("Texto largo, 152 párrafos: desplázalo con el stick izquierdo para leerlo", Announcements.LongText(152, leftStick: true), "the terms, before the game");
            Equal("Texto largo, 152 párrafos: desplázalo con el stick para leerlo", Announcements.LongText(152), "elsewhere, as before");
        }

        private static PluginLog Log() => new(System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests"), false);

        private sealed class Recorder : IAccessibilityOutputService
        {
            public List<string> Said { get; } = new();

            public string BackendName => "test";

            public void Speak(string text, bool interrupt = false) => this.Said.Add(text);

            public void Urge(string text, int holdMs = 1500, bool yieldsToMoves = false) => this.Said.Add(text);

            public void Repeat()
            {
            }

            public void Stop()
            {
            }

            public void Dispose()
            {
            }
        }
    }
}
