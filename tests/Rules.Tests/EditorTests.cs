using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Editor;
using Xunit;

namespace TwinDragons.Tests;

/// <summary>DuoCards の数値を書き換えるので、他のテストと同時には動かさない。</summary>
[CollectionDefinition("数値を書き換える", DisableParallelization = true)]
public class ChangesNumbers;

/// <summary>カード調整ツール。</summary>
[Collection("数値を書き換える")]
public sealed class EditorTests : IDisposable
{
    private readonly TuningCatalog _catalog = new(table =>
        File.ReadAllText(Path.Combine(Root(), $"src/TwinDragonsMod/TwinDragonsMod/localization/jpn/{table}.json")));
    private readonly string _folder = Directory.CreateTempSubdirectory().FullName;
    private string SaveFile => Path.Combine(_folder, "card-tuning.txt");

    public void Dispose()
    {
        _catalog.ApplyNumbers(new TuningData(), basics: true);
        Directory.Delete(_folder, true);
    }

    private TuningStore Store() => new(_catalog, SaveFile, data =>
    {
        _catalog.ApplyNumbers(data, basics: false);
        return Task.CompletedTask;
    });

    private static TuningStore.SaveRequest Request(int revision, Dictionary<string, int[]>? numbers = null, Dictionary<string, string>? texts = null) =>
        new(revision, numbers ?? [], texts ?? []);

    private IEnumerable<TextItem> AllTexts => _catalog.Cards.SelectMany(c => new[] { c.Title, c.Text }).Concat(_catalog.OtherTexts);

    [Fact]
    public void Every_text_survives_the_round_trip()
    {
        foreach (var t in AllTexts)
        {
            var friendly = FriendlyText.FromGame(t.Default, t.Numbers);
            Assert.DoesNotContain("[", friendly);
            Assert.DoesNotContain(":", friendly);
            Assert.Equal(t.Default, FriendlyText.ToGame(friendly, t.Numbers));
        }
    }

    [Fact]
    public void Labels_within_one_text_are_different_and_translated()
    {
        foreach (var t in AllTexts)
        {
            Assert.Equal(t.Numbers.Count, t.Numbers.Select(n => n.Label).Distinct().Count());
            Assert.All(t.Numbers, n => Assert.NotEqual(n.Name, n.Label));
        }
    }

    [Theory]
    [InlineData("{ためし}ダメージ")]
    [InlineData("【金色")]
    [InlineData("金色】")]
    [InlineData("{ダメージ")]
    [InlineData("[red]赤[/red]")]
    [InlineData("〈{ダメージ}〉")]
    [InlineData("  ")]
    public void Broken_text_is_refused(string text) =>
        Assert.Throws<TextMistake>(() => FriendlyText.ToGame(text, _catalog.Cards[0].Text.Numbers));

    [Fact]
    public async Task Saved_numbers_reach_the_cards_and_come_back_after_restart()
    {
        var (status, _) = await Store().Save(Request(1, new() { ["DuoStrike.Damage"] = [7, 11], ["DuoStrike.Cost"] = [2, 1], ["StartBlow"] = [9] }));
        Assert.Equal(200, status);
        Assert.Equal((new Num(7, 11), 2, -1), (DuoCards.Strike.Vars[V.Damage], DuoCards.Strike.Cost, DuoCards.Strike.UpgradeCostBy));
        Assert.Equal(4, DuoCards.StartBlow);

        var again = Store();
        Assert.Null(again.Load());
        _catalog.ApplyNumbers(again.Data, basics: true);
        Assert.Equal(9, DuoCards.StartBlow);

        await again.Save(Request(1));
        Assert.Equal((new Num(6, 9), 1, 0), (DuoCards.Strike.Vars[V.Damage], DuoCards.Strike.Cost, DuoCards.Strike.UpgradeCostBy));
    }

    [Fact]
    public async Task One_mistake_saves_nothing()
    {
        var (status, _) = await Store().Save(Request(1, new() { ["DuoStrike.Damage"] = [7, 11], ["DuoWhirlKick.Hits"] = [0, 2] }));
        Assert.Equal(400, status);
        Assert.False(File.Exists(SaveFile));
        Assert.Equal(new Num(6, 9), DuoCards.Strike.Vars[V.Damage]);
    }

    [Fact]
    public async Task An_older_page_cannot_overwrite()
    {
        var store = Store();
        await store.Save(Request(1, new() { ["DuoStrike.Damage"] = [7, 11] }));
        Assert.Equal(409, (await store.Save(Request(1))).Status);
        Assert.Equal(new Num(7, 11), DuoCards.Strike.Vars[V.Damage]);
    }

    [Fact]
    public void A_damaged_or_old_file_does_not_stop_the_game()
    {
        File.WriteAllText(SaveFile, "{ こわれた");
        var store = Store();
        Assert.NotNull(store.Load());
        Assert.Empty(store.Data.Numbers);
        Assert.True(File.Exists(SaveFile + ".broken"));

        File.WriteAllText(SaveFile, """
            {"numbers":{"DuoGone.Damage":[1,2],"DuoStrike.Damage":[7],"DuoDefend.Block":[6,8]},
             "texts":{"cards/TWINDRAGONSMOD-DUO_STRIKE.description":"{Nothing:diff()}"}}
            """);
        store = Store();
        Assert.Null(store.Load());
        Assert.Equal(["DuoDefend.Block"], store.Data.Numbers.Keys);
        Assert.Empty(store.Data.Texts);
    }

    [Fact]
    public void The_shortcut_opens_the_right_port() =>
        Assert.Contains($":{EditorServer.DefaultPort}/", File.ReadAllText(Path.Combine(Root(), "src/TwinDragonsMod/CardEditor/card-editor.url")));

    private static string Root()
    {
        var at = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(at!.FullName, "README.md")) || !Directory.Exists(Path.Combine(at.FullName, "src"))) at = at.Parent;
        return at.FullName;
    }
}
