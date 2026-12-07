using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml;
using LiveSplit.Model;

namespace LiveSplit.UI.Components
{
    /// <summary>
    /// LiveSplit component that displays per-split notes read from a text file.
    /// The file format is described in <see cref="NotesParser"/>.
    /// </summary>
    /// <remarks>
    /// The class is public because LiveSplit calls <see cref="GetSettingsHashCode"/> through
    /// <c>dynamic</c>, which cannot reach members of an internal class. Everything that works
    /// with the internal text model stays private.
    /// </remarks>
    public class NotesComponent : IComponent
    {
        /// <summary>Characters per line of an error message; short, so the component stays narrow.</summary>
        private const int ErrorLineWidth = 26;

        /// <summary>Lines of an error display below its title.</summary>
        private const int MaxErrorBodyLines = 6;
        private const string ErrorTitle = "Notes error";

        /// <summary>
        /// Settings control for this component (file path, colors, etc.).
        /// </summary>
        public NotesComponentSettings Settings { get; set; }

        private readonly LiveSplitState _state;
        private readonly IDictionary<string, Action> _contextMenuControls;

        /// <summary>Reusable empty node for splits without notes.</summary>
        private readonly SplitNotes _emptyNode;

        /// <summary>One node per section of the loaded file, in file order.</summary>
        private readonly List<SplitNotes> _sectionNodes = new List<SplitNotes>();

        private IReadOnlyList<NotesSection> _sections = new List<NotesSection>();

        /// <summary>Shown instead of the notes while the file could not be read or parsed.</summary>
        private SplitNotes _fileErrorNode;

        /// <summary>Shown instead of the notes while the notes do not fit the splits.</summary>
        private SplitNotes _runErrorNode;

        /// <summary>The node that is drawn.</summary>
        private SplitNotes _currentNode;

        /// <summary>The node that was current at the end of the last <see cref="Update"/>.</summary>
        private SplitNotes _shownNode;

        /// <summary>The file path of the last load, to notice a changed path.</summary>
        private string _loadedPath;

        private bool _reloadRequested;

        // What the cached selection was computed from.
        private bool _selectionDirty = true;
        private object _selectionRun;
        private int _selectionSplitCount = -1;
        private int _selectionSplitIndex = -2;
        private string _selectionSplitName;

        /// <summary>Entry "Edit Note Settings" in the main right-click menu of LiveSplit.</summary>
        private ToolStripMenuItem _editSettingsItem;
        private ToolStripMenuItem _reloadItem;
        private readonly List<ToolStripItem> _menuItems = new List<ToolStripItem>();
        private ContextMenuStrip _editSettingsMenu;
        private bool _editSettingsItemTried;

        private string _debugLogPath;
        private string _lastUpdateError;
        private bool _disposed;

        public string ComponentName => "Notes";

        public IDictionary<string, Action> ContextMenuControls => _contextMenuControls;

        /// <summary>
        /// Creates the component. The file path is not known yet at this point; the notes are
        /// loaded by the first <see cref="Update"/> after LiveSplit applied the settings.
        /// </summary>
        /// <param name="state">Current LiveSplit state.</param>
        public NotesComponent(LiveSplitState state)
        {
            _state = state;

            Settings = new NotesComponentSettings(state)
            {
                CurrentState = state
            };
            Settings.ReloadRequested += OnReloadRequested;

            _contextMenuControls = new Dictionary<string, Action>
            {
                ["Reload notes"] = RequestReload
            };

            _emptyNode = new SplitNotes(new List<NoteLine>(), Settings);
            _currentNode = _emptyNode;
            _shownNode = _emptyNode;

            if (_state != null)
                _state.RunManuallyModified += OnRunManuallyModified;

            LoadNotes();
        }

        public float HorizontalWidth => _currentNode.HorizontalWidth;

        public float MinimumHeight => _currentNode.MinimumHeight;

        public float MinimumWidth => _currentNode.MinimumWidth;

        public float PaddingBottom => _currentNode.PaddingBottom;

        public float PaddingLeft => _currentNode.PaddingLeft;

        public float PaddingRight => _currentNode.PaddingRight;

        public float PaddingTop => _currentNode.PaddingTop;

        public float VerticalHeight => _currentNode.VerticalHeight;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;

            if (_state != null)
                _state.RunManuallyModified -= OnRunManuallyModified;
            Settings.ReloadRequested -= OnReloadRequested;
            RemoveEditSettingsMenuItem();

            DisposeLoadedNodes();
            DisposeNode(_runErrorNode);
            _runErrorNode = null;
            DisposeNode(_emptyNode);

            // The settings control may still be hosted in LiveSplit's settings dialog.
            if (!Settings.IsDisposed && Settings.Parent == null)
                Settings.Dispose();
        }

        public void DrawHorizontal(Graphics g, LiveSplitState state, float height, Region clipRegion)
        {
            _currentNode.DrawHorizontal(g, state, height, clipRegion);
        }

        public void DrawVertical(Graphics g, LiveSplitState state, float width, Region clipRegion)
        {
            _currentNode.DrawVertical(g, state, width, clipRegion);
        }

        public XmlNode GetSettings(XmlDocument document)
        {
            return Settings.GetSettings(document);
        }

        /// <summary>
        /// LiveSplit hashes the layout settings on every frame; this keeps that cheap.
        /// </summary>
        public int GetSettingsHashCode()
        {
            return Settings.GetSettingsHashCode();
        }

        public Control GetSettingsControl(LayoutMode mode)
        {
            Settings.Mode = mode;
            Settings.RefreshFilePath();
            return Settings;
        }

        public void SetSettings(XmlNode settings)
        {
            Settings.SetSettings(settings);
        }

        public void Update(IInvalidator invalidator, LiveSplitState state, float width, float height, LayoutMode mode)
        {
            try
            {
                EnsureEditSettingsMenuItem(state);
                Settings.MigrateLegacyFilePath(state.Run);

                // The path belongs to the splits, so it also changes when other splits are loaded.
                string path = Settings.FilePath ?? "";
                if (_reloadRequested || !string.Equals(path, _loadedPath, StringComparison.Ordinal))
                    LoadNotes();

                UpdateSelection(state);
                _lastUpdateError = null;
            }
            catch (Exception ex)
            {
                // Never let an exception escape into LiveSplit.
                string message = ex.ToString();
                if (message != _lastUpdateError)
                {
                    _lastUpdateError = message;
                    Log("Update failed: " + message);
                }
            }

            if (!ReferenceEquals(_shownNode, _currentNode))
            {
                _shownNode = _currentNode;
                invalidator?.Invalidate(0, 0, width, height);
            }
        }

        /// <summary>
        /// Adds "Edit Note Settings" and "Reload Notes", followed by a separator, above
        /// "Settings" in the right-click menu of the main window.
        /// The menu belongs to LiveSplit, so this is only tried once and never throws. The main
        /// window may not exist yet when the component is created, hence the call from Update.
        /// </summary>
        private void EnsureEditSettingsMenuItem(LiveSplitState state)
        {
            if (_editSettingsItem != null || _editSettingsItemTried)
                return;

            var menu = state?.Form?.ContextMenuStrip;
            if (menu == null)
                return;

            _editSettingsItemTried = true;
            try
            {
                int index = menu.Items.IndexOfKey("settingsMenuItem");
                if (index < 0)
                    return;

                string id = GetHashCode().ToString();
                var edit = new ToolStripMenuItem("Edit Note Settings") { Name = "notesEditSettings" + id };
                edit.Click += OnEditSettingsClicked;
                var reload = new ToolStripMenuItem("Reload Notes") { Name = "notesReload" + id };
                reload.Click += OnReloadMenuClicked;

                var items = new ToolStripItem[]
                {
                    edit,
                    reload,
                    new ToolStripSeparator { Name = "notesSeparator" + id }
                };
                foreach (var item in items)
                    menu.Items.Insert(index++, item);

                _menuItems.AddRange(items);
                _editSettingsItem = edit;
                _reloadItem = reload;
                _editSettingsMenu = menu;
            }
            catch (Exception ex)
            {
                Log("Cannot add menu entry: " + ex);
            }
        }

        private void RemoveEditSettingsMenuItem()
        {
            if (_editSettingsItem == null)
                return;

            _editSettingsItem.Click -= OnEditSettingsClicked;
            _reloadItem.Click -= OnReloadMenuClicked;

            foreach (var item in _menuItems)
            {
                _editSettingsMenu?.Items.Remove(item);
                item.Dispose();
            }

            _menuItems.Clear();
            _editSettingsItem = null;
            _reloadItem = null;
            _editSettingsMenu = null;
        }

        private void OnReloadMenuClicked(object sender, EventArgs e)
        {
            RequestReload();
        }

        /// <summary>
        /// Opens the layout settings of LiveSplit with the tab of this component selected, like
        /// a double click on the component in the layout editor does.
        /// </summary>
        private void OnEditSettingsClicked(object sender, EventArgs e)
        {
            try
            {
                var layout = _state?.Layout;
                if (layout == null)
                    return;

                var before = (LiveSplit.Options.LayoutSettings)layout.Settings.Clone();

                // Not disposed on purpose: that would also dispose the settings controls of the
                // components, which LiveSplit reuses (the layout editor does the same).
                var dialog = new LiveSplit.View.LayoutSettingsDialog(layout.Settings, layout, this);
                if (dialog.ShowDialog(_state.Form) == DialogResult.OK)
                    layout.HasChanged = true;
                else
                    layout.Settings.Assign(before);
            }
            catch (Exception ex)
            {
                Log("Edit settings failed: " + ex);
            }
        }

        private void RequestReload()
        {
            _reloadRequested = true;
        }

        private void OnReloadRequested(object sender, EventArgs e)
        {
            RequestReload();
        }

        private void OnRunManuallyModified(object sender, EventArgs e)
        {
            _selectionDirty = true;
        }

        /// <summary>
        /// Reads and parses the configured notes file. Problems end up in an error node
        /// that is shown instead of the notes.
        /// </summary>
        private void LoadNotes()
        {
            _reloadRequested = false;
            _loadedPath = Settings.FilePath ?? "";
            _selectionDirty = true;

            // The current node is replaced by the next UpdateSelection; make sure nothing
            // points to a disposed node until then.
            _currentNode = _emptyNode;
            DisposeLoadedNodes();
            DisposeNode(_runErrorNode);
            _runErrorNode = null;
            _sections = new List<NotesSection>();

            _debugLogPath = GetDebugLogPath(_loadedPath);

            if (string.IsNullOrWhiteSpace(_loadedPath))
                return;

            if (Settings.DebugLogging && _debugLogPath != null)
            {
                try { File.WriteAllText(_debugLogPath, $"=== Log start {DateTime.Now} ===\r\n"); }
                catch { /* never crash LiveSplit */ }
            }

            var errors = new List<string>();
            try
            {
                var lines = NotesFileReader.ReadLines(_loadedPath);
                var result = NotesParser.Parse(lines);

                _sections = result.Sections;
                foreach (var error in result.Errors)
                    errors.Add(error.ToString());
            }
            catch (Exception ex)
            {
                errors.Add(DescribeReadError(ex, _loadedPath));
            }

            if (errors.Count > 0)
            {
                _fileErrorNode = CreateErrorNode(errors);
                _sections = new List<NotesSection>();
            }
            else
            {
                foreach (var section in _sections)
                    _sectionNodes.Add(new SplitNotes(section.Lines, Settings));
            }

            LogLoadResult(errors);
        }

        /// <summary>
        /// Chooses the node to show. The choice is cached and only recomputed when the notes,
        /// the run or the current split changed, not on every frame.
        /// </summary>
        private void UpdateSelection(LiveSplitState state)
        {
            var run = state.Run;
            int splitCount = run?.Count ?? 0;
            int splitIndex = state.CurrentSplitIndex;
            bool hasCurrentSplit = splitIndex >= 0 && splitIndex < splitCount;
            string splitName = hasCurrentSplit ? run[splitIndex].Name : null;

            if (!_selectionDirty
                && ReferenceEquals(run, _selectionRun)
                && splitCount == _selectionSplitCount
                && splitIndex == _selectionSplitIndex
                && splitName == _selectionSplitName)
                return;

            _selectionDirty = false;
            _selectionRun = run;
            _selectionSplitCount = splitCount;
            _selectionSplitIndex = splitIndex;
            _selectionSplitName = splitName;

            SplitNotes next;
            string description;

            DisposeNode(_runErrorNode);
            _runErrorNode = null;

            if (_fileErrorNode != null)
            {
                next = _fileErrorNode;
                description = "file error";
            }
            else
            {
                var splitNames = new List<string>(splitCount);
                for (int i = 0; i < splitCount; i++)
                    splitNames.Add(run[i].Name);

                var runErrors = NotesMatcher.ValidateRun(_sections, splitNames);
                if (runErrors.Count > 0)
                {
                    var messages = new List<string>();
                    foreach (var error in runErrors)
                        messages.Add(error.ToString());

                    _runErrorNode = CreateErrorNode(messages);
                    next = _runErrorNode;
                    description = "run error: " + string.Join(" | ", messages);
                }
                else
                {
                    int sectionIndex = hasCurrentSplit
                        ? NotesMatcher.FindSectionIndex(_sections, splitNames, splitIndex)
                        : (_sections.Count > 0 ? 0 : -1);

                    if (sectionIndex >= 0)
                    {
                        next = _sectionNodes[sectionIndex];
                        description = DescribeSection(sectionIndex);
                    }
                    else
                    {
                        next = _emptyNode;
                        description = "no section (empty node)";
                    }
                }
            }

            if (hasCurrentSplit)
                Log($"Split {splitIndex} '{splitName}' -> {description}");
            else
                Log($"No current split (timer not running or run ended) -> {description}");

            _currentNode = next;
        }

        private string DescribeSection(int sectionIndex)
        {
            var section = _sections[sectionIndex];
            return section.IsNamed
                ? $"section [{sectionIndex}] !!!{section.Name}"
                : $"section [{sectionIndex}] (unnamed)";
        }

        private SplitNotes CreateErrorNode(IList<string> messages)
        {
            var lines = new List<NoteLine> { new NoteLine(NoteType.Error, ErrorTitle) };

            int used = 0;
            for (int i = 0; i < messages.Count; i++)
            {
                var wrapped = NotesTextWrapper.Wrap(messages[i], ErrorLineWidth);
                if (wrapped.Count == 0)
                    continue;

                // Keep one line for "... and N more" while other messages are waiting.
                int reserved = i < messages.Count - 1 ? 1 : 0;
                int room = MaxErrorBodyLines - used - reserved;

                if (room < wrapped.Count && used > 0)
                {
                    lines.Add(new NoteLine(NoteType.Error, $"... and {messages.Count - i} more"));
                    return new SplitNotes(lines, Settings);
                }

                int take = Math.Min(wrapped.Count, Math.Max(room, 1));
                for (int l = 0; l < take; l++)
                    lines.Add(new NoteLine(NoteType.Error, wrapped[l]));
                used += take;

                if (take < wrapped.Count)
                {
                    lines.Add(new NoteLine(NoteType.Error, messages.Count - i > 1
                        ? $"... and {messages.Count - i - 1} more"
                        : "..."));
                    break;
                }
            }

            return new SplitNotes(lines, Settings);
        }

        private static string DescribeReadError(Exception ex, string path)
        {
            string name = GetFileName(path);

            if (ex is FileNotFoundException || ex is DirectoryNotFoundException)
                return $"Notes file not found: {name}";

            return $"Cannot read {name}: {ex.Message}";
        }

        private static string GetFileName(string path)
        {
            try { return Path.GetFileName(path); }
            catch (ArgumentException) { return path; }
        }

        private static string GetDebugLogPath(string notesPath)
        {
            if (string.IsNullOrWhiteSpace(notesPath))
                return null;

            try
            {
                return Path.Combine(Path.GetDirectoryName(notesPath) ?? "", "notes_debug.log");
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void LogLoadResult(IList<string> errors)
        {
            if (!Settings.DebugLogging)
                return;

            Log($"Loaded '{_loadedPath}': {_sections.Count} sections, {errors.Count} errors");
            for (int i = 0; i < _sections.Count; i++)
                Log($"  {DescribeSection(i)}, line {_sections[i].StartLine}, {_sections[i].Lines.Count} note lines");
            foreach (var error in errors)
                Log("  error: " + error);
        }

        /// <summary>
        /// Appends a timestamped line to the debug log. Never throws.
        /// </summary>
        private void Log(string message)
        {
            try
            {
                if (!Settings.DebugLogging || string.IsNullOrEmpty(_debugLogPath))
                    return;

                File.AppendAllText(_debugLogPath, $"[{DateTime.Now:HH:mm:ss.fff}] {message}\r\n");
            }
            catch
            {
                // never crash LiveSplit
            }
        }

        private void DisposeLoadedNodes()
        {
            foreach (var node in _sectionNodes)
                DisposeNode(node);
            _sectionNodes.Clear();

            DisposeNode(_fileErrorNode);
            _fileErrorNode = null;
        }

        private static void DisposeNode(SplitNotes node)
        {
            if (node?.VisibleComponents == null)
                return;

            foreach (var component in node.VisibleComponents)
                component.Dispose();
        }
    }
}
