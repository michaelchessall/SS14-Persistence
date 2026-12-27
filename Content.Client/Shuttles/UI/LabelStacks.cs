using System.Numerics;
using Robust.Client.Graphics;

namespace Content.Client.Shuttles.UI;

/// <summary>
/// Lays out radar / map labels. Labels that would overlap get stacked under the first one,
/// which shows a "+N" badge that can be clicked to list everything in the stack.
/// Add the most important labels first.
/// </summary>
public sealed class LabelStacks
{
    private const int MaxRows = 12;
    private const float Padding = 4f;

    private static readonly Color Backing = new(0.08f, 0.08f, 0.08f, 0.95f);

    private readonly List<Stack> _stacks = new();

    /// <summary>
    /// Used screen space and the stack that owns it, -1 for space nothing can stack under.
    /// </summary>
    private readonly List<(UIBox2 Box, int Owner)> _boxes = new();

    private Vector2 _viewSize;
    private float _badgeWidth;

    private NetEntity? _open;
    private UIBox2? _panel;
    private int _scroll;

    /// <summary>
    /// Call at the start of every draw.
    /// </summary>
    public void Begin(DrawingHandleScreen handle, Font font, Vector2 viewSize)
    {
        _stacks.Clear();
        _boxes.Clear();
        _viewSize = viewSize;
        _badgeWidth = handle.GetDimensions(font, "+999", 1f).X + Padding * 2f;
    }

    public void Close()
    {
        _open = null;
        _panel = null;
    }

    public void Reserve(Vector2 position, Vector2 size)
    {
        _boxes.Add((UIBox2.FromDimensions(position, size), -1));
    }

    /// <summary>
    /// Returns true if the label should be drawn at <paramref name="position"/>,
    /// false if it got stacked under another one.
    /// </summary>
    public bool TryAdd(StackLabel label, out Vector2 position, out int stack)
    {
        position = label.Position;
        stack = -1;

        // Keep room for the badge for labels that are clamped to the right edge.
        if (position.X + label.Size.X <= _viewSize.X)
            position.X = MathF.Max(0f, MathF.Min(position.X, _viewSize.X - label.Size.X - _badgeWidth));

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var box = UIBox2.FromDimensions(position, label.Size + new Vector2(_badgeWidth, 0f));

            if (!TryGetOverlap(box, out var other))
            {
                stack = _stacks.Count;
                _stacks.Add(new Stack(label with { Position = position }, box));
                _boxes.Add((box, stack));
                return true;
            }

            if (other.Owner >= 0)
            {
                _stacks[other.Owner].Hidden.Add(label);
                return false;
            }

            // Blocked by reserved space, so move below it.
            position.Y = other.Box.Bottom;
        }

        return false;
    }

    /// <summary>
    /// Claims extra space for an already added stack, if it's free.
    /// </summary>
    public bool TryAddExtra(Vector2 position, Vector2 size, int stack)
    {
        var box = UIBox2.FromDimensions(position, size);

        if (TryGetOverlap(box, out _))
            return false;

        _boxes.Add((box, stack));
        return true;
    }

    private bool TryGetOverlap(UIBox2 box, out (UIBox2 Box, int Owner) overlap)
    {
        foreach (var other in _boxes)
        {
            if (box.Left < other.Box.Right && box.Right > other.Box.Left &&
                box.Top < other.Box.Bottom && box.Bottom > other.Box.Top)
            {
                overlap = other;
                return true;
            }
        }

        overlap = default;
        return false;
    }

    /// <summary>
    /// Is the position over the open list or a label with a stack.
    /// </summary>
    public bool IsOver(Vector2 position)
    {
        if (_panel?.Contains(position) == true)
            return true;

        foreach (var stack in _stacks)
        {
            if (stack.Hidden.Count > 0 && stack.Box.Contains(position))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Returns true if the click was used up.
    /// </summary>
    public bool Click(Vector2 position)
    {
        if (_panel?.Contains(position) == true)
            return true;

        foreach (var stack in _stacks)
        {
            if (stack.Hidden.Count == 0 || !stack.Box.Contains(position))
                continue;

            if (_open != null && stack.Contains(_open.Value))
            {
                Close();
            }
            else
            {
                _open = stack.Anchor.Key;
                _scroll = 0;
            }

            return true;
        }

        // Clicking away closes the list.
        if (_panel == null)
            return false;

        Close();
        return true;
    }

    /// <summary>
    /// Returns true if the scroll was used on the open list.
    /// </summary>
    public bool Scroll(Vector2 position, float delta)
    {
        if (_panel?.Contains(position) != true)
            return false;

        _scroll = Math.Max(0, _scroll - Math.Sign(delta));
        return true;
    }

    public void DrawBadges(DrawingHandleScreen handle, Font font)
    {
        foreach (var stack in _stacks)
        {
            if (stack.Hidden.Count == 0)
                continue;

            var anchor = stack.Anchor;
            var text = $"+{stack.Hidden.Count}";
            var box = UIBox2.FromDimensions(anchor.Position + new Vector2(anchor.Size.X + Padding, 0f),
                handle.GetDimensions(font, text, 1f) + new Vector2(Padding * 2f, 0f));

            handle.DrawRect(box, Backing);
            handle.DrawRect(box, anchor.Color, false);
            handle.DrawString(font, box.TopLeft + new Vector2(Padding, 0f), text, 1f, anchor.Color);
        }
    }

    /// <summary>
    /// Draws the list for the clicked stack. Call last so it's on top of everything.
    /// </summary>
    public void DrawList(DrawingHandleScreen handle, Font font)
    {
        _panel = null;

        if (_open is not { } open)
            return;

        // The stack's top label can change as things move around.
        var stack = _stacks.Find(s => s.Anchor.Key == open) ?? _stacks.Find(s => s.Contains(open));

        // Nothing left to list, so close it rather than have it pop back up later.
        if (stack == null || stack.Hidden.Count == 0)
        {
            Close();
            return;
        }

        var rows = stack.Hidden.Count + 1;
        var lineHeight = handle.GetDimensions(font, "A", 1f).Y;
        var fits = (int) ((_viewSize.Y - Padding * 2f) / lineHeight) - 1;
        var visible = Math.Max(1, Math.Min(rows, Math.Min(MaxRows, fits)));
        _scroll = Math.Clamp(_scroll, 0, rows - visible);

        var footer = rows > visible ? $"{_scroll + 1}-{_scroll + visible} / {rows}" : null;

        // Measure every row so the width doesn't jump while scrolling.
        var width = handle.GetDimensions(font, stack.Anchor.Text, 1f).X;

        foreach (var label in stack.Hidden)
        {
            width = MathF.Max(width, handle.GetDimensions(font, label.Text, 1f).X);
        }

        var size = new Vector2(width, lineHeight * (visible + (footer == null ? 0 : 1))) + new Vector2(Padding * 2f);
        var position = new Vector2(stack.Box.Left, stack.Box.Bottom);
        position = Vector2.Clamp(position, Vector2.Zero, Vector2.Max(Vector2.Zero, _viewSize - size));
        var panel = UIBox2.FromDimensions(position, size);
        _panel = panel;

        handle.DrawRect(panel, Backing);
        handle.DrawRect(panel, stack.Anchor.Color, false);

        var cursor = position + new Vector2(Padding);

        for (var i = _scroll; i < _scroll + visible; i++)
        {
            var label = i == 0 ? stack.Anchor : stack.Hidden[i - 1];
            handle.DrawString(font, cursor, label.Text, 1f, label.Color.WithAlpha(1f));
            cursor.Y += lineHeight;
        }

        if (footer != null)
            handle.DrawString(font, cursor, footer, 1f, Color.Gray);
    }

    private sealed class Stack(StackLabel anchor, UIBox2 box)
    {
        public readonly StackLabel Anchor = anchor;
        public readonly UIBox2 Box = box;
        public readonly List<StackLabel> Hidden = new();

        public bool Contains(NetEntity key)
        {
            return Anchor.Key == key || Hidden.Exists(l => l.Key == key);
        }
    }
}

public record struct StackLabel(NetEntity Key, string Text, Vector2 Position, Vector2 Size, Color Color);
