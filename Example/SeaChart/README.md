# SeaChart

The menus of a made-up game called Landfall, where you draw a sea chart. It shows how far you can take Apos.Gui when a game's UI needs a style of its own.

![The main menu, the voyages, the ship and its logbook](../../Images/SeaChart.jpg)

There's no game behind it, only the menus. Everything you see is drawn in code except for the font.

## Run it

From the root of the repo:

```
dotnet run --project Example/SeaChart/Platforms/DesktopGL
```

Move with the mouse, or with the arrows and `Enter`. `Page Down` and `Page Up` turn the pages in the settings and the logbook. `Escape` goes back.

## What to look at

**A menu on spilled ink.** The main menu, the settings and the credits are normal components in a [Vertical](Game/Components/InkPanel.cs) that draws itself through a mask. The text shows up where the ink has reached, and it can be clicked the whole time.

**Ink that spreads.** When the game loads, [Spill.cs](Game/Art/Spill.cs) works out at what time the ink reaches each pixel. It goes faster along the fibers of the paper and slows down far from the center. To animate it, each pixel compares its time with the current one. The voyages use the same thing to paint watercolor over a pen drawing, and so does the switch between the chart and the ship.

**A window that opens piece by piece.** The logbook in [ShipMenus.cs](Game/ShipMenus.cs) has one timeline, and each part has its own spot on it. For example, this slides the title out from behind the page 340 milliseconds after the logbook starts to open, and it takes 340 milliseconds:

```csharp
Appear.Put(stage.At(340, 340), new Vector2(0f, 90f), fades: false);
```

Closing plays the same timeline backward, only faster. The timeline is the `Transition` that comes with Apos.Gui, and [Appear.cs](Game/Components/Appear.cs) does the sliding and fading.

**Screens that overlap.** The old screen is still drying when the new one starts to spill. A `Transition` that's closing ignores input and focus, so only the new screen answers.

**One focus for every input.** Moving the mouse over a [GameButton](Game/Components/GameButton.cs) gives it focus instead of a separate highlight. That way there's only ever one thing that's painted over.

**Components from the library with a new look.** The settings use the `Pager`, `TabButton` and `Slider` that come with Apos.Gui, the logbook scrolls with a normal `Vertical`, and leaving opens a `Popup`. Their looks are all in [Looks.cs](Game/Looks.cs).

## Good to know

A `ShapePath` is slow the first time it's drawn, so don't make new ones every frame. [Paint.cs](Game/Art/Paint.cs) keeps the ones that haven't changed.

The font is Cormorant Garamond. Its license is in the [Content](Content) folder.
