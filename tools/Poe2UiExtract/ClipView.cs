using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>
///     A clip an AnimationController defines as a span of another (<c>view_of = "combo_01"</c>, <c>view_name = "holy_combo_01"</c>,
///     <c>view_begin</c> / <c>view_end</c> in ms): it plays the source's frames and events in that span, less the event kinds it
///     excludes (docs/research/dodge-timing.md, "Untimed boss attacks").
/// </summary>
internal sealed record ClipView(string Name, string Source, int Begin, int? End, bool KeepsNamedEvents)
{
    /// <summary>The event kind of "contact" and every named event (StandardEventType).</summary>
    private const string NamedEvents = "\"StandardEvent\"";

    private static readonly Regex Setting = new(@"^\s*(view_\w+)\s*=\s*(.+?)\s*$", RegexOptions.Compiled | RegexOptions.Multiline);

    /// <summary>The views of an AnimationController's text, in order; a view with no name or source is left out.</summary>
    public static List<ClipView> Parse(string controller)
    {
        var views = new List<ClipView>();
        string? source = null, name = null;
        int begin = 0;
        int? end = null;
        var keeps = true;
        void Close()
        {
            if (source != null && name != null)
            {
                views.Add(new ClipView(name, source, begin, end, keeps));
            }

            (source, name, begin, end, keeps) = (null, null, 0, null, true);
        }

        foreach (Match match in Setting.Matches(controller))
        {
            var value = match.Groups[2].Value;
            switch (match.Groups[1].Value)
            {
                case "view_of":
                    Close();
                    source = value.Trim('"').ToLowerInvariant();
                    break;
                case "view_name":
                    name = value.Trim('"').ToLowerInvariant();
                    break;
                case "view_begin" when int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ms):
                    begin = ms;
                    break;
                case "view_end" when int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ms):
                    end = ms;
                    break;
                case "view_exclude_event" when value == NamedEvents:
                    keeps = false;
                    break;
            }
        }

        Close();
        return views;
    }

    /// <summary>A time of the source clip (ms) as a time of this view, or null outside its span.</summary>
    public int? Map(double sourceMs) => sourceMs >= this.Begin && (this.End is not { } end || sourceMs <= end) ? (int)Math.Round(sourceMs - this.Begin) : null;

    /// <summary>The view's length (ms) from its source's; 0 when the source's is unknown.</summary>
    public int Length(int sourceLength) => sourceLength <= 0 ? 0 : Math.Max(0, Math.Min(this.End ?? sourceLength, sourceLength) - this.Begin);
}
