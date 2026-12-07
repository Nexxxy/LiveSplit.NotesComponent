# Changelog

## v1.8
* Error messages are broken into short lines (26 characters) and shown in up to six lines below "Notes error", so a long message no longer makes the component wide and distorts the layout
* The notes file path is now saved in the splits file (.lss) instead of the layout (.lsl), as the permanent run variable `NotesFile`. One layout can serve several games or categories, each splits file brings its own notes, and the notes change when other splits are loaded. Colors and the other settings stay in the layout
* A path saved in the layout by an older version is moved into the first splits that are open afterwards (only if they have no path yet). LiveSplit then asks to save the splits; until you save them, the path only exists in memory
* Changing the path in the settings marks the splits as modified, so remember to save them
* New button "Create notes file" in the settings: creates `<splits file name>.notes` next to the splits file, with one empty section per split name, and uses it as the notes file. An existing file is never overwritten (you are asked whether to use it). The splits must be saved first, because the name comes from the splits file
* New entries "Edit Note Settings" and "Reload Notes" in the right-click menu of LiveSplit, followed by a separator, directly above "Settings". "Edit Note Settings" opens the layout settings with the tab of the notes component selected, so you do not have to go through "Edit Layout"

## v1.7
* The code reported itself as 1.6 while this changelog stopped at v1.2. The version is now defined in one place (the project file) and is used for the assembly, the component and the saved settings
* Notes are reloaded when the file path changes (typing a path, loading a layout, "Load notes"). New "Reload notes" entry in the LiveSplit right-click menu and new "Reload" button in the settings. The file is still not watched for changes
* Problems are shown in the component instead of the notes ("Notes error" and up to five lines), never in a message box. LiveSplit stays usable; fix the file and reload. Shown as errors: file missing or unreadable, a section that is never closed, a `!!!` without a name, a second `!!!` in one section, the same `!!!` name in two sections, and several splits that share a name which has notes
* Markers are recognized after leading whitespace (an indented `>>>` is a marker)
* A marker without text is a colored empty line (before it was shown as plain text)
* A line of fewer than ten dashes is a neutral separator line. Before, a dash-only line such as `-------` was shown as a Drop note; use `---Text` for a Drop note
* Notes files saved as ANSI keep their umlauts (a file that is not valid UTF-8 is read with the Windows ANSI code page); UTF-8 and UTF-16 files work as before
* The notes file can stay open in an editor while LiveSplit reads it
* The shown notes are repainted as soon as they change, not only with the next once-per-second repaint
* The matching of notes to splits is only recomputed when the notes, the splits or the current split change, not every frame; the layout settings are no longer turned into XML every frame
* Debug logging (`notes_debug.log`) now logs events: file loaded with its sections and errors, and every change of the shown notes with the split and the chosen section. Before, almost nothing was logged
* Fixed the Achievement text color button, which did nothing
* Fixed layouts saved by older versions (without all color settings) getting transparent colors; missing colors now use the defaults
* Fixed a file handle that was kept open after "Load notes"
* Settings dialog: removed an unused "BackgroundColor" control and duplicated labels
* Component description no longer says "Subsplits"
* Removed unused code, resources and references to `LiveSplit.Plugin` and `LiveSplit.View`; the parsing is now separate from LiveSplit and has unit tests

## v1.2
* Fixed unnamed note sections (without `!!!` header) not displaying correctly — mapping is now computed at runtime based on split position relative to the nearest named anchor
* Fixed color changes in the settings dialog not taking effect until layout reload — colors are now read live on every frame
* Fixed default text color being hardcoded to white — now configurable via settings
* Added "Default Text Color" and "Default Background Color" controls to the Colors settings panel
* Added optional debug logging (toggle in settings) — writes a `notes_debug.log` next to the notes file
* Fixed CS0436 build warning caused by namespace collision with `LiveSplit.View`

## v1.1
* Fixed some memory leaks
* Fixed window resizing
* Moved to VS Code C# Dev Kit
* Added some new syntax (see example notes)
* Added `%%%` comments
* Leading and trailing spaces are now removed
* Follow-up notes (unnamed sections after a `!!!` header) can now be used
