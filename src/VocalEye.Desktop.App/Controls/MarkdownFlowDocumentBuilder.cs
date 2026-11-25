using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MdBlock = Markdig.Syntax.Block;
using MdInline = Markdig.Syntax.Inlines.Inline;
using MdTable = Markdig.Extensions.Tables.Table;
using MdTableCell = Markdig.Extensions.Tables.TableCell;
using MdTableRow = Markdig.Extensions.Tables.TableRow;
using WpfTable = System.Windows.Documents.Table;
using WpfTableCell = System.Windows.Documents.TableCell;
using WpfTableRow = System.Windows.Documents.TableRow;

namespace VocalEye.Desktop.App.Controls;

/// <summary>Brushes the Markdown renderer needs. They come from the current theme, so a theme switch rebuilds the view.</summary>
public sealed record MarkdownTheme(
    Brush Foreground,
    Brush CodeBackground,
    Brush CodeForeground,
    Brush LinkForeground,
    Brush QuoteBar,
    Brush CodeHeaderBackground,
    Brush BlockBorder,
    Brush Muted,
    Brush Caret);

/// <summary>
/// Converts Markdown (parsed by Markdig) into a WPF <see cref="FlowDocument"/>: headings, paragraphs, bold / italic /
/// strikethrough, lists, tables, quotes, links, inline code, and fenced code blocks with a header (language + Copy).
/// Images are shown as their alt text (nothing is fetched). Raw HTML is shown as plain text.
/// </summary>
public static class MarkdownFlowDocumentBuilder
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseEmphasisExtras()
        .UseAutoLinks()
        .UsePipeTables()
        .Build();

    private static readonly FontFamily Mono = new("Cascadia Mono, Consolas, Courier New");
    private const double BodyLineHeight = 22;

    public static FlowDocument Build(string? markdown, MarkdownTheme theme) => Build(markdown, theme, showCaret: false, out _);

    /// <param name="showCaret">Adds a "▍" at the end of the text (the streaming cursor); <paramref name="caretRun"/> lets the viewer blink it.</param>
    public static FlowDocument Build(string? markdown, MarkdownTheme theme, bool showCaret, out Run? caretRun)
    {
        caretRun = null;
        var doc = new FlowDocument
        {
            PagePadding = new Thickness(0),
            Foreground = theme.Foreground,
            Background = Brushes.Transparent,
            ColumnWidth = double.PositiveInfinity,
            TextAlignment = TextAlignment.Left
        };

        if (string.IsNullOrEmpty(markdown)) return doc;

        var parsed = Markdown.Parse(markdown, Pipeline);
        foreach (var block in parsed) AddBlock(doc.Blocks, block, theme);

        if (showCaret) caretRun = AppendCaret(doc, theme);
        return doc;
    }

    // ───────────────────────── Blocks ─────────────────────────

    private static void AddBlock(BlockCollection target, MdBlock block, MarkdownTheme theme)
    {
        switch (block)
        {
            case HeadingBlock h:
            {
                var p = new Paragraph { FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 14, 0, 6) };
                p.FontSize = h.Level switch { 1 => 24, 2 => 20, 3 => 17, _ => 15 };
                AddInlines(p.Inlines, h.Inline, theme);
                target.Add(p);
                break;
            }
            case ParagraphBlock pb:
            {
                var p = new Paragraph
                {
                    Margin = new Thickness(0, 0, 0, 10),
                    LineHeight = BodyLineHeight,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight
                };
                AddInlines(p.Inlines, pb.Inline, theme);
                target.Add(p);
                break;
            }
            case ListBlock lb:
            {
                var list = new List
                {
                    MarkerStyle = lb.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
                    Margin = new Thickness(0, 0, 0, 10),
                    Padding = new Thickness(24, 0, 0, 0)
                };
                foreach (var item in lb.OfType<ListItemBlock>())
                {
                    var li = new ListItem();
                    foreach (var child in item) AddBlock(li.Blocks, child, theme);
                    foreach (var p in li.Blocks.OfType<Paragraph>()) p.Margin = new Thickness(0, 0, 0, 4);
                    list.ListItems.Add(li);
                }
                target.Add(list);
                break;
            }
            case CodeBlock cb: // includes FencedCodeBlock
            {
                var code = cb.Lines.ToString().TrimEnd('\r', '\n');
                var label = CodeFence.LabelFor((cb as FencedCodeBlock)?.Info);
                target.Add(CodeBlockUi(code, label, theme));
                break;
            }
            case QuoteBlock qb:
            {
                var section = new Section
                {
                    BorderBrush = theme.QuoteBar,
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    Padding = new Thickness(14, 0, 0, 0),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                foreach (var child in qb) AddBlock(section.Blocks, child, theme);
                target.Add(section);
                break;
            }
            case ThematicBreakBlock:
                target.Add(new BlockUIContainer(new Separator { Margin = new Thickness(0, 8, 0, 12), Background = theme.BlockBorder }));
                break;
            case MdTable table:
                target.Add(BuildTable(table, theme));
                break;
            case LeafBlock leaf: // HtmlBlock and anything else: show as text
            {
                var p = new Paragraph { Margin = new Thickness(0, 0, 0, 10) };
                if (leaf.Inline is not null) AddInlines(p.Inlines, leaf.Inline, theme);
                else p.Inlines.Add(new Run(leaf.Lines.ToString()));
                target.Add(p);
                break;
            }
            case ContainerBlock container:
                foreach (var child in container) AddBlock(target, child, theme);
                break;
        }
    }

    /// <summary>A fenced code block: a rounded box with a header (language label and a Copy button) above selectable code.</summary>
    private static BlockUIContainer CodeBlockUi(string code, string label, MarkdownTheme theme)
    {
        var copy = new Button
        {
            Content = "\uE8C8", // Copy glyph (Segoe Fluent Icons / MDL2 Assets)
            Width = 28,
            Height = 28,
            FontSize = 13,
            ToolTip = "Copy code",
            Style = Application.Current?.TryFindResource("IconButton") as Style
        };
        AutomationProperties.SetName(copy, "Copy code");
        copy.Click += (_, _) => CopyWithFeedback(copy, code);

        var headerGrid = new Grid { Height = 34 };
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = new TextBlock
        {
            Text = label, FontSize = 12, Foreground = theme.Muted,
            Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(copy, 1);
        copy.Margin = new Thickness(0, 0, 4, 0);
        headerGrid.Children.Add(title);
        headerGrid.Children.Add(copy);

        var body = new TextBox
        {
            Text = code,
            IsReadOnly = true,
            AcceptsReturn = true,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = theme.CodeForeground,
            FontFamily = Mono,
            FontSize = 13,
            TextWrapping = TextWrapping.NoWrap,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(14, 10, 14, 12)
        };
        AutomationProperties.SetName(body, $"{label} code");

        var stack = new StackPanel();
        stack.Children.Add(new Border { Background = theme.CodeHeaderBackground, CornerRadius = new CornerRadius(9, 9, 0, 0), Child = headerGrid });
        stack.Children.Add(body);

        return new BlockUIContainer(new Border
        {
            Background = theme.CodeBackground,
            BorderBrush = theme.BlockBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 6, 0, 14),
            Child = stack
        });
    }

    private static void CopyWithFeedback(Button button, string code)
    {
        try { Clipboard.SetText(code); }
        catch (COMException) { return; } // the clipboard was busy; the code is still on screen

        var original = button.Content;
        button.Content = "\uE73E"; // check mark
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            button.Content = original;
        };
        timer.Start();
    }

    private static WpfTable BuildTable(MdTable table, MarkdownTheme theme)
    {
        var rows = table.OfType<MdTableRow>().ToList();
        var columnCount = Math.Max(table.ColumnDefinitions.Count, rows.Count == 0 ? 0 : rows.Max(r => r.Count));

        var wpf = new WpfTable
        {
            CellSpacing = 0,
            Margin = new Thickness(0, 4, 0, 14),
            BorderBrush = theme.BlockBorder,
            BorderThickness = new Thickness(1, 1, 0, 0)
        };
        for (var i = 0; i < columnCount; i++) wpf.Columns.Add(new TableColumn());

        var group = new TableRowGroup();
        foreach (var row in rows)
        {
            var wpfRow = new WpfTableRow();
            if (row.IsHeader)
            {
                wpfRow.Background = theme.CodeHeaderBackground;
                wpfRow.FontWeight = FontWeights.SemiBold;
            }

            var column = 0;
            foreach (var cell in row.OfType<MdTableCell>())
            {
                var wpfCell = new WpfTableCell
                {
                    Padding = new Thickness(10, 6, 10, 6),
                    BorderBrush = theme.BlockBorder,
                    BorderThickness = new Thickness(0, 0, 1, 1)
                };
                foreach (var child in cell) AddBlock(wpfCell.Blocks, child, theme);
                foreach (var p in wpfCell.Blocks.OfType<Paragraph>()) { p.Margin = new Thickness(0); p.LineHeight = double.NaN; }

                if (column < table.ColumnDefinitions.Count)
                {
                    wpfCell.TextAlignment = table.ColumnDefinitions[column].Alignment switch
                    {
                        Markdig.Extensions.Tables.TableColumnAlign.Center => TextAlignment.Center,
                        Markdig.Extensions.Tables.TableColumnAlign.Right => TextAlignment.Right,
                        _ => TextAlignment.Left
                    };
                }
                wpfRow.Cells.Add(wpfCell);
                column++;
            }
            group.Rows.Add(wpfRow);
        }
        wpf.RowGroups.Add(group);
        return wpf;
    }

    // ───────────────────────── Streaming caret ─────────────────────────

    private static Run AppendCaret(FlowDocument doc, MarkdownTheme theme)
    {
        var caret = new Run("▍") { Foreground = theme.Caret };
        var paragraph = LastParagraph(doc.Blocks.LastBlock);
        if (paragraph is null) doc.Blocks.Add(new Paragraph(caret) { Margin = new Thickness(0) });
        else paragraph.Inlines.Add(caret);
        return caret;
    }

    private static Paragraph? LastParagraph(System.Windows.Documents.Block? block) => block switch
    {
        Paragraph p => p,
        List l => LastParagraph(l.ListItems.LastListItem?.Blocks.LastBlock),
        Section s => LastParagraph(s.Blocks.LastBlock),
        _ => null // code blocks and tables: the caret goes on a new line below them
    };

    // ───────────────────────── Inlines ─────────────────────────

    private static void AddInlines(InlineCollection target, ContainerInline? container, MarkdownTheme theme)
    {
        if (container is null) return;
        foreach (var inline in container) AddInline(target, inline, theme);
    }

    private static void AddInline(InlineCollection target, MdInline inline, MarkdownTheme theme)
    {
        switch (inline)
        {
            case LiteralInline lit:
                target.Add(new Run(lit.Content.ToString()));
                break;

            case CodeInline code:
                target.Add(new Run(code.Content)
                {
                    FontFamily = Mono,
                    FontSize = 13,
                    Foreground = theme.CodeForeground,
                    Background = theme.CodeBackground
                });
                break;

            case LineBreakInline lb:
                if (lb.IsHard) target.Add(new LineBreak()); else target.Add(new Run(" "));
                break;

            case EmphasisInline em:
            {
                Span span = em.DelimiterChar == '~' ? new Span { TextDecorations = TextDecorations.Strikethrough }
                    : em.DelimiterCount >= 2 ? new Bold()
                    : new Italic();
                AddInlines(span.Inlines, em, theme);
                target.Add(span);
                break;
            }

            case LinkInline link when link.IsImage:
                // Never fetch remote images; show the alt text instead.
                AddInlines(target, link, theme);
                break;

            case LinkInline link:
            {
                var run = new Span();
                AddInlines(run.Inlines, link, theme);
                if (TryGetSafeUri(link.Url, out var uri))
                {
                    var hyperlink = new Hyperlink { NavigateUri = uri, Foreground = theme.LinkForeground, ToolTip = uri.ToString() };
                    hyperlink.Inlines.Add(run);
                    target.Add(hyperlink);
                }
                else target.Add(run); // unsafe/relative link: plain text, not clickable
                break;
            }

            case AutolinkInline auto:
            {
                if (TryGetSafeUri(auto.Url, out var uri))
                    target.Add(new Hyperlink(new Run(auto.Url)) { NavigateUri = uri, Foreground = theme.LinkForeground });
                else target.Add(new Run(auto.Url));
                break;
            }

            case HtmlInline html:
                target.Add(new Run(html.Tag));
                break;

            case ContainerInline container:
                AddInlines(target, container, theme);
                break;
        }
    }

    /// <summary>Link policy: only absolute http, https and mailto URLs are clickable.</summary>
    public static bool TryGetSafeUri(string? url, out Uri uri)
    {
        uri = null!;
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var parsed)) return false;
        if (parsed.Scheme is not ("http" or "https" or "mailto")) return false;
        uri = parsed;
        return true;
    }
}
