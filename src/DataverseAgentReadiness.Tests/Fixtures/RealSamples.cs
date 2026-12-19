using System.IO;

namespace DataverseAgentReadiness.Tests.Fixtures
{
    /// <summary>
    /// Responses exported from a real trial environment, with the organization URL replaced.
    /// </summary>
    internal static class RealSamples
    {
        /// <summary>Body of <c>GET [org]/api/data/v9.2/searchstatus</c> with Dataverse search provisioned.</summary>
        public static string SearchStatusWebApiResponse => Read("searchstatus-webapi.json");

        private static string Read(string resourceName)
        {
            using (var stream = typeof(RealSamples).Assembly.GetManifestResourceStream(resourceName))
            using (var reader = new StreamReader(stream))
            {
                return reader.ReadToEnd();
            }
        }
    }
}
