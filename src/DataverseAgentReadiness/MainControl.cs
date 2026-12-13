using System;
using System.Diagnostics;
using XrmToolBox.Extensibility;

namespace DataverseAgentReadiness
{
    /// <summary>
    /// Main user interface of the tool. Scan features are added from milestone M1 onwards.
    /// </summary>
    public partial class MainControl : PluginControlBase
    {
        /// <summary>Creates the control.</summary>
        public MainControl()
        {
            InitializeComponent();
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            CloseTool();
        }

        private void OnHelpClick(object sender, EventArgs e)
        {
            Process.Start(ProjectLinks.HelpUrl);
        }
    }
}
