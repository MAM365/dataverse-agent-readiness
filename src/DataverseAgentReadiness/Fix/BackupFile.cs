using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DataverseAgentReadiness.Export;

namespace DataverseAgentReadiness.Fix
{
    /// <summary>File with the old and new descriptions, saved before they are written. There is no automatic undo.</summary>
    public static class BackupFile
    {
        /// <summary>Returns the file name. It has only the date: the name of an environment is often a part of its address. The .gitignore file excludes it.</summary>
        public static string GetName(DateTime localTime) => "AgentReadiness_backup_" + localTime.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv";

        /// <summary>Returns the CSV text, one row per description.</summary>
        public static string CreateText(IEnumerable<DescriptionChange> changes)
        {
            if (changes == null) throw new ArgumentNullException(nameof(changes));

            var text = new StringBuilder();
            CsvExporter.AppendRow(text, new[] { "Table", "Column", "LanguageCode", "OldDescription", "NewDescription" });
            foreach (var change in changes)
                CsvExporter.AppendRow(text, new[] { change.TableName, change.ColumnName, change.LanguageCode.ToString(CultureInfo.InvariantCulture), change.OldText, change.NewText });
            return text.ToString();
        }

        /// <summary>Writes the file in UTF-8, with the byte order mark that Excel needs.</summary>
        public static void Write(string path, IEnumerable<DescriptionChange> changes) => File.WriteAllText(path, CreateText(changes), new UTF8Encoding(true));
    }
}
