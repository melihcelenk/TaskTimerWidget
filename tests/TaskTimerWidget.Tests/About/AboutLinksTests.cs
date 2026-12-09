using TaskTimerWidget.About;

namespace TaskTimerWidget.Tests.About
{
    public class AboutLinksTests
    {
        [Fact]
        public void Links_IncludeTheDevelopersWebsite()
        {
            Assert.Contains(AboutLinks.All, link => link.Uri == new Uri("https://melihcelenk.com/"));
        }

        [Fact]
        public void Links_KeepTheEmailTheAppSiteAndTheStorePage()
        {
            var uris = AboutLinks.All.Select(link => link.Uri.AbsoluteUri).ToList();

            Assert.Contains("mailto:info@melihcelenk.com", uris);
            Assert.Contains("https://melihcelenk.github.io/TaskTimerWidget/", uris);
            Assert.Contains(uris, uri => uri.StartsWith("https://apps.microsoft.com/detail/9NF0N9LN349G", StringComparison.Ordinal));
        }

        [Fact]
        public void Links_EachHaveALabel()
        {
            Assert.All(AboutLinks.All, link => Assert.False(string.IsNullOrWhiteSpace(link.Label)));
        }
    }
}
