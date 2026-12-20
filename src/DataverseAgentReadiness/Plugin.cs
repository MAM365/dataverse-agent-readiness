using System.ComponentModel.Composition;
using XrmToolBox.Extensibility;
using XrmToolBox.Extensibility.Interfaces;

namespace DataverseAgentReadiness
{
    /// <summary>
    /// MEF entry point discovered by XrmToolBox. Describes the tool and creates its main control.
    /// </summary>
    [Export(typeof(IXrmToolBoxPlugin))]
    [ExportMetadata("Name", PluginName)]
    [ExportMetadata("Description", PluginDescription)]
    [ExportMetadata("SmallImageBase64", SmallImageBase64)]
    [ExportMetadata("BigImageBase64", BigImageBase64)]
    [ExportMetadata("BackgroundColor", "White")]
    [ExportMetadata("PrimaryFontColor", "#005C9E")]
    [ExportMetadata("SecondaryFontColor", "Gray")]
    public class Plugin : PluginBase, IGitHubPlugin, IHelpPlugin, IAboutPlugin
    {
        /// <summary>Tool name displayed in XrmToolBox.</summary>
        public const string PluginName = "Dataverse Agent Readiness";

        /// <summary>Tool description displayed in XrmToolBox.</summary>
        public const string PluginDescription = "Scores how understandable and safe your Dataverse metadata is for AI agents (Copilot Studio, Microsoft 365 Copilot) and helps fix it.";

        /// <summary>32x32 PNG icon, base64 encoded.</summary>
        public const string SmallImageBase64 = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAJfSURBVFhHtVctTFxBEF5ZgUC2DkWQTWqQyCqCBHbJVVSQtKKigpCQYFAkIE/w9m0TTNM0bSpKTZO2qUC0CQIF5nDgCAp55JvHcLs7++72Hu++5OOOnd2Z2fnZ3VOqCTpuRmm3EBBjE4U5eKlM2VXaXipT9pPU9lqtlU6ZYll13JNYRTNgd8aeCGOjSI4Wr2J1+ei4aaXLH0Lx2LQn46dnxc0pY3tSWUMiNYhkFmAcC2Ilj6W2t1RHQ4Gwt7nzmNgYNlgLU/4Si1qn7aU7xBRLcvKEqO1GbF41arWmRD103FPPeN7u33w4Jr7Y+pYcZy7sHIm1gtpuDxyg0ysxyePs+899RvH7LJAxYBwyYPPTf6EjpD2ujKMgMtoOCoHzyxv6nHp9KByo+7+WlIZV91wIEoRh0HT/kPLFvZ8PMt8gHAMwN9YhiXOhumQSwgE5/IjCs7cf6bufBgZS8OXfRf/v2RWtifVI4q7AHyEIyeHf/X5KRhicBgbPgxOxjiSpEFeLdSGIyHnnKocBgNPAwHc46cuGkhwY0YJoKcAPeTzmO8ApgtN+oSaJzSvt5oXAY92OGFx07IC/BtGK9YUslu7vfdxUsbAiqh6KsDN/HA7xOKeGZTyGtbG+gOhAQisPj3Fpe4OTMKMQJ8DuwAGcSBmnYat8CD9D23di0qSoy6+hcaC6E+qf3G2xuoprHqloySEd0Q6L5dhsCEwQi1pi8iWUAu6HtiORbZxRpePxnUEbGRX2OqA9TbkvlOYS1T70GZ4LVC0OjpzfDOgkPPGyfwmNC/rZRjWyHZDG3Hw8fRTuAJJhhjcrXfMZAAAAAElFTkSuQmCC";

        /// <summary>80x80 PNG icon, base64 encoded.</summary>
        public const string BigImageBase64 = "iVBORw0KGgoAAAANSUhEUgAAAFAAAABQCAYAAACOEfKtAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAVLSURBVHhe7Z0/jNRGFMZdUlBQJh1VRJkyJWWqiPKCN7orKJBIkSJFlIoGUSBBeQX2GokiURRBBTSRLojiikS6ggJBc3TQRakoD33j3dvZb96sx/Ybr732J/2a9czszdv58+bNeC5J+qT94oskLa5uZL+4zNnGqf3iUjLLDpIf5kUymx8ls/lZPfLjJJ3/llzPbo7HqKhomv/UzGBV5CdJmv+SfF9c4a8dtkqj3TYVdCodi/w0mc0fDNuYGM9m80O3ch2Tzp8Oy5AY29Di0vyTU5ntcmh+1N5qv7hgxrc0/0/44/tB+aPeNT9yr5QW3yzGHfeP7iPmR872uBrbEdyI/nXXUB5wdbpVHyaJtmCS6bxLGyc4hi+3LfKT7pzx68XXgxrvQsG4iKViVMF4fZ5l22LG8offcrV1ZLrtDrY8Bg1EvTvDx9upMa+K/I3uxLILs21d0vkLNkMzwc/jwsfDXTZHPZkg5mCdZCWarljKte0Ht8CRgQbUKAhRBj7dAsdJzSWf2ZvYYX+vLmiF8IGDBYtzIWMHa+Ygla1v5BOHh6BWiJ0uzjixID9mc63LBAo408Q62TU220pwHJ0ME2ugh3o1hmBBW0q/8AKbLjFbf5x4woMU8jKb35xwQgTHURxhhuGEEzJY4q6pPEXgJlTm3rPXZ5K+/PF3Jy3z5J/3nM3Ruw//m3Szw5dnF288dspQBVu55+ogZIUK+YQKc3omxICsq3eeO+UoYoW6sExxE6jy3f2/uH7nevX2o5OeaWJAKKR1NyM/WRkQIWwngS7Z32+5bmuqqmhTA2LY4LJUgDuzMqCQQBGp+7JBbj06dvLZcHrIfv7Vz396fyQuSw0TJ+zA/+Pui4r++se/a59hAuB8NlUGXCKJ0+gBfxBhe+eBLhjjbGHSQIth4TPOuyTUgKHpdMgOErM4dh7ogbGNtRzv0OpsoVVy/iUhhpG+C/k4nRqI2hsr8gNF0Nps2TMu+4WbunGVAeGy8A8CYfjgstTA6i22Abn72pMFKs3ydWPJgFXCWMvlqGIMGNGJDhnnWL5uXNeAvnJUid0CQ2Zadj2kNCDUgMhf5VOqsTDgnvNACR6TpFbBLg4kLcFCDQhFc54ZvJcSy42Rum+oJANIBsTncNJ5MoKkMvSBGxNpH0SqVB1xeT4DbnoutWRdsD9SHl0THrajrbjykoHs55IPCEUNa52/wKN8BkZyT+qKu2CVAQFcJJY07qpxvjeCs3D8sAVS92X3hZFkPw8xIFobT1xQ1Xc3I3+zisYo7odIkRefa2IjGd3uxiEGBNKsHhJvrM3avojiRCJVIKQbSd3eXkmEGtCXNiTqXQ/eYFfaE2bHGArtQpKWk4BkFM6/xOdCqTnY4t7wdCIrHPGkViSHejeBAy1pOlQZhvcViPICCDfDhM0Rm20lxPjdDBM2CP9tVKeXQwwMrNic2Zdl3j4XMk/UeGekg5MKw8M+iVAlxZXJ7sArjypNM7LNhpnXp+l1hxVBrzdIQsyfCxsfh2yWehr3eyNH1W5LlUzIf4zHf/NT/5KtrswRYJ1w1yBATED9wjI42KOZVOq6LKGKuAnfG8xmeUwhFrarLTG68ZYqu7PqVuhWKW9zi9RtfSonlh2I3OSnzR3ltjIXUwzZT8yP9VyVNhrmBRW4ErSlk6wp+E2DCIPh/unYt7S1Ubm718N7tvAyUdcTRRuZ0//x34CqBN5C5T5Gn1UeId5Ci8xPFtfE92ica6Pl3fkYJ2M54jhlNoq79U2EJ7tWRr1bBCnQPY0blR30wx3Zpszkk+0tbkH3Y1qx+bcYveianwGwsH/SxEgX9AAAAABJRU5ErkJggg==";

        /// <inheritdoc />
        public string RepositoryName => ProjectLinks.GitHubRepositoryName;

        /// <inheritdoc />
        public string UserName => ProjectLinks.GitHubUserName;

        /// <inheritdoc />
        public string HelpUrl => ProjectLinks.HelpUrl;

        /// <inheritdoc />
        public void ShowAboutDialog()
        {
            using (var form = new Ui.AboutForm()) form.ShowDialog();
        }

        /// <inheritdoc />
        public override IXrmToolBoxPluginControl GetControl()
        {
            return new MainControl();
        }
    }
}
