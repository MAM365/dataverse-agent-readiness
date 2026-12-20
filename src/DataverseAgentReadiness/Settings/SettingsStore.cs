using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using XrmToolBox.Extensibility;

namespace DataverseAgentReadiness.Settings
{
    /// <summary>
    /// Reads and writes the settings with the <see cref="SettingsManager"/> of XrmToolBox: XML files in its settings folder,
    /// one for the tool and one per connection.
    /// </summary>
    internal sealed class SettingsStore
    {
        private const string UnreadableMessage = "The file is not a valid settings file.";

        private static readonly Type Owner = typeof(MainControl);

        private static string FilePath => Path.Combine(Paths.SettingsPath, Owner.Assembly.GetName().Name + ".xml");

        /// <summary>Why the settings file could not be read; null when there is no problem.</summary>
        public string LoadError { get; private set; }

        /// <summary>Returns the saved settings, or the defaults when there is no file or when it cannot be read.</summary>
        public PluginSettings Load()
        {
            try
            {
                LoadError = null;
                if (SettingsManager.Instance.TryLoad(Owner, out PluginSettings settings) && settings != null) return settings;

                // TryLoad returns false both without a file and with a damaged one.
                if (File.Exists(FilePath)) LoadError = UnreadableMessage;
                return new PluginSettings();
            }
            catch (Exception ex)
            {
                LoadError = ex.Message;
                return new PluginSettings();
            }
        }

        /// <summary>Saves the settings edited by the user. Replaces a file that could not be read.</summary>
        public void Save(PluginSettings settings)
        {
            SettingsManager.Instance.Save(Owner, settings);
            LoadError = null;
        }

        /// <summary>Returns the unique names of the solutions ticked for the last scan of a connection.</summary>
        public ICollection<string> LoadSolutions(Guid? connectionId)
        {
            if (!connectionId.HasValue) return new string[0];

            try
            {
                return SettingsManager.Instance.TryLoad(Owner, out ConnectionSettings settings, connectionId.ToString()) && settings?.Solutions != null
                    ? settings.Solutions
                    : new string[0];
            }
            catch (Exception)
            {
                // Only a convenience: the user ticks the solutions again and the next scan replaces the file.
                return new string[0];
            }
        }

        /// <summary>Saves the solutions ticked for a connection; does nothing for a connection without id.</summary>
        public void SaveSolutions(Guid? connectionId, IEnumerable<string> uniqueNames)
        {
            if (connectionId.HasValue)
                SettingsManager.Instance.Save(Owner, new ConnectionSettings { Solutions = uniqueNames.ToArray() }, connectionId.ToString());
        }
    }
}
