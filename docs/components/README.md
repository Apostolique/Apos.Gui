# Components

This guide lists the components that come with Apos.Gui. Containers that arrange other components are in [Layout](../layout/README.md).

Components that edit a value take it by `ref`. Whichever changed last wins: when the player changes the component it writes to your variable, and when your code changes the variable the component shows it.

`Changed` is true on the frame the player changed the value:

```csharp
if (Slider.Put(ref _volume, 0f, 1f).Changed) ApplyVolume();
```

Your code can round or refuse what the player enters. The component keeps its own value until it loses focus or your code sets another one, so small steps still add up and half typed text like "-" stays in the textbox:

```csharp
string text = _count.ToString();
if (Textbox.Put(ref text).Changed && int.TryParse(text, out int count)) _count = count;
```

A value that changes by itself, like the position of something that's moving, replaces what the player is typing. Leave the text alone while the textbox has focus:

```csharp
if (!_isEditing) _text = _x.ToString();
Textbox t = Textbox.Put(ref _text);
if (t.Changed && float.TryParse(_text, out float x)) _x = x;
_isEditing = t.IsFocused;
```

## Disabled components

Every component has `IsDisabled`, for something the player can't use right now:

```csharp
Button buy = Button.Put("Buy");
buy.IsDisabled = _gold < 10;
if (buy.Clicked) Buy();
```

![A "Buy" button that's faded, next to a regular "Sell" button](disabled.png)

It fades, it can't be pressed, and the focus skips it. A press on it doesn't go through to what's behind it either. On a parent it covers everything inside, so you can disable a whole page of settings with one line.

A button that gets disabled while it has the focus keeps it. That way a player with a gamepad who buys the last thing they can afford doesn't lose their place in the shop.

A disabled list still scrolls, and a [tooltip](#tooltip) around a disabled button still opens, which is a good place to say why it's disabled. [Looks](../looks/README.md#disabled) shows how to change the way they draw.

## Label

One line of text.

```csharp
Label.Put("Score: 100");
Label.Put("Game over", fontSize: 50, color: Color.Red);
```

![The text "Score: 100" above a bigger, red "Game over"](label.png)

Font sizes are em sizes, the same as `ShapeFont`.

## Paragraph

Text that wraps to the space its parent gives it. `MaxWidth` keeps it from getting wider than that, even when there's more room.

```csharp
Paragraph p = Paragraph.Put(_story, align: TextAlign.Center);
p.MaxWidth = 500f;
```

![Two sentences wrapped into six centered lines](paragraph.png)

`TextLayout` does the wrapping, and you can use it for your own components. It also has `Ellipsize` to cut a line short with "...".

## Button

```csharp
if (Button.Put("Play").Clicked) StartGame();
```

![A button that says "Play"](button.png)

A button holds one child. `Button.Put("Play")` is a shortcut for a button with a label in it. To put something else in it, push the button yourself:

```csharp
Button b = Button.Put();
Icon.Put(_playIcon);
if (b.Clicked) StartGame();
```

The button pops itself after its child.

## Checkbox

```csharp
Checkbox.Put(ref _music, "Music");
```

![A checked "Music" checkbox above an unchecked "Subtitles" checkbox](checkbox.png)

The text is part of the checkbox, so pressing it toggles the checkbox too. Leave it out for a box on its own.

## RadioButton

Each radio button has a value, and it's checked when your variable equals that value:

```csharp
RadioButton.Put(ref _difficulty, 0, "Easy");
RadioButton.Put(ref _difficulty, 1, "Normal");
RadioButton.Put(ref _difficulty, 2, "Hard");
```

![Three radio buttons, Easy, Normal and Hard, with Normal picked](radio.png)

Like the checkbox, the text is optional and pressing it picks the radio button.

## Slider

```csharp
Slider.Put(ref _volume, 0f, 1f, step: 0.05f);
```

![A slider a bit past the middle](slider.png)

Left and right move it while it has focus. `BarSize` sets how big it wants to be.

## ProgressBar

```csharp
ProgressBar.Put(_loaded / (float)_total);
```

![A progress bar filled to 40%](progress-bar.png)

It goes from 0 to 1. `BarSize` sets how big it wants to be.

## Textbox

```csharp
Textbox.Put(ref _name);
Textbox notes = Textbox.Put(ref _notes);
notes.Multiline = true;
notes.MaxLength = 500;
```

![A focused textbox with "Apos" typed in it and its caret at the end, above a multiline textbox with three lines of notes](textbox.png)

It has a caret, selection with the mouse or Shift, word jumps with Ctrl, select all, copy, cut and paste. It scrolls when the text doesn't fit. [Input](../input/README.md) shows how to connect the system clipboard and an on-screen keyboard.

## Dropdown

```csharp
Dropdown.Put(ref _resolution, ["1280x720", "1920x1080", "2560x1440"]);
```

It opens a popup under itself with a button for each option.

![An open dropdown showing 1280x720, 1920x1080 and 2560x1440, with 1920x1080 picked](dropdown.png)

## Tabs

```csharp
Tabs.Put(ref _tab, ["Video", "Audio", "Controls"]);
if (_tab == 0) VideoSettings();
```

![Three tabs, Video, Audio and Controls, with Video picked and two video settings under them](tabs.png)

## Pager

A pager shows one page at a time and slides between them. Give it how many pages there are and a function that puts the page it's asked for:

```csharp
Tabs.Put(ref _tab, ["Video", "Audio", "Controls"]);
Pager.Put(ref _tab, 3, page => {
    if (page == 0) VideoSettings();
    if (page == 1) AudioSettings();
    if (page == 2) ControlSettings();
});
```

![Three tabs over a pager in the middle of a swipe, with the video settings leaving on the left and the audio settings coming in on the right](pager.png)

They share `_tab` here, so a swipe also picks the tab, and picking a tab slides to its page. The tabs are optional. Any code that changes the variable turns the page.

The page follows the finger, even when the swipe starts on a button. A quick flick goes to the next page. A slow swipe has to move a third of the pager's width, otherwise the page springs back. A long one can go past several pages, and it stops on the closest. You can change both with `FlickSpeed` and `SwipeDistance`. Swiping past the first or the last page springs back too.

The mouse can drag a page too, from a button or from the space between the components. Set `UsesMouse` to false on the pager's `DragInteraction` to turn that off. Page up, page down and the shoulder buttons on a gamepad turn the page when the focus is in the pager, or in the same [focus scope](../focus/README.md#focus-scopes). If the focus was in the old page, it goes to the first component of the new one.

Each page is a [`Vertical`](../layout/README.md#vertical-and-horizontal), so it scrolls when it's too tall. `Spacing`, `Padding` and `Align` on the pager apply to all of them. The pager is as big as its page, and [`Dock.Fill`](../layout/README.md#dock) makes it cover a whole area.

### Swiping around the pager

On a phone, people also swipe from the tabs above the pager or from the buttons under it. `SwipeArea` picks where a swipe can start:

```csharp
Popup p = Popup.Push(ref _bookOpen);
p.CloseOnOutsideTap = true;
Tabs.Put(ref _chapter, _chapters);
Pager.Put(ref _chapter, _chapters.Length, Chapter).SwipeArea = SwipeArea.Screen;
if (Button.Put("Close").Clicked) _bookOpen = false;
Popup.Pop();
```

* `SwipeArea.Pager` is the default. The swipe starts on the pager.
* `SwipeArea.Window` is anywhere in the popup or the floating window the pager is in. For a pager that isn't in one, it's anywhere in the UI.
* `SwipeArea.Screen` is anywhere in the UI, even outside of the pager's popup.

Taps on the tabs and the buttons still click, while sliders and textboxes keep their drags. With `CloseOnOutsideTap` like above, a tap outside closes the popup and a swipe outside turns the page. Without it, the popup closes as soon as the finger lands outside.

Your game doesn't get the touches that land on empty space in that area, since any of them could turn into a swipe. The mouse can start a swipe from the components in that area, and from anywhere in the pager's popup or floating window. Its presses on empty space next to those still go to your game.

With more than one pager on the screen:

* A swipe that starts on a pager never turns the page of one next to it, even past its last page.
* A swipe that starts next to them goes to the closest pager that takes swipes from there.
* A swipe on a popup or a floating window never turns a page behind it. Next to it, the swipe can. A modal popup covers the whole screen, so nothing behind it gets a swipe.
* When a popup's pager uses `SwipeArea.Screen`, it gets every sideways swipe, even the ones that start on a pager behind the popup.

### Fading the pages

A pager cuts its pages at its edges. When there's empty space around it, you can let them slide out of it instead by turning off [`ClipChildren`](../layout/README.md#clipping) on the pager and on the parents around it. The old page then still shows next to the new one when the slide ends, and it vanishes. `FadePages` fades it on the way out while the new one fades in:

```csharp
Pager p = Pager.Put(ref _chapter, _chapters.Length, Chapter);
p.ClipChildren = false;
p.FadePages = true;
```

Each page still cuts what's in it at its own edges. If something in a page sticks out, like a button that grows or a glow, turn off `ClipPageChildren` too:

```csharp
p.ClipPageChildren = false;
```

Leave it on when a page can get too tall for the pager. Otherwise what it scrolled away shows over what's around the pager.

### Pages that come and go

Only the pages that show get put. A page that's off screen starts over when it comes back, so keep what it has to remember in your own variables.

## Icon

Draws a texture region.

```csharp
Icon.Put(new Texture2DRegion(_texture, 0, 0, 64, 64));
```

## Tooltip

A tooltip takes two children. The first one is the component, the second one is the tip:

```csharp
Tooltip.Put();
if (Button.Put("Delete").Clicked) Delete();
Label.Put("Deletes the save forever.");
```

![The mouse over a "Delete" button, with the tip "Deletes the save forever." under it](tooltip.png)

The tip shows up after a short `Delay` while the mouse is over the component or while it has focus, so it works with a gamepad too. It goes under the component, or over it when there isn't room, and it stays inside the UI. It draws on top of everything else.

## Popup

A popup draws above everything else. It's open while your variable is true:

```csharp
if (_confirmOpen) {
    Popup.Push(ref _confirmOpen, modal: true);
    Label.Put("Quit the game?");
    if (Button.Put("Yes").Clicked) Exit();
    if (Button.Put("No").Clicked) _confirmOpen = false;
    Popup.Pop();
}
```

![A popup asking "Quit the game?" with "Yes" and "No" buttons, over a darkened menu](popup.png)

Pressing outside of it or pressing back sets your variable to false. The popup consumes back until it's released, so the same press doesn't also close the menu under it when your game reads `_ui.Bindings.Back`. With `CloseOnOutsideTap`, it waits for a whole tap outside instead: pressed and released without moving far enough to be a [drag](../input/README.md#touch). That's useful on a touch screen when a swipe can start next to the popup.

```csharp
Popup.Push(ref _bookOpen).CloseOnOutsideTap = true;
```

`modal: true` darkens the screen and blocks everything under it. You can pass an `anchor` rectangle to open it next to something, the way the dropdown does. A popup keeps the arrow keys and the d-pad inside itself, so when you open one with a keyboard or a gamepad, give focus to something in it with `_ui.GrabFocus`.

To animate a popup, put it in a [transition](#transition).

## Transition

A group that takes time to open and to close. Put it every frame, and put what's in it while it's visible:

```csharp
Transition t = Transition.Push(_isPaused, openDuration: 250, closeDuration: 150);
t.SlideFrom = new Vector2(0f, 40f);
if (t.IsVisible) {
    MenuPanel.Push();
    Button resume = Button.Put("Resume");
    if (t.JustOpened) _ui.GrabFocus(resume);
    if (resume.Clicked) _isPaused = false;
    MenuPanel.Pop();
}
Transition.Pop();
```

`IsVisible` stays true until it's done closing. While it closes, the pointer goes through it and it gives up the focus, so the player can already use what's behind it. If your variable changes in the middle, it turns around from where it is.

It fades by default. `Fades` turns that off, and `SlideFrom` is where it comes from. `Easing` changes both.

It works with anything that takes a spot in the UI: a stack, a `MenuPanel`, a [floating window](../layout/README.md#floatingwindow) or a popup. A popup follows the transition it's put in, and its darkened background fades too:

```csharp
Transition t = Transition.Push(_confirmOpen);
t.SlideFrom = new Vector2(0f, 60f);
if (t.IsVisible) {
    Popup.Push(ref _confirmOpen, modal: true);
    Label.Put("Quit the game?");
    if (Button.Put("Yes").Clicked) Exit();
    Popup.Pop();
}
Transition.Pop();
```

![A popup asking "Quit the game?" at three moments while it opens. It slides up and gets more opaque over a menu that gets darker](transition.png)

In a stack, it takes its whole room as long as it's visible. What's around it doesn't slide out of the way.

### One part after the other

`At` tells how far one part of the opening is, from 0 to 1. It takes when the part starts and how long it lasts, in milliseconds. Here the rows of a list show up one by one:

```csharp
Transition t = Transition.Push(_bagOpen, openDuration: 600, closeDuration: 200);
t.Fades = false;
if (t.IsVisible) {
    Vertical.Push();
    for (int i = 0; i < _items.Length; i++) {
        float shown = t.At(i * 50, 250);
        Vertical row = Vertical.Push(id: i);
        row.Opacity = shown;
        row.DrawOffset = new Vector2(0f, (1f - shown) * 12f);
        Label.Put(_items[i]);
        Vertical.Pop();
    }
    Vertical.Pop();
}
Transition.Pop();
```

Closing plays the same thing backward, over the close duration. The menus of the [sea chart example](https://github.com/Apostolique/Apos.Gui/tree/main/Example/SeaChart) are made this way.
