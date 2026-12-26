# Looks

This guide will show you how to change the way the built-in components draw.

## Theme

`Theme` holds the colors and sizes that every built-in look reads. It comes with two presets:

```csharp
Theme.UseFilled();  // Filled surfaces, rounded corners and a blue accent. This is the default.
Theme.UseOutline(); // Thin borders on black.
```

![Buttons, checkboxes, radio buttons, a slider and a dropdown with the filled theme](filled.png) ![The same components with the outline theme](outline.png)

You can start from one and change what you want:

```csharp
Theme.UseOutline();
Theme.Accent = new Color(230, 160, 40);
Theme.Rounding = 10f;
```

![The same components with the outline theme, an orange accent and rounder corners](custom-theme.png)

`Surface` fills buttons, boxes, tracks and title bars, and transparent leaves only their borders. `Panel` is behind popups, windows and tooltips. `Accent` is what's on or picked: checkmarks, the filled part of bars, slider thumbs, the selected tab and selected text. `Focus` is the border of the focused component. `Highlight` fades in on hover and press, and `Backdrop` darkens the screen behind a modal popup. Changes show up on the next draw.

## Looks

Each built-in component draws through a look, a function that gets the component and draws it with `GuiHelper.ShapeBatch`. You can replace it for one component:

```csharp
Button danger = Button.Put("Delete");
danger.Look = b => {
    float glow = 0.2f + 0.3f * b.Interaction.Hover + 0.3f * b.Interaction.Press;
    GuiHelper.ShapeBatch.FillRectangle(b.XY, b.Size, new Color(Color.Red, glow), Theme.Rounding);
    GuiHelper.ShapeBatch.BorderRectangle(b.XY, b.Size, b.IsFocused ? Theme.Focus : Color.Red, Theme.BorderThickness, Theme.Rounding);
};
```

![A regular "Cancel" button next to a red "Delete" button](look.png)

Or for every component of that type:

```csharp
Button.DefaultLook = DrawMyButton;
```

A button's look draws under its child, so the label still draws on top.

`Interaction.Hover` and `Interaction.Press` go from 0 to 1 and back over a short time. They're there so that a look can animate without keeping its own timers. `Clicked`, `IsFocused` and `Interaction.Pressed` are there for everything else.

Every UI animation and delay runs on `GuiHelper.Clock`, which `GuiHelper.UpdateSetup` moves forward. It's not the clock that [Apos.Tweens](https://github.com/Apostolique/Apos.Tweens) uses by default, so a game that pauses its own tweens with `TweenHelper.Clock.Scale = 0f` still has a pause menu that moves. Its `Scale` slows down or speeds up the whole UI:

```csharp
GuiHelper.Clock.Scale = 0.5f;
```

`Button.DrawPressable` is the highlight and border that the built-in clickable components share. It's a good start for a look that only adds something.

## Disabled

A [disabled component](../components/README.md#disabled-components) fades to `Theme.DisabledOpacity`, with any look. It fades as [a group](#moving-and-fading-a-group), so when a lot of them are disabled at once, disable the parent instead.

To draw it your own way, set `Theme.DisabledOpacity` to 1 and check for it in your looks:

```csharp
Color text = IMGUI.IsInDisabled(b) ? Color.Gray : Color.White;
```

`IsInDisabled` is also true for a button in a parent that's disabled.

## Moving and fading a group

`DrawOffset` moves a parent and everything in it, and `Opacity` fades them together. They work with any look, yours included, and the layout stays the same. A [transition](../components/README.md#transition) uses both to open and close a group. You can also set them yourself, like this popup that slides up while it fades in:

```csharp
Popup p = Popup.Push(ref _open);
p.Opacity = _shown;
p.DrawOffset = new Vector2(0f, (1f - _shown) * 30f);
```

The whole group fades as one image, so a label on a button doesn't show the button through it. Set them on the `IMGUI` itself to move or fade the whole UI.

Presses follow the offset, so the player can press things where they see them. The parents around the group still [clip](../layout/README.md#clipping) it. The focus moves around as if there was no offset, and an opacity of 0 hides a group without turning off its input. `IgnoresInput` does that part.

Fading a group draws it to a render target about as big as the group, then to the screen. That's fine for a menu or a few panels. Fade one parent instead of each button in it though. An offset only costs moving the components when they draw. At an opacity of 1 and an offset of 0, neither costs anything, so you can leave them in place after an animation.

If you draw a UI that fades to [your own render target](../input/README.md#ui-in-a-render-target), create it with `RenderTargetUsage.PreserveContents`. The default works too, but it takes an extra copy.

To open a popup next to something in a group that moved, anchor it with `IMGUI.GetDrawnBounds(b)` instead of `b.Bounds`.

## Textures

A look can draw anything, including textures. `GuiHelper.ShapeBatch` is an [Apos.Shapes](https://github.com/Apostolique/Apos.Shapes) `ShapeBatch`, and it draws textures in the same batch as the shapes, clipped the same way:

```csharp
danger.Look = b => {
    Vector2 scale = b.Size / new Vector2(_buttonTexture.Width, _buttonTexture.Height);
    GuiHelper.ShapeBatch.Draw(_buttonTexture, b.XY, Color.White, 0f, Vector2.Zero, scale);
};
```

Don't end the batch to draw with a `SpriteBatch` in the middle of a look. The clips only apply to the `ShapeBatch`, so what the `SpriteBatch` draws would spill out of a stack that scrolls.
