using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using LiveSplit.Model;

namespace LiveSplit.UI.Components
{
    public partial class NotesComponentSettings : UserControl
    {
        public LiveSplitState CurrentState { get; set; }
        public LayoutMode Mode { get; set; }

        /// <summary>
        /// Name of the run metadata variable that holds the notes file path. Permanent variables
        /// are saved with the splits (.lss), so every splits file can point to its own notes.
        /// </summary>
        public const string NotesFileVariable = "NotesFile";

        /// <summary>
        /// Path stored in the layout by versions before 1.8. Only read, never written; it is moved
        /// into the splits by <see cref="MigrateLegacyFilePath"/>.
        /// </summary>
        private string _legacyFilePath = "";

        /// <summary>
        /// The notes file of the current splits. Stored in the splits file, not in the layout.
        /// </summary>
        public string FilePath
        {
            get
            {
                var variable = FindVariable(CurrentState?.Run);
                return variable != null ? variable.Value ?? "" : _legacyFilePath;
            }
            set
            {
                value = value ?? "";
                if (string.Equals(value, FilePath, StringComparison.Ordinal))
                    return;

                var run = CurrentState?.Run;
                if (run == null)
                    return;

                StoreInRun(run, value);
            }
        }

        public bool DebugLogging { get; set; }

        /// <summary>
        /// Raised when the user asks to read the notes file again ("Reload" button).
        /// </summary>
        public event EventHandler ReloadRequested;

        public Color BackgroundColor { get; set; }
        public Color LevelUpBgColor { get; set; }
        public Color LevelUpTxtColor { get; set; }
        public Color ItemTrackingBgColor { get; set; }
        public Color ItemTrackingTxtColor { get; set; }
        public Color TeleportBgColor { get; set; }
        public Color TeleportTxtColor { get; set; }
        public Color DropBgColor { get; set; }
        public Color DropTxtColor { get; set; }
        public Color KillBgColor { get; set; }
        public Color KillTxtColor { get; set; }
        public Color SkipBgColor { get; set; }
        public Color SkipTxtColor { get; set; }
        public Color TrophyBgColor { get; set; }
        public Color TrophyTxtColor { get; set; }
        public Color CommentTxtColor { get; set; }

        public NotesComponentSettings(LiveSplitState state)
        {
            InitializeComponent();

            CurrentState = state;

            BackgroundColor = Color.Black;

            CommentTxtColor = Color.White;

            LevelUpTxtColor = Color.FromArgb(255,255,255);
            ItemTrackingTxtColor = Color.FromArgb(255, 255, 255);
            TeleportTxtColor = Color.FromArgb(255, 255, 255);
            DropTxtColor = Color.FromArgb(255, 255, 255);
            KillTxtColor = Color.FromArgb(255, 255, 255);
            SkipTxtColor = Color.FromArgb(255, 255, 255);
            TrophyTxtColor = Color.FromArgb(255, 255, 255);

            LevelUpBgColor = Color.Blue;
            ItemTrackingBgColor = Color.Violet;
            TeleportBgColor = Color.Yellow;
            DropBgColor = Color.Pink;
            KillBgColor = Color.Red;
            SkipBgColor = Color.Brown;
            TrophyBgColor = Color.Green;

            btnClrLvlupTxt.DataBindings.Add("BackColor", this, "LevelUpTxtColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrLvlupBg.DataBindings.Add("BackColor", this, "LevelUpBgColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrItemTxt.DataBindings.Add("BackColor", this, "ItemTrackingTxtColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrItemBg.DataBindings.Add("BackColor", this, "ItemTrackingBgColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrTpTxt.DataBindings.Add("BackColor", this, "TeleportTxtColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrTpBg.DataBindings.Add("BackColor", this, "TeleportBgColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrDrpTxt.DataBindings.Add("BackColor", this, "DropTxtColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrDrpBg.DataBindings.Add("BackColor", this, "DropBgColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrKillTxt.DataBindings.Add("BackColor", this, "KillTxtColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrKllBg.DataBindings.Add("BackColor", this, "KillBgColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrSkpTxt.DataBindings.Add("BackColor", this, "SkipTxtColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrSkpBg.DataBindings.Add("BackColor", this, "SkipBgColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrTrphyTxt.DataBindings.Add("BackColor", this, "TrophyTxtColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrTrphyBg.DataBindings.Add("BackColor", this, "TrophyBgColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrCmntTxt.DataBindings.Add("BackColor", this, "CommentTxtColor", false, DataSourceUpdateMode.OnPropertyChanged);
            btnClrCmntBg.DataBindings.Add("BackColor", this, "BackgroundColor", false, DataSourceUpdateMode.OnPropertyChanged);
            filePathTxtBox.DataBindings.Add("Text", this, "FilePath", false, DataSourceUpdateMode.OnPropertyChanged);
            chkDebugLogging.DataBindings.Add("Checked", this, "DebugLogging", false, DataSourceUpdateMode.OnPropertyChanged);
        }

        public void SetSettings(XmlNode node)
        {
            var element = (XmlElement)node;
            _legacyFilePath = SettingsHelper.ParseString(element["FilePath"]) ?? "";
            DebugLogging = SettingsHelper.ParseBool(element["DebugLogging"], false);
            BackgroundColor = SettingsHelper.ParseColor(element["BackgroundColor"], BackgroundColor);
            LevelUpTxtColor = SettingsHelper.ParseColor(element["LevelUpTxtColor"], LevelUpTxtColor);
            LevelUpBgColor = SettingsHelper.ParseColor(element["LevelUpBgColor"], LevelUpBgColor);
            ItemTrackingTxtColor = SettingsHelper.ParseColor(element["ItemTrackingTxtColor"], ItemTrackingTxtColor);
            ItemTrackingBgColor = SettingsHelper.ParseColor(element["ItemTrackingBgColor"], ItemTrackingBgColor);
            TeleportTxtColor = SettingsHelper.ParseColor(element["TeleportTxtColor"], TeleportTxtColor);
            TeleportBgColor = SettingsHelper.ParseColor(element["TeleportBgColor"], TeleportBgColor);
            DropTxtColor = SettingsHelper.ParseColor(element["DropTxtColor"], DropTxtColor);
            DropBgColor = SettingsHelper.ParseColor(element["DropBgColor"], DropBgColor);
            KillTxtColor = SettingsHelper.ParseColor(element["KillTxtColor"], KillTxtColor);
            KillBgColor = SettingsHelper.ParseColor(element["KillBgColor"], KillBgColor);
            SkipTxtColor = SettingsHelper.ParseColor(element["SkipTxtColor"], SkipTxtColor);
            SkipBgColor = SettingsHelper.ParseColor(element["SkipBgColor"], SkipBgColor);
            TrophyTxtColor = SettingsHelper.ParseColor(element["TrophyTxtColor"], TrophyTxtColor);
            CommentTxtColor = SettingsHelper.ParseColor(element["CommentTxtColor"], CommentTxtColor);
            TrophyBgColor = SettingsHelper.ParseColor(element["TrophyBgColor"], TrophyBgColor);
        }

        private static CustomVariable FindVariable(IRun run)
        {
            CustomVariable variable = null;
            run?.Metadata?.CustomVariables?.TryGetValue(NotesFileVariable, out variable);
            return variable;
        }

        private static void StoreInRun(IRun run, string path)
        {
            // Only permanent variables are saved with the splits.
            run.Metadata.CustomVariables[NotesFileVariable] = new CustomVariable(path, true);
            run.HasChanged = true;
        }

        /// <summary>
        /// Moves a path that an older version saved in the layout into the given splits, once,
        /// and forgets it afterwards. Splits that already have a path keep it.
        /// </summary>
        public void MigrateLegacyFilePath(IRun run)
        {
            if (string.IsNullOrEmpty(_legacyFilePath) || run == null)
                return;

            if (FindVariable(run) == null)
                StoreInRun(run, _legacyFilePath);

            _legacyFilePath = "";
        }

        /// <summary>
        /// Shows the path of the current splits in the text box; the splits may have changed
        /// since the settings control was created.
        /// </summary>
        public void RefreshFilePath()
        {
            filePathTxtBox.Text = FilePath;
        }

        public XmlNode GetSettings(XmlDocument document)
        {
            var parent = document.CreateElement("Settings");
            CreateSettingsNode(document, parent);
            return parent;
        }

        public int GetSettingsHashCode()
        {
            return CreateSettingsNode(null, null);
        }

        private int CreateSettingsNode(XmlDocument document, XmlElement parent)
        {
            return SettingsHelper.CreateSetting(document, parent, "Version", NotesComponentFactory.VersionText) ^
                SettingsHelper.CreateSetting(document, parent, "DebugLogging", DebugLogging) ^
                SettingsHelper.CreateSetting(document, parent, "BackgroundColor", BackgroundColor) ^
                SettingsHelper.CreateSetting(document, parent, "LevelUpTxtColor", LevelUpTxtColor) ^
                SettingsHelper.CreateSetting(document, parent, "LevelUpBgColor", LevelUpBgColor) ^
                SettingsHelper.CreateSetting(document, parent, "ItemTrackingTxtColor", ItemTrackingTxtColor) ^
                SettingsHelper.CreateSetting(document, parent, "ItemTrackingBgColor", ItemTrackingBgColor) ^
                SettingsHelper.CreateSetting(document, parent, "TeleportTxtColor", TeleportTxtColor) ^
                SettingsHelper.CreateSetting(document, parent, "TeleportBgColor", TeleportBgColor) ^
                SettingsHelper.CreateSetting(document, parent, "DropTxtColor", DropTxtColor) ^
                SettingsHelper.CreateSetting(document, parent, "DropBgColor", DropBgColor) ^
                SettingsHelper.CreateSetting(document, parent, "KillTxtColor", KillTxtColor) ^
                SettingsHelper.CreateSetting(document, parent, "KillBgColor", KillBgColor) ^
                SettingsHelper.CreateSetting(document, parent, "SkipTxtColor", SkipTxtColor) ^
                SettingsHelper.CreateSetting(document, parent, "SkipBgColor", SkipBgColor) ^
                SettingsHelper.CreateSetting(document, parent, "TrophyTxtColor", TrophyTxtColor) ^
                SettingsHelper.CreateSetting(document, parent, "TrophyBgColor", TrophyBgColor) ^
                SettingsHelper.CreateSetting(document, parent, "CommentTxtColor", CommentTxtColor);

        }

        private void ColorButtonClick(object sender, EventArgs e)
        {
            SettingsHelper.ColorButtonClick((Button)sender, this);
        }

        private void btnLoadNotes_Click(object sender, EventArgs e)
        {
            using (var loadNotesDialog = new OpenFileDialog())
            {
                loadNotesDialog.Filter = "Textfiles|*.txt";
                loadNotesDialog.Multiselect = false;
                loadNotesDialog.Title = "Select notes";

                if (loadNotesDialog.ShowDialog() == DialogResult.OK)
                {
                    FilePath = loadNotesDialog.FileName;
                    filePathTxtBox.Text = FilePath;
                }
            }
        }

        private void btnCreateNotes_Click(object sender, EventArgs e)
        {
            var run = CurrentState?.Run;
            string splitsPath = run?.FilePath;

            if (string.IsNullOrEmpty(splitsPath))
            {
                MessageBox.Show(this,
                    "The notes file is named after the splits file. Save your splits first, then try again.",
                    "Create notes file", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string notesPath = Path.ChangeExtension(splitsPath, ".notes");

            try
            {
                if (File.Exists(notesPath))
                {
                    var answer = MessageBox.Show(this,
                        Path.GetFileName(notesPath) + " already exists. It is not changed. Use it as the notes file?",
                        "Create notes file", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (answer != DialogResult.Yes)
                        return;
                }
                else
                {
                    File.WriteAllText(notesPath, BuildNotesTemplate(run), new UTF8Encoding(true));
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(this, "Cannot create " + notesPath + ": " + ex.Message,
                    "Create notes file", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            FilePath = notesPath;
            filePathTxtBox.Text = FilePath;
        }

        /// <summary>
        /// One empty section per split name, ready to be filled in. A name that appears several
        /// times gets one section only, because every name may be used once.
        /// </summary>
        private static string BuildNotesTemplate(IRun run)
        {
            var text = new StringBuilder();
            text.AppendLine("%%% Notes for " + Path.GetFileNameWithoutExtension(run.FilePath));
            text.AppendLine();

            var seen = new HashSet<string>();
            for (int i = 0; i < run.Count; i++)
            {
                string name = run[i].Name;
                if (!seen.Add(NotesMatcher.NormalizeKey(name)))
                    continue;

                text.AppendLine("---------------");
                text.AppendLine("!!!" + name);
                text.AppendLine("---------------");
                text.AppendLine();
            }

            return text.ToString();
        }

        private void btnReloadNotes_Click(object sender, EventArgs e)
        {
            ReloadRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
