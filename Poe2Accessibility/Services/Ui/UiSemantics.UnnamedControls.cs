namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>Controls nothing names: said by their picture's file name, and described in the log so the window can be fixed from it.</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>The siblings of a control compared for its picture's stem; a longer list is a page of rows, not a widget's neighbours.</summary>
        private const int MaxSiblingsCompared = 24;

        private readonly HashSet<string> namedFromArt = new(StringComparer.Ordinal);

        /// <summary>Where interface faults are kept (debug/ui-findings.log); none in the tests.</summary>
        public UiFindings? Findings { get; set; }

        /// <summary>Logs the controls named from their art (the log keeps what the player heard, to be fixed with a real name).</summary>
        public Action<string>? ArtLog { get; set; }

        /// <summary>The words of the picture of a control nothing else names, said as the picture's file name; empty when none gives words.</summary>
        private string ArtFileName(in UiElementReader.ElementInfo info)
        {
            var own = new List<string>();
            this.CollectArt(info, ArtSearchDepth, own);
            if (own.Count == 0 || ArtWords.Pick(own, this.SiblingArt(info)) is not { } name)
            {
                return string.Empty;
            }

            if (this.namedFromArt.Count > UnnamedFocus.MaxLogged)
            {
                this.namedFromArt.Clear();
            }

            var known = Announcements.PictureControl(name.Stem);
            if (this.namedFromArt.Add($"{info.Address.ToInt64():X}:{name.Stem}") && known == null)
            {
                this.ArtLog?.Invoke($"{UnnamedFocus.ArtPrefix} {name.Stem} -> {name.Words} (0x{info.Address.ToInt64():X})");
                var address = info.Address;
                this.Findings?.Record(UnnamedFocus.ArtKind, this.FindingSignature(address, IntPtr.Zero) + " " + name.Stem, name.Words, $"art={name.Stem}", () => this.Surroundings(address));
            }

            return known ?? Announcements.ControlFromArt(name.Words);
        }

        /// <summary>
        ///     The name of a picture the mod knows (<see cref="Announcements.PictureControl"/>), whatever its siblings show; empty
        ///     when none. The mission map's twelve hire pins all draw `worldmaphirebutton…`, so the pick by art dropped it as a
        ///     shared frame and the empty-slot guess said "Vacío, botón" (audit 2026-12-14).
        /// </summary>
        private string KnownPicture(in UiElementReader.ElementInfo info)
        {
            var own = new List<string>();
            this.CollectArt(info, ArtSearchDepth, own);
            return own.Select(key => Announcements.PictureControl(ArtWords.Stem(key))).FirstOrDefault(known => known != null) ?? string.Empty;
        }

        private List<IReadOnlyList<string>> SiblingArt(in UiElementReader.ElementInfo info)
        {
            var siblings = new List<IReadOnlyList<string>>();
            if (!this.elements.TryReadElement(info.Raw.ParentPtr, out var parent))
            {
                return siblings;
            }

            foreach (var child in this.elements.ReadChildren(parent))
            {
                if (child == info.Address || siblings.Count >= MaxSiblingsCompared || !this.elements.TryReadElement(child, out var sibling) || !sibling.IsVisibleFlag)
                {
                    continue;
                }

                var keys = new List<string>();
                this.CollectArt(sibling, ArtSearchDepth, keys);
                siblings.Add(keys);
            }

            return siblings;
        }

        /// <summary>A line to log for a focus read without a name: where it sits and which pictures it shows (see <see cref="UnnamedFocus"/>).</summary>
        public string UnnamedDetails(IntPtr address, UiRole role, IntPtr layer)
        {
            if (!this.elements.TryReadElement(address, out var info))
            {
                return string.Empty;
            }

            var art = new List<string>();
            this.CollectArt(info, ArtSearchDepth, art);
            var layerName = this.elements.TryReadElement(layer, out var layerInfo) ? layerInfo.Name : string.Empty;
            return UnnamedFocus.Details(
                role.ToString(),
                this.elements.ReadAncestors(info, UnnamedFocus.MaxAncestors).Select(ancestor => ancestor.Name).ToList(),
                art.Select(ArtWords.Stem).Distinct().ToList(),
                this.elements.ReadChildren(info).Length,
                layerName);
        }

        /// <summary>
        ///     Where a control sits, the same in every session: the layer's name, then each ancestor's name and the child index
        ///     that leads down to it (addresses change on every start, and most ancestors have no name).
        /// </summary>
        public string FindingSignature(IntPtr address, IntPtr layer)
        {
            if (!this.elements.TryReadElement(address, out var info))
            {
                return string.Empty;
            }

            var steps = new List<string>();
            var child = info;
            foreach (var parent in this.elements.ReadAncestors(info, UnnamedFocus.SignatureHops))
            {
                steps.Add($"{child.Name}#{Array.IndexOf(this.elements.ReadChildren(parent), child.Address)}");
                child = parent;
            }

            steps.Reverse();
            var layerName = layer != IntPtr.Zero && this.elements.TryReadElement(layer, out var layerInfo) ? layerInfo.Name : string.Empty;
            return $"{layerName}|{child.Name}/{string.Join("/", steps)}";
        }

        /// <summary>
        ///     The visible elements around a control, a few levels up from it: what a caption beside it, a picture before it or
        ///     a title above it would be found in. One line each: child path, name, "I" for an interactive one, text, picture.
        /// </summary>
        public IReadOnlyList<string> Surroundings(IntPtr address, int levelsUp = UnnamedFocus.SurroundingLevels, int depth = UnnamedFocus.SurroundingDepth, int maxLines = UnnamedFocus.MaxSurroundingLines)
        {
            var lines = new List<string>();
            if (!this.elements.TryReadElement(address, out var info))
            {
                return lines;
            }

            var ancestors = this.elements.ReadAncestors(info, levelsUp);
            var top = ancestors.Count > 0 ? ancestors[^1] : info;
            this.DescribeTree(top, string.Empty, address, depth + levelsUp, maxLines, lines);
            return lines;
        }

        /// <summary>
        ///     Every visible control under a panel as the focus would read it, and those read without a real name (see
        ///     <see cref="UnnamedFocus.Kind"/>): the audit dev command, run on each panel opened by an unattended test. It stops
        ///     at <see cref="UnnamedFocus.AuditBudgetMs"/>: the passive tree's 5,500 nodes, each read as the focus reads one,
        ///     held the mod's loop for over a minute (2026-12-13; the owner heard the mod as closed).
        /// </summary>
        public (int Controls, List<(IntPtr Address, AccessibleUiNode Node, string Kind)> Faults, bool Complete) Audit(IntPtr panel, int maxNodes = UnnamedFocus.MaxAuditNodes)
        {
            var faults = new List<(IntPtr, AccessibleUiNode, string)>();
            var controls = 0;
            var visited = 0;
            var pending = new Stack<IntPtr>();
            pending.Push(panel);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (pending.Count > 0 && visited++ < maxNodes && clock.ElapsedMilliseconds < UnnamedFocus.AuditBudgetMs)
            {
                if (!this.elements.TryReadElement(pending.Pop(), out var info) || !info.IsVisibleFlag)
                {
                    continue;
                }

                if (info.HasFlagBit(GameLayout.Element.InteractiveFlagBit) && this.Describe(info.Address) is { IsVisible: true } node)
                {
                    controls++;
                    if (UnnamedFocus.Kind(node.Text, node.Value, node.Tooltip.Count, node.IsEmptyCell, node.Role, node.NamedByControlId && !UiSemantics.HasKnownName(node.Name), node.GuessedEmpty) is { } kind)
                    {
                        faults.Add((info.Address, node, kind));
                    }
                }

                var children = this.elements.ReadChildren(info);
                if (children.Length > UnnamedFocus.MaxAuditFanOut)
                {
                    continue; // the passive tree's 1,671 nodes: their own reader names each, and only under the focus
                }

                for (var i = children.Length - 1; i >= 0; i--)
                {
                    pending.Push(children[i]);
                }
            }

            this.ForgetFocusMemos(); // what the audit read was no focus of the player's
            return (controls, faults, pending.Count == 0);
        }

        private void DescribeTree(in UiElementReader.ElementInfo node, string path, IntPtr marked, int depth, int maxLines, List<string> lines)
        {
            if (lines.Count >= maxLines || !node.IsVisibleFlag)
            {
                return;
            }

            var text = this.elements.TryReadSpokenText(node.Address, out var spoken) ? spoken : string.Empty;
            var art = this.elements.ReadTextureKey(node) is { } key ? ArtWords.Stem(key) : string.Empty;
            lines.Add(UnnamedFocus.TreeLine(path, node.Name, node.HasFlagBit(GameLayout.Element.InteractiveFlagBit), text, art, node.Address == marked));
            if (depth <= 0)
            {
                return;
            }

            var children = this.elements.ReadChildren(node);
            for (var i = 0; i < children.Length && lines.Count < maxLines; i++)
            {
                if (this.elements.TryReadElement(children[i], out var child))
                {
                    this.DescribeTree(child, path.Length == 0 ? i.ToString(System.Globalization.CultureInfo.InvariantCulture) : $"{path},{i}", marked, depth - 1, maxLines, lines);
                }
            }
        }
    }
}
