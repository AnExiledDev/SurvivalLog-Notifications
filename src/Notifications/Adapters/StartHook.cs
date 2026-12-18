using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Notifications.Core;

namespace Notifications.Adapters;

/// <summary>
/// Tells the save follower when play starts and when it ends. AgentManager.StartBattle (0x310c360) runs at every start of play: a load, a
/// new game, a trip and the tutorial all reach it through BattleLogicWorld.StartBattle, its only caller. Its first 14
/// bytes have no relative jump or call. The hook runs in the middle of the game's load, so it only marks the start, and
/// the ticker reads the save on the frames after. GameSaveManager.BattleToMain runs when the player goes back to the main
/// menu, and its first 14 bytes have no relative jump or call either.
/// </summary>
internal static class StartHook
{
    private static SaveFollower? _follower;

    public static void Apply(PatchKit hooks, SaveFollower follower)
    {
        _follower = follower;

        if (!hooks.Patch(typeof(StartHook), typeof(AgentManager), nameof(AgentManager.StartBattle), new[] { typeof(GameSaveData), typeof(GameMode) },
                postfix: nameof(AfterStart), consequence: "which save is in play is read every frame instead"))
        {
            follower.CannotSeeStarts();
        }

        hooks.Patch(typeof(StartHook), typeof(GameSaveManager), "BattleToMain", null,
            postfix: nameof(AfterLeave), consequence: "the history is put away at the next start instead of on going back to the main menu");
    }

    private static void AfterLeave() => _follower?.PlayEnding();

    private static void AfterStart() => _follower?.PlayStarted();
}
