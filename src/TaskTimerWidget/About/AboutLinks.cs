namespace TaskTimerWidget.About
{
    /// <summary>A link shown in the About flyout.</summary>
    /// <param name="Label">The text shown for the link.</param>
    /// <param name="Uri">Where the link leads.</param>
    public sealed record AboutLink(string Label, Uri Uri);

    /// <summary>The links shown in the About flyout, in order.</summary>
    public static class AboutLinks
    {
        /// <summary>Gets every link of the About flyout.</summary>
        public static IReadOnlyList<AboutLink> All { get; } =
        [
            new("\u2709 info@melihcelenk.com", new Uri("mailto:info@melihcelenk.com")),
            new("\uD83C\uDF10 melihcelenk.com", new Uri("https://melihcelenk.com/")),
            new("\uD83D\uDCC4 Website", new Uri("https://melihcelenk.github.io/TaskTimerWidget/")),
            new("\u2B50 Rate", new Uri("https://apps.microsoft.com/detail/9NF0N9LN349G?hl=tr-tr&gl=TR&ocid=pdpshare")),
        ];
    }
}
