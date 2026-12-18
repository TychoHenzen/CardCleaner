namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

internal static class BiomePreviewRules
{
    internal static PreviewAction ActionFor(bool previewReady, int cardCount)
    {
        if (!previewReady)
            return PreviewAction.Nothing;

        return cardCount == 0 ? PreviewAction.Clear : PreviewAction.Distribute;
    }
}
