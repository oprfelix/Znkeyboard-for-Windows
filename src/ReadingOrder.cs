using System;
using System.Collections.Generic;
using System.Linq;

namespace ZnKeyboard;

/// <summary>A recognised line's place in the image, in pixels with y growing downward.</summary>
public readonly record struct TextBox2D(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public double Bottom => Top + Height;
    public double Middle => Top + Height / 2;
}

/// <summary>
/// Reads text set in columns (a paper, a newspaper, a web page) one column at a time, as on the Mac.
/// Tables, chats, forms and anything that isn't clearly columns of running text are left alone.
/// Heights are Windows OCR's, which fit the letters tightly.
/// </summary>
public static class ReadingOrder
{
    /// <summary>Fewer lines than this say too little to tell a column from a few cells.</summary>
    private const int MinColumnLines = 3;

    /// <summary>Indices into <paramref name="boxes"/> column by column, or null when there are no columns.</summary>
    public static List<int>? Columns(IReadOnlyList<TextBox2D> boxes)
    {
        var all = Enumerable.Range(0, boxes.Count).ToList();
        // A heading, caption or paragraph across the gap between columns splits the page into bands:
        // what is above it is read before it, whole columns at a time.
        var spanning = all.Where(i => Spans(boxes[i], boxes)).OrderBy(i => boxes[i].Middle).ToList();
        var rest = all.Except(spanning).ToList();
        var order = new List<int>();
        var found = false;
        foreach (var line in spanning.Select(i => (int?)i).Append(null))
        {
            var limit = line is { } index ? boxes[index].Middle : double.PositiveInfinity;
            var band = rest.Where(i => boxes[i].Middle < limit).ToList();
            rest = rest.Except(band).ToList();
            if (SplitColumns(band, boxes) is { } columns)
            {
                found = true;
                foreach (var column in columns) order.AddRange(Rows(column, boxes));
            }
            else
            {
                order.AddRange(Rows(band, boxes));
            }
            if (line is { } across) order.Add(across);
        }
        order.AddRange(Rows(rest, boxes));
        return found ? order : null;
    }

    /// <summary>Higher lines first, then left to right.</summary>
    private static List<int> Rows(IEnumerable<int> indices, IReadOnlyList<TextBox2D> boxes)
    {
        var rows = new List<List<int>>();
        foreach (var index in indices.OrderBy(i => boxes[i].Middle))
        {
            if (rows.Count > 0 && SameRow(boxes[rows[^1][0]], boxes[index])) rows[^1].Add(index);
            else rows.Add([index]);
        }
        return rows.SelectMany(row => row.OrderBy(i => boxes[i].Left)).ToList();
    }

    private static bool SameRow(TextBox2D a, TextBox2D b) => Math.Abs(a.Middle - b.Middle) <= Math.Min(a.Height, b.Height) / 2;

    /// <summary>Whether <paramref name="box"/> runs across the gap between two boxes that sit side by side elsewhere.</summary>
    private static bool Spans(TextBox2D box, IReadOnlyList<TextBox2D> boxes) =>
        boxes.Any(left => left.Right < box.Right && left.Right > box.Left
            && boxes.Any(right => right.Left > left.Right && right.Left > box.Left && right.Left < box.Right && SameRow(left, right)));

    /// <summary>The columns from left to right, or null unless every one of them is running text.</summary>
    private static List<List<int>>? SplitColumns(List<int> indices, IReadOnlyList<TextBox2D> boxes)
    {
        if (indices.Count < MinColumnLines * 2) return null;
        var height = Median(indices.Select(i => boxes[i].Height));
        var columns = new List<List<int>>();
        var right = double.NegativeInfinity;
        foreach (var index in indices.OrderBy(i => boxes[i].Left))
        {
            if (boxes[index].Left > right + height * 0.9) columns.Add([index]); else columns[^1].Add(index);
            right = Math.Max(right, boxes[index].Right);
        }
        if (columns.Count < 2 || !columns.All(c => IsRunningText(c.Select(i => boxes[i]).ToList(), height))) return null;
        // Side by side, not one after the other as the two sides of a chat are.
        var smallest = columns.MinBy(c => c.Count)!;
        var others = indices.Except(smallest).ToList();
        double top = others.Min(i => boxes[i].Top), bottom = others.Max(i => boxes[i].Bottom);
        if (smallest.Count(i => boxes[i].Middle > top && boxes[i].Middle < bottom) * 2 < smallest.Count) return null;
        return columns.All(c => IsUnbroken(c, indices, boxes)) ? columns : null;
    }

    /// <summary>
    /// Lines long enough for sentences, mostly filling their column and set close together, unlike the
    /// short, uneven and widely spaced cells of a table.
    /// </summary>
    private static bool IsRunningText(List<TextBox2D> lines, double height)
    {
        if (lines.Count < MinColumnLines) return false;
        var width = lines.Max(l => l.Right) - lines.Min(l => l.Left);
        if (width < height * 9 || lines.Count(l => l.Width >= width * 0.7) * 2 <= lines.Count) return false;
        var middles = lines.Select(l => l.Middle).Order().ToList();
        return Median(middles.Skip(1).Zip(middles, (lower, upper) => lower - upper)) <= height * 2.3;
    }

    /// <summary>
    /// Whether a column's lines mostly follow each other without the other side cutting in: chat
    /// bubbles leave a gap where the other person speaks.
    /// </summary>
    private static bool IsUnbroken(List<int> column, List<int> all, IReadOnlyList<TextBox2D> boxes)
    {
        var own = column.Select(i => boxes[i]).OrderBy(b => b.Middle).ToList();
        var others = all.Except(column).ToList();
        var gaps = own.Zip(own.Skip(1)).Count(pair =>
        {
            var gap = pair.Second.Middle - pair.First.Middle;
            return gap > pair.First.Height * 3 && others.Any(i =>
                boxes[i].Middle > pair.First.Middle + gap * 0.25 && boxes[i].Middle < pair.First.Middle + gap * 0.75);
        });
        return gaps * 4 <= own.Count;
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        return sorted.Count == 0 ? 0 : sorted[sorted.Count / 2];
    }
}
