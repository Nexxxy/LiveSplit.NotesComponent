using System;
using LiveSplit.Model;

namespace LiveSplit.UI.Components
{
    class NotesComponentFactory : IComponentFactory
    {
        public string ComponentName => "LiveNotes";

        public string Description => "Displays and highlights notes for the current split";

        public ComponentCategory Category => ComponentCategory.List;

        public IComponent Create(LiveSplitState state) => new NotesComponent(state);

        public string UpdateName => ComponentName;

        public string XMLURL => "";

        public string UpdateURL => "";

        /// <summary>
        /// The version of this assembly; it is set once, in the project file.
        /// </summary>
        public Version Version => PluginVersion;

        /// <summary>
        /// The version as "major.minor", as it is written into the layout settings.
        /// </summary>
        internal static string VersionText => $"{PluginVersion.Major}.{PluginVersion.Minor}";

        private static Version PluginVersion => typeof(NotesComponentFactory).Assembly.GetName().Version;
    }
}
