using ExiledToolkit.Kit;
using Notifications.Core;
using Xunit;

namespace Notifications.Tests;

// The translation in use is one for the whole game, so these tests run on their own.
[CollectionDefinition(nameof(CommunityTranslationTests), DisableParallelization = true)]
public sealed class CommunityTranslationCollection
{
}

/// <summary>A player who uses a community translation sees the mod's words in it, and the list still sorts old notices right.</summary>
[Collection(nameof(CommunityTranslationTests))]
public sealed class CommunityTranslationTests : IDisposable
{
    public void Dispose() => Translation.Use("en", null);

    [Fact]
    public void AGameMessageSavedInEnglishOrChineseIsStillAGameMessageAfterATranslationIsPicked()
    {
        Translation.Use("fr-FR", new Dictionary<string, TranslatedText> { ["Game"] = new("Jeu") });

        var history = new History();

        history.Record(new ToastNote(1, new Note("Game", "Too tired", null, NoteKind.Info), Make.T0, false, false), null, null);
        history.Record(new ToastNote(2, new Note("游戏", "体力不足", null, NoteKind.Info), Make.T0, false, false), null, null);
        history.Record(new ToastNote(3, new Note(NoteTexts.Source(false), "Fatigue", null, NoteKind.Info), Make.T0, false, false), null, null);
        history.Record(new ToastNote(4, new Note("Storage Hub", "Full", null, NoteKind.Info), Make.T0, false, false), null, null);

        Assert.Equal("Jeu", NoteTexts.Source(false));
        Assert.Equal(new[] { "mod", "msg", "msg", "msg" }, PhoneViewTests.Rows(PhoneView.Json(history, false)).Select(row => row.GetProperty("cat").GetString()));
    }

    [Fact]
    public void AFallbackLineAndThePhoneWordsUseTheTranslation()
    {
        Translation.Use("fr-FR", new Dictionary<string, TranslatedText>
        {
            ["Wave {0} repelled"] = new("Vague {0} repoussee"),
            ["Clear list"] = new("Vider la liste"),
        });

        Assert.Equal("Vague 4 repoussee", NoteTexts.Wave(new FakeWords(), new Reopen.Wave(4, 30, 2, 1, "")).Title);

        using var view = System.Text.Json.JsonDocument.Parse(PhoneView.Json(new History(), false));

        Assert.Equal("Vider la liste", view.RootElement.GetProperty("text").GetProperty("clear").GetString());
        Assert.Equal("Keep", view.RootElement.GetProperty("text").GetProperty("no").GetString());
    }
}
