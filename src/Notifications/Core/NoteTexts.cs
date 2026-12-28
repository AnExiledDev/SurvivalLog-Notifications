using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ExiledToolkit.Kit;

namespace Notifications.Core;

/// <summary>The game's words, as the adapter reads them. Each lookup is null when the game has no text for it.</summary>
public interface IGameWords
{
    bool IsChinese { get; }

    /// <summary>A text from the game's constant text table, by its ID, in the game's language.</summary>
    string? Constant(string id);

    string? ItemName(int configId);
}

/// <summary>One number a popup showed, such as "Kills 38" or "Planning Points +2". Up is a gain.</summary>
public sealed record NoteStat(string Label, string Value, bool IsUp);

/// <summary>
/// What each notice says, and every line the mod shows. The game's text comes first, so a toast reads like the popup it
/// stands for; the fallbacks here are used only when the game has no text for a line.
/// </summary>
public static class NoteTexts
{
    public const int MostItemsListed = 6;

    private static readonly Regex Tag = new("<[^<>]*>", RegexOptions.Compiled);
    private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);

    /// <summary>A line the game has text for, by its id in the game's text table, and the line to use when the game has none.</summary>
    public sealed record GameLine(string Id, Phrase Fallback);

    public static readonly GameLine AteCraving = new("WishText3", new("You ate food you've been craving ({0}).", "终于吃到了盼望已久的【{0}】"));
    public static readonly GameLine WishDone = new("WishPool_FinishedText", new("Finally did what I'd been wanting to do.", "终于做了一直想做的事。"));
    public static readonly GameLine PlanningPoints = new("SR_UI_WishFinished_0", new("+{0} Planning Points", "信念点+{0}"));
    public static readonly GameLine SurvivalPoints = new("SR_Web_WishFinished_2", new("Survival points", "生存点"));
    public static readonly GameLine WishFulfilled = new("SR_Web_WishFinished_0", new("Wish fulfilled", "愿望达成"));
    public static readonly GameLine FirstCooked = new("SR_RewardList_NewDishTitle", new("First time cooked", "初次烹成"));
    public static readonly GameLine Harvest = new("SR_RewardList_BumperTitle", new("Harvest x{0}", "丰收 x{0}"));
    public static readonly GameLine Obtained = new("UI_AddItemPop_0", new("Obtained", "获得物品"));
    public static readonly GameLine Kills = new("SR_Web_TowerWaveReport_2", new("Kills", "击杀"));
    public static readonly GameLine EquipmentWear = new("SR_Web_TowerWaveReport_3", new("Equipment wear", "装置损耗"));
    public static readonly GameLine DoorWear = new("SR_Web_TowerWaveReport_4", new("Door and window wear", "门窗损耗"));
    public static readonly GameLine Supplies = new("SR_Web_TowerWaveReport_5", new("Supplies", "补给"));
    public static readonly GameLine WaveRepelled = new("SR_Web_TowerWaveReport_0", new("Wave {0} repelled", "第{0}波已击退"));
    public static readonly GameLine Proficiency = new("SR_Web_SkillLevelUpPopup_0", new("Proficiency increase", "熟练度提升"));
    public static readonly GameLine SystemUnlocked = new("SR_Web_CoreUI_SystemUnlockCap", new("System unlocked", "系统解锁"));
    public static readonly GameLine SurvivorUnlocked = new("SR_Web_CoreUI1_83", new("New survivor unlocked", "新幸存者已解锁"));
    public static readonly GameLine ChooseSurvivor = new("SR_Web_CoreUI1_84", new("Choose them from the main menu when you pick a survivor", "可在主菜单「选择幸存者」中开启"));

    /// <summary>The source shown on a notice the game raised.</summary>
    public static readonly Phrase GameSource = new("Game", "游戏");

    public static readonly Phrase DroneArrived = new("Drone delivery arrived", "无人机送货到了");
    public static readonly Phrase BasketBackTitle = new("The basket is back", "篮子回来了");
    public static readonly Phrase BasketBackBody = new("The return gifts are in the basket.", "回礼已经放在篮子里。");

    /// <summary>{0} is how many more kinds of item there are than the list shows.</summary>
    public static readonly Phrase MoreKinds = new("+{0} more", "另有 {0} 种");

    /// <summary>The skill's new level after its name.</summary>
    public static readonly Phrase Level = new("Lv.{0}", "Lv.{0}");

    /// <summary>What goes between the parts of a notice on one line.</summary>
    public static readonly Phrase Comma = new(", ", "，");

    /// <summary>The app's name on the phone.</summary>
    public static readonly Phrase PhoneLabel = new("Notifications", "通知");

    /// <summary>The phone app's words, by the key its script reads them under.</summary>
    public static readonly (string Key, Phrase Phrase)[] PhoneWords =
    {
        ("title", PhoneLabel),
        ("new", new("{0} new", "{0} 条未读")),
        ("all", new("All", "全部")),
        ("unread", new("Unread", "未读")),
        ("popup", new("Popups", "弹窗")),
        ("msg", new("Messages", "提示")),
        ("mod", new("Mods", "模组")),
        ("today", new("Today", "今天")),
        ("open", new("Open popup", "打开弹窗")),
        ("openPlain", new("Open", "打开")),
        ("markRead", new("Mark all read", "全部已读")),
        ("clear", new("Clear list", "清空列表")),
        ("clearAsk", new("Clear the list?", "清空列表？")),
        ("yes", new("Clear", "清空")),
        ("no", new("Keep", "保留")),
        ("kept", new("Notices for this save: {0} of {1}", "本存档的通知：{0} / {1}")),
        ("more", MoreKinds),
        ("hintPopup", new("Opens the popup as usual", "正常打开弹窗")),
        ("hintNone", new("No popup for this notice", "此通知没有弹窗")),
        ("emptyTitle", new("No notices yet", "暂无通知")),
        ("emptyHint", new("Popups, game messages and mod notices from this save will show here.", "本存档的弹窗、游戏提示和模组通知都会显示在这里。")),
        ("emptyFilter", new("Nothing in this filter", "此分类暂无通知")),
        ("seeAll", new("See all", "查看全部")),
        ("recent", PhoneLabel),
        ("search", new("Search notices", "搜索通知")),
        ("emptySearch", new("Nothing matches.", "没有匹配项。")),
        ("game", GameSource),
    };

    public static string Source(bool isChinese) => GameSource.Pick(isChinese);

    /// <summary>
    /// Whether a saved notice came from the game. The history keeps the source as it was shown, so a notice saved in
    /// another language still counts.
    /// </summary>
    public static bool IsGameSource(string? source) => source == GameSource.En || source == GameSource.Zh || source == GameSource.Pick(false) || source == GameSource.Pick(true);

    public static Note Wish(IGameWords words, Reopen.Wish wish, string? buffName)
    {
        var parts = new List<string?>();

        if (wish.ItemConfigId > 0)
        {
            parts.Add(Fill(Word(words, AteCraving), Name(words, wish.ItemConfigId)));
        }
        else
        {
            parts.Add(Word(words, WishDone));
        }

        if (wish.FaithValue > 0) parts.Add(Fill(Word(words, PlanningPoints), Number(wish.FaithValue)));

        if (wish.SurvivalValue > 0) parts.Add(Word(words, SurvivalPoints) + " +" + Number(wish.SurvivalValue));

        parts.Add(buffName);

        return new Note(Source(words.IsChinese), Word(words, WishFulfilled), Join(words, parts), NoteKind.Success);
    }

    public static Note Items(IGameWords words, Reopen.Items items)
    {
        var title = items.Presentation == "newDish"
            ? Word(words, FirstCooked)
            : items.BumperCount > 0
                ? Fill(Word(words, Harvest), Number(items.BumperCount))
                : Word(words, Obtained);

        return new Note(Source(words.IsChinese), title, Join(words, new[] { items.Desc, ItemLines(words, items.Stacks) }), NoteKind.Success);
    }

    public static Note Wave(IGameWords words, Reopen.Wave wave)
    {
        var parts = new List<string?>
        {
            Word(words, Kills) + " " + Number(wave.KillCount),
            Word(words, EquipmentWear) + " " + Number(wave.DeviceDamage),
            Word(words, DoorWear) + " " + Number(wave.StructureDamage),
        };

        if (Plain(wave.RewardText) is { Length: > 0 } reward) parts.Add(Word(words, Supplies) + " " + reward);

        var title = Fill(Word(words, WaveRepelled), Number(wave.WaveIndex));

        return new Note(Source(words.IsChinese), title, Join(words, parts), NoteKind.Success);
    }

    /// <summary>The level-up popup's heading and lines: the skill, its new level, then what the level unlocks.</summary>
    public static Note Skill(IGameWords words, Reopen.Skill skill)
    {
        var name = Plain(Field(skill, "SystemName"));
        var level = Plain(Field(skill, "NewLevel"));
        var heading = Word(words, Proficiency);
        var title = string.Join(" ", new[] { heading, name, string.IsNullOrEmpty(level) ? null : Level.Say(words.IsChinese, level) }.Where(part => !string.IsNullOrEmpty(part)));
        var lines = (Field(skill, "UnlockedAbility") ?? "").Split('\n').Select(Plain).ToList();

        return new Note(Source(words.IsChinese), title, Join(words, lines), NoteKind.Success);
    }

    public static Note Drone(IGameWords words, IReadOnlyList<ItemStack> cargo) =>
        new(Source(words.IsChinese), DroneArrived.Pick(words.IsChinese), ItemLines(words, cargo), NoteKind.Info);

    /// <summary>The neighbor's or companion's basket came back with return gifts in it.</summary>
    public static Note BasketBack(bool isChinese) =>
        new(Source(isChinese), BasketBackTitle.Pick(isChinese), BasketBackBody.Pick(isChinese), NoteKind.Info);

    /// <summary>A game toast's text as one line, or null when nothing is left to show.</summary>
    public static Note? PopText(bool isChinese, string? text) =>
        Plain(text) is { Length: > 0 } line ? new Note(Source(isChinese), line, null, NoteKind.Info) : null;

    public static Note SystemUnlock(IGameWords words, string? systemName, string? tips) =>
        new(Source(words.IsChinese), Word(words, SystemUnlocked), Join(words, new[] { systemName, tips }), NoteKind.Success);

    public static Note CharacterUnlock(IGameWords words, string? survivorName) =>
        new(Source(words.IsChinese), Word(words, SurvivorUnlocked),
            Join(words, new[] { survivorName, Word(words, ChooseSurvivor) }),
            NoteKind.Success);

    /// <summary>The wish popup's first line: the item longed for, or the thing done.</summary>
    public static string WishLine(IGameWords words, Reopen.Wish wish) =>
        wish.ItemConfigId > 0
            ? Fill(Word(words, AteCraving), Name(words, wish.ItemConfigId))
            : Word(words, WishDone);

    public static IReadOnlyList<NoteStat> WishStats(IGameWords words, Reopen.Wish wish)
    {
        var stats = new List<NoteStat>();

        if (wish.FaithValue > 0)
        {
            var faith = Fill(Word(words, PlanningPoints), "").Trim().Trim('+').Trim();

            stats.Add(new NoteStat(faith, "+" + Number(wish.FaithValue), true));
        }

        if (wish.SurvivalValue > 0) stats.Add(new NoteStat(Word(words, SurvivalPoints), "+" + Number(wish.SurvivalValue), true));

        return stats;
    }

    public static IReadOnlyList<NoteStat> WaveStats(IGameWords words, Reopen.Wave wave) => new[]
    {
        new NoteStat(Word(words, Kills), Number(wave.KillCount), false),
        new NoteStat(Word(words, EquipmentWear), Number(wave.DeviceDamage), false),
        new NoteStat(Word(words, DoorWear), Number(wave.StructureDamage), false),
    };

    /// <summary>The supplies line of a wave report, or null when the wave gave none.</summary>
    public static string? WaveSupplies(IGameWords words, Reopen.Wave wave) =>
        Plain(wave.RewardText) is { Length: > 0 } reward ? Word(words, Supplies) + " " + reward : null;

    /// <summary>An item's name in the game's language, or its number when the game has no name for it.</summary>
    public static string ItemName(IGameWords words, int configId) => Name(words, configId);

    /// <summary>Up to <see cref="MostItemsListed"/> items as "name xN", then how many more there are.</summary>
    public static string ItemLines(IGameWords words, IReadOnlyList<ItemStack> stacks)
    {
        var shown = stacks.Take(MostItemsListed).Select(stack => Name(words, stack.ConfigId) + " x" + Number(stack.Count)).ToList();
        var hidden = stacks.Count - shown.Count;

        if (hidden > 0) shown.Add(MoreKinds.Say(words.IsChinese, Number(hidden)));

        return string.Join(Comma.Pick(words.IsChinese), shown);
    }

    /// <summary>Text without the game's rich-text tags, on one line, trimmed.</summary>
    public static string? Plain(string? text) => text == null ? null : Spaces.Replace(Tag.Replace(text, ""), " ").Trim();

    /// <summary>Puts values in "{0}", "{1}" places. Unlike string.Format it never throws on a stray brace in game text.</summary>
    public static string Fill(string format, params string?[] values)
    {
        var filled = new StringBuilder(format);

        for (var i = 0; i < values.Length; i++)
        {
            filled.Replace("{" + i.ToString(CultureInfo.InvariantCulture) + "}", values[i] ?? "");
        }

        return filled.ToString();
    }

    private static string Word(IGameWords words, GameLine line) =>
        Plain(words.Constant(line.Id)) is { Length: > 0 } text ? text : line.Fallback.Pick(words.IsChinese);

    private static string Name(IGameWords words, int configId) =>
        Plain(words.ItemName(configId)) is { Length: > 0 } name ? name : "#" + Number(configId);

    private static string? Field(Reopen.Skill skill, string name) => skill.Fields.TryGetValue(name, out var value) ? value : null;

    /// <summary>
    /// The parts that have text, on one line with commas. A part that ends in a period loses it when another part follows,
    /// so "Done." and "+3" read "Done, +3".
    /// </summary>
    public static string? Join(IGameWords words, IEnumerable<string?> parts)
    {
        var kept = parts.Select(Plain).OfType<string>().Where(part => part.Length > 0).ToList();

        if (kept.Count == 0) return null;

        var lines = kept.Select((part, i) => i < kept.Count - 1 ? WithoutPeriod(part) : part);

        return string.Join(Comma.Pick(words.IsChinese), lines);
    }

    /// <summary>The text without one closing period, English or Chinese. An ellipsis ("...") keeps its dots.</summary>
    private static string WithoutPeriod(string text) =>
        text.EndsWith('。') || (text.EndsWith('.') && !text.EndsWith("..", StringComparison.Ordinal)) ? text[..^1] : text;

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
