# LiveSplit.NotesComponent

Bugfix version and some enhancements - until the main fork accepts my PR.

A LiveSplit component that shows notes for your current split. The notes come from a plain text file; every split can have its own section, and lines can be highlighted in different colors.

This is a fork at https://github.com/Nexxxy/LiveSplit.NotesComponent. The component was originally written by mourthag (https://github.com/mourthag/LiveSplit.NotesComponent).

## Install

1. Copy `LiveSplit.NotesComponent.dll` into the `Components` folder of your LiveSplit installation.
2. In LiveSplit, open the layout editor, add a component and choose "LiveNotes" (category "List").
3. Open the settings of the component and select your notes file with "Load notes" (or type the path).
4. Or click "Create notes file": it creates `<splits file name>.notes` next to your splits file, with one empty section per split, and uses it. The splits must be saved before.
5. Save your splits. The path of the notes file is stored in the splits file (`.lss`), not in the layout, so every game or category can have its own notes while sharing one layout. Colors and the other settings are stored in the layout.

To change the settings later, right-click LiveSplit and choose "Edit Note Settings" (above "Settings"). "Reload Notes" is right below it (and in the "Control" submenu).

## Notes file format

A notes file is a text file. A section is the text between two lines that contain at least ten dashes (`----------`). Text outside of sections is ignored, so you can write anything between them.

```
---------------
!!!Split Name
%%% This comment is not shown.
>>>Take the left door
Any other line is shown as it is.
---------------
```

Inside a section:

* `!!!Name` binds the section to the split with that name. Upper/lower case and extra spaces are ignored.
* `%%%` starts a comment that is not shown.
* A line may start with a marker of three characters. It sets the colors of the line, the marker itself is not shown:

| Marker | Type (name in the settings) | Default colors |
|--------|-----------------------------|----------------|
| `>>>`  | Levelup                     | white on blue |
| `$$$`  | Item Tracking               | white on violet |
| `<<<`  | Teleport                    | white on yellow |
| `---`  | Drop                        | white on pink |
| `&&&`  | Kill                        | white on red |
| `///`  | Skip                        | white on brown |
| `###`  | Achievement                 | white on green |
| (none) | Default                     | white on black |

* Leading and trailing spaces of a line are removed. A marker may be indented.
* A marker without text gives an empty line in that color.
* A line that consists only of dashes, but has fewer than ten, is shown as a plain separator line.

All colors can be changed in the settings of the component.

### Which section belongs to which split

1. A section with `!!!Name` belongs to the split with that name.
2. A section without `!!!` is assigned by position. The first split after a split that has a named section shows the first section without `!!!` that follows that named section in the file, the second split after it shows the second one, and so on. Counting stops at the next section with `!!!`.
3. Before the first split that has a named section, the first split of the run shows the first section of the file, the second split the second one, as long as these sections have no `!!!`.
4. A split without a section shows an empty line.

When the timer is not running or the run is finished, the first section of the file is shown.

See `NotesSample.txt` for a complete example.

### Errors

If something is wrong, the component shows "Notes error" and one line per problem (at most five) instead of the notes. Nothing else in LiveSplit is affected. The following are errors:

* the file cannot be found or read
* a section that is never closed
* a `!!!` without a name
* a second `!!!` in one section
* the same `!!!` name in two sections
* several splits that share a name which has a section (the notes could not tell them apart)

Fix the file or the split names, then reload the notes. The error disappears.

### Reloading

The file is read when the component loads and when the file path changes. It is not watched. After you edit the file, use one of:

* right-click the layout and choose "Reload notes"
* the "Reload" button in the settings of the component

## Build

Requires the .NET SDK. Copy `LiveSplit.Core.dll` and `UpdateManager.dll` from your LiveSplit folder into `dlls/` (see `dlls/LiveSplitDLLS-goes-here.txt`), then:

```
dotnet build LiveSplit.NotesComponent.csproj -c Release
```

The result is `bin\Release\net481\LiveSplit.NotesComponent.dll`. `build.ps1` builds and copies the DLL into a LiveSplit `Components` folder; the target path is set at the top of the script.

The version is set in `LiveSplit.NotesComponent.csproj` (`<Version>`) and nowhere else.

## Tests

The text logic (reading, parsing, matching of sections and splits) has unit tests that do not need LiveSplit:

```
dotnet test tests\LiveSplit.NotesComponent.Tests
```

Everything that draws or runs inside LiveSplit is not covered by them. Check these by hand after a change:

* Vertical layout and horizontal layout both show the notes of the current split.
* Each marker shows its colors. Changing a color in the settings dialog takes effect without reloading the layout, including the Achievement text color and the default colors.
* Changing the split (split, skip, undo, reset) changes the notes at once, not after about a second.
* Right-click "Reload notes" and the "Reload" button show an edited file.
* A missing file, an unclosed section and a duplicate `!!!` name each show "Notes error" with the right lines, and the error is gone after fixing the file and reloading.
* Renaming a split in the splits editor updates the shown notes.
* Save the layout, restart LiveSplit and load it: file path and colors are kept. A layout saved by an older version still loads with proper colors.
* Removing the component from the layout and closing the settings dialog works without errors.

## Questions and ideas

Contact me on GitHub.

## License

Creative Commons Attribution-NonCommercial 4.0, see `License.txt`.
