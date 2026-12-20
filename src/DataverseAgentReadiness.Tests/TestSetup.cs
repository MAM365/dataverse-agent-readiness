using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using XrmToolBox.Extensibility;

namespace DataverseAgentReadiness.Tests
{
    /// <summary>Keeps the tests away from the XrmToolBox folder of the user.</summary>
    [TestClass]
    public static class TestSetup
    {
        private static readonly string RootFolder = Path.Combine(Path.GetTempPath(), "DataverseAgentReadiness.Tests");

        [AssemblyInitialize]
        public static void RedirectXrmToolBoxFolder(TestContext context)
        {
            Directory.CreateDirectory(RootFolder);
            Paths.OverrideRootPath(RootFolder);
            ClearSettings();
        }

        /// <summary>Deletes the settings written by a test.</summary>
        public static void ClearSettings()
        {
            StringAssert.StartsWith(Paths.SettingsPath, RootFolder);
            if (Directory.Exists(Paths.SettingsPath)) Directory.Delete(Paths.SettingsPath, true);
        }
    }
}
