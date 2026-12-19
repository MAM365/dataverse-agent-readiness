using System.Reflection;
using Microsoft.Xrm.Sdk;

namespace DataverseAgentReadiness.Tests
{
    /// <summary>
    /// Builds SDK metadata objects for tests. Many SDK metadata properties have internal setters, so they are set by reflection.
    /// </summary>
    internal static class SdkObjects
    {
        public static T With<T>(this T target, string propertyName, object value)
        {
            var property = target.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            property.SetValue(target, value, null);
            return target;
        }

        public static Label Label(string text, int languageCode = 1033)
        {
            var localized = new LocalizedLabel(text, languageCode);
            return new Label(localized, new[] { localized });
        }
    }
}
