namespace DataverseAgentReadiness
{
    /// <summary>
    /// Public links shown by XrmToolBox (GitHub, help, about box). Kept in one place so they are easy to change.
    /// </summary>
    internal static class ProjectLinks
    {
        /// <summary>GitHub account that owns the repository.</summary>
        public const string GitHubUserName = "MAM365";

        /// <summary>GitHub repository name.</summary>
        public const string GitHubRepositoryName = "dataverse-agent-readiness";

        /// <summary>Full URL of the GitHub repository.</summary>
        public const string GitHubUrl = "https://github.com/" + GitHubUserName + "/" + GitHubRepositoryName;

        /// <summary>Website of the author, linked in the reports.</summary>
        public const string WebsiteUrl = "https://mustaphaamrani.com";

        /// <summary>Page opened by the Help button: the README, until the documentation article is published.</summary>
        public const string HelpUrl = GitHubUrl + "#readme";
    }
}
