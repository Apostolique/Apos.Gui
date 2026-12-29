# Custom components

This guide will show you how to make your own components. The built-in ones are made the same way, so anything they do, yours can do too.

Most games end up with components that the library can't guess: a health bar made of hearts, an inventory slot, a dial. A [look](../looks/README.md) is enough to restyle a built-in one. For anything that behaves differently, write a component.

## A knob

Let's say you want a dial that turns when you drag it up and down, or with left and right while it has focus. The full code is in the example's [Knob.cs](https://github.com/Apostolique/Apos.Gui/blob/main/Example/Game/Knob.cs).

![Two knobs turned to different values, the second one with the focus border](knob.png)

A component is a class that extends `Component`, with a `Put` method that your UI code calls:

```csharp
public class Knob(long id) : Component(id) {
    public float Value { get; set; }
    public bool Changed => _synced.Changed;
    public Interaction Interaction { get; } = new() { KeepsDrag = true };
    public override bool IsFocusable { get; set; } = true;

    public static Knob Put(ref float value, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
        Knob k = IMGUI.Put(id, isAbsoluteId, file, id => new Knob(id));
        k.Value = k._synced.Sync(ref value, k.Value, k.IsFocused);
        return k;
    }

    private SyncedValue<float> _synced;
}
```

`IMGUI.Put` finds the knob from last frame, or creates it with the function you give it the first time, then adds it to the current parent. Forward `id`, `isAbsoluteId` and `file` as they are. [Identity](../identity/README.md) explains what they do.

`SyncedValue` gives the `ref` value the same rule as the built-in components, where whichever changed last wins. Store what `Sync` returns as is. If `Value` clamped it, the difference would count as a change from the player.

## Input

`UpdateInput` runs once per frame, before your UI code. `Interaction` does the work for the mouse, touch and the focus button: hover, press, click, drag, capturing the pointer while pressed, and giving focus.

```csharp
public override void UpdateInput(GameTime gameTime) {
    Interaction.UpdateInput(this);

    if (Interaction.Pressed && Interaction.Source != InteractionSource.Button) {
        Value = MathHelper.Clamp(Value - Interaction.Delta.Y / 200f, 0f, 1f);
    }
    if (IsFocused && !IMGUI.IsInDisabled(this)) {
        if (Root.Bindings.MoveLeft.Pressed()) Value = MathHelper.Clamp(Value - 0.05f, 0f, 1f);
        if (Root.Bindings.MoveRight.Pressed()) Value = MathHelper.Clamp(Value + 0.05f, 0f, 1f);
    }
}
```

Components get `UpdateInput` from the top of the draw order down, so the one drawn on top gets the mouse first. Reading the UI's `Bindings` through `Root` keeps your component working in [split screen](../input/README.md#split-screen). Consuming `MoveLeft` and `MoveRight` here is what stops them from also moving the focus.

`Interaction` already does nothing while the knob is [disabled](../components/README.md#disabled-components). A disabled component can still have the focus though, so check `IMGUI.IsInDisabled` before you read the keys yourself.

### Dragging

A touch that turns into a drag goes to the closest parent that scrolls in that direction, and your component's press gets canceled. The knob uses its drags to turn, so it keeps them:

```csharp
public Interaction Interaction { get; } = new() { KeepsDrag = true };
```

A parent can take over a drag too, by overriding `TakeDrag`. It gets how far the finger or the mouse moved and returns the `Interaction` that takes the drag, or null to leave it alone. With `UsesMouse` off on that interaction, it only gets touches. Here's a tray that moves sideways, even when the drag starts on a button inside it:

```csharp
public class Tray(long id) : ListParent(id) {
    public Interaction Drag { get; } = new() { GrabsFocus = false, UsesFocusButton = false };

    public override Interaction? TakeDrag(Vector2 drag, bool evenAtEnd) {
        return MathF.Abs(drag.X) > MathF.Abs(drag.Y) ? Drag : null;
    }
    public override void UpdateInput(GameTime gameTime) {
        base.UpdateInput(gameTime);
        Drag.UpdateInput(this);
        if (Drag.Pressed) Move(Drag.Delta.X);
    }
}
```

The component that got pressed and its parents get asked from the closest one up, until one returns an interaction. A popup or a floating window is the last one asked, so a drag inside it doesn't move what's behind it. Everyone gets asked with `evenAtEnd` at false first. A parent that's at the end of what it scrolls returns null then, so that one around it can have the drag. When nobody took it, they get asked again with true.

### Presses that close something

A press only gets consumed for the current frame. If your component goes away when something is pressed, `Root.ConsumeUntilReleased(Root.Bindings.Back)` keeps the rest of that press from reaching your game.

## Size and drawing

`UpdatePrefSize` says how big the component would like to be. The parent then sets `X`, `Y`, `Width` and `Height`, which might not be what it asked for.

Some components want a size that depends on the size they get, like text that wraps: a narrower width means more lines, so a taller component. Those can call `Root.InvalidateLayout()` when their width changes, and the UI lays out again in the same frame. `Paragraph` does that.

```csharp
public override void UpdatePrefSize(GameTime gameTime) {
    PrefWidth = 70f;
    PrefHeight = 70f;
}

public override void Draw(GameTime gameTime) {
    Vector2 center = XY + Size / 2f;
    float radius = MathF.Min(Width, Height) / 2f;
    GuiHelper.ShapeBatch.BorderCircle(center, radius, IsFocused ? Theme.Focus : Theme.Border, Theme.BorderThickness);
    // ...
}
```

Reading `Theme` makes the component match the rest of the UI. Adding a `Look` property like the built-in components have lets games restyle it without subclassing.

## Components with children

For a component that holds others, extend `SingleParent` for one child or `ListParent` for any number. Here's a card with a background and some padding:

```csharp
public class Card(long id) : SingleParent(id) {
    public float Padding { get; set; } = 10f;

    public override void UpdatePrefSize(GameTime gameTime) {
        base.UpdatePrefSize(gameTime);
        PrefWidth += Padding * 2f;
        PrefHeight += Padding * 2f;
    }
    public override void UpdateLayout(GameTime gameTime) {
        if (Child != null) {
            Child.Bounds = new RectangleF(X + Padding, Y + Padding, Width - Padding * 2f, Height - Padding * 2f);
            LayoutChild(gameTime);
        }
    }
    public override void Draw(GameTime gameTime) {
        GuiHelper.ShapeBatch.FillRectangle(XY, Size, Theme.Panel, Theme.Rounding);
        base.Draw(gameTime);
    }

    public static Card Push([CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
        return IMGUI.Push(id, isAbsoluteId, file, id => new Card(id), maxChildren: 1);
    }
}
```

`IMGUI.Push` is `IMGUI.Put` that also makes the component the current parent. With `maxChildren: 1` it pops itself after its child, so it's used like a button:

```csharp
Card.Push();
Label.Put("Inside the card");
```

![A label on a dark rounded card](card.png)

`LayoutChild` sets the child's clip and lays out its own children. The clip comes from the parent's `ContentClip`, which is the parent's own clip unless [`ClipChildren`](../layout/README.md#clipping) is off. `base.Draw` and `base.UpdateInput` go through the children. If you override one to go through them yourself, call `DrawChild` and `UpdateChildInput` instead of the child's own `Draw` and `UpdateInput`. They handle a child that has a [`DrawOffset` or an `Opacity`](../looks/README.md#moving-and-fading-a-group).

Inside a group with a `DrawOffset`, a component has its real position everywhere except in `Draw`, where it's moved to where it shows. So compute what you draw from `X`, `Y` and `Clip` each time, instead of saving positions during the layout. `Root.Mouse` and `Root.ToUI` already take the offset out in `UpdateInput`.

For a parent with no limit, add a `Pop` method that calls `GuiHelper.CurrentIMGUI.Pop()`.

A `ListParent` keeps its children in `_children`, in the order they were put. `StackPanel` is a good example of a `ListParent` that arranges them.

## Testing

A component can be tested without a window. [Testing](../testing/README.md) shows how.
