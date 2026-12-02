using Markdig;

namespace Rag.Blazor.Services;

public static class MarkdownConverter
{
    // Raw HTML is disabled so model output cannot inject markup or scripts into the page.
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    public static string ToHtml(string markdown) => Markdown.ToHtml(markdown, Pipeline);
}
