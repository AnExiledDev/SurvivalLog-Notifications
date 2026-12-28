using System;
using System.Collections.Generic;
using System.IO;
using ExiledToolkit;
using ExiledToolkit.Web;
using Notifications.Core;

namespace Notifications.Adapters;

/// <summary>
/// The plugin's contact with the phone app: it hands the page the history, and acts on the player's clicks there. All
/// members run on Unity's main thread.
/// </summary>
internal sealed class PhoneApp
{
    private const string ScriptResource = "Notifications.notifications.js";

    private readonly PageMailbox _messages = PageInbox.Listen(PageMessage.Prefix);
    private readonly PhoneSync _sync = new();
    private readonly PhoneList _list = new();
    private readonly Ledger _ledger;
    private readonly NoticeDesk _desk;
    private readonly Action<string> _log;
    private readonly HashSet<string> _reported = new();
    private readonly WebKeyboard _keyboard = new();
    private bool _hasSeenTyping;
    private string? _script;

    public PhoneApp(Ledger ledger, NoticeDesk desk, Action<string> log)
    {
        _ledger = ledger;
        _desk = desk;
        _log = log;
    }

    public void Tick(double now)
    {
        while (_messages.TryTake(out var message)) Handle(PageMessage.Parse(message));

        LetGoOfKeyboard();

        var step = _sync.Next(now, _ledger.Revision);

        switch (step)
        {
            case PhoneStep.Install:
                // A page the script goes into has none of the list yet.
                _list.Forget();
                Run(PageCalls.Install(Script(), View()), now);

                break;
            case PhoneStep.Update:
                Run(PageCalls.Set(View()), now);

                break;
            case PhoneStep.Probe:
                Run(PageCalls.Probe, now);

                break;
        }
    }

    private void Handle(PageMessage message)
    {
        switch (message)
        {
            case PageMessage.Open open:
                _desk.OpenRow(open.Seq);

                break;
            case PageMessage.Seen seen:
                _ledger.MarkSeen(seen.Mark);

                break;
            case PageMessage.Read read:
                _ledger.MarkRead(read.Seq);

                break;
            case PageMessage.Clear clear:
                _ledger.Clear(clear.Mark);

                break;
            case PageMessage.Focus focus:
                HoldKeyboard(focus.IsTyping);

                break;
            case PageMessage.NoScript:
                _sync.ScriptMissing();

                break;
            case PageMessage.Resync:
                _list.Forget();
                _sync.Resend();

                break;
            case PageMessage.Diag diag:
                LogOnce("diag:" + Before(diag.Text, ':'), "phone app: " + diag.Text);

                break;
            case PageMessage.Unknown unknown:
                LogOnce("unknown:" + Before(unknown.Text, '|'), "phone app sent a message this version does not know: " + unknown.Text);

                break;
        }
    }

    private void HoldKeyboard(bool isTyping)
    {
        _hasSeenTyping = false;

        if (isTyping) _keyboard.Claim();
        else _keyboard.Release();
    }

    /// <summary>
    /// A phone that closes takes its page away, and the search box with it, without a word from the page. The Toolkit
    /// watches the box too: once it has seen the typing and then sees it end, the keyboard goes back.
    /// </summary>
    private void LetGoOfKeyboard()
    {
        if (!_keyboard.IsClaimed) return;

        if (Typing.IsActive) _hasSeenTyping = true;
        else if (_hasSeenTyping) HoldKeyboard(false);
    }

    private string View() => _list.Json(_ledger.Current, new GameWords(NoteIcons.Get(_log)), GameState.Stamp()?.Day);

    private void Run(string javaScript, double now)
    {
        if (WebUi.TryRun(javaScript, out var failure)) return;

        _sync.NotSent(now);

        if (failure != null) LogOnce("run", "could not reach the phone page: " + failure.Message);
    }

    /// <summary>
    /// One line per kind of problem, keyed on its name rather than its text: an error text that carries changing values
    /// would otherwise log, and be kept, once per value.
    /// </summary>
    private void LogOnce(string kind, string line)
    {
        if (_reported.Add(kind)) _log(line);
    }

    /// <summary>The name a message starts with: the page's problem before its ':', or a message's verb before its '|'.</summary>
    private static string Before(string text, char mark)
    {
        var at = text.IndexOf(mark);

        return at < 0 ? text : text.Substring(0, at);
    }

    /// <summary>Read on first need: most launches send it once.</summary>
    private string Script()
    {
        if (_script != null) return _script;

        using var stream = typeof(PhoneApp).Assembly.GetManifestResourceStream(ScriptResource) ?? throw new InvalidOperationException(ScriptResource + " is not embedded");
        using var reader = new StreamReader(stream);

        return _script = reader.ReadToEnd();
    }
}
