using System.Reflection;
using Downfall.DownfallCode.Abstract;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using Environment = System.Environment;

namespace Downfall.DownfallCode.Tests;

/// <summary>
///     Workload for an external sampling profiler (<c>build/profile.ps1</c> runs it under <c>dotnet-trace</c>). It measures
///     nothing itself: with <c>DOWNFALL_PROFILE=1</c> the windowed (not headless) game starts a real run as the character
///     named by <c>DOWNFALL_PROFILE_CHAR</c>, enters a real combat room and plays every card of its pool, then waits
///     <c>DOWNFALL_PROFILE_HOLD_SECONDS</c> (dotnet-trace only resolves method names while the process is alive) and quits.
///     <c>DOWNFALL_PROFILE_FILTER</c> optionally narrows the cards.
/// </summary>
public static class ProfileRun
{
	private static bool _started;

	public static bool Armed => Environment.GetEnvironmentVariable("DOWNFALL_PROFILE") == "1";

	public static void Start()
	{
		if (!Armed || _started) return;
		_started = true;
		Callable.From(() => TaskHelper.RunSafely(RunAsync())).CallDeferred();
	}

	private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

	private static async Task Frames(int count)
	{
		for (var i = 0; i < count; i++) await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
	}

	private static bool HasNode<T>(Node root) where T : Node => root is T || root.GetChildren().Any(HasNode<T>);

	// The parameters of NGame.StartNewSingleplayerRun differ between game versions, so fill them by type.
	private static Task StartRun(Player player, CharacterModel character, List<ActModel> acts)
	{
		var method = typeof(NGame).GetMethod("StartNewSingleplayerRun")!;
		var args = method.GetParameters().Select<ParameterInfo, object?>(p =>
		{
			var t = p.ParameterType;
			if (t == typeof(Player)) return player;
			if (t == typeof(CharacterModel)) return character;
			if (t == typeof(bool)) return false;
			if (t == typeof(string)) return SeedHelper.GetRandomSeed();
			if (t == typeof(GameMode)) return GameMode.Standard;
			if (t == typeof(int)) return 0;
			if (t.IsAssignableFrom(typeof(List<ActModel>))) return acts;
			if (t.IsAssignableFrom(typeof(List<ModifierModel>))) return new List<ModifierModel>();
			return null;
		}).ToArray();
		return (Task)method.Invoke(NGame.Instance, args)!;
	}

	private static async Task RunAsync()
	{
		var exit = 1;
		try
		{
			for (var i = 0; i < 600 && !HasNode<NMainMenu>(Tree.Root); i++) await Frames(30);
			await Frames(120);

			var charName = Environment.GetEnvironmentVariable("DOWNFALL_PROFILE_CHAR") ?? "";
			var character = ModelDb.AllCharacters.OfType<DownfallCharacterModel>()
				.First(c => c.GetType().Name.Contains(charName, StringComparison.OrdinalIgnoreCase));
			var player = Player.CreateForNewRun(character, UnlockState.all, 1UL);
			await StartRun(player, character,
				[ModelDb.Act<Overgrowth>(), ModelDb.Act<Hive>(), ModelDb.Act<Glory>()]);
			await Frames(120);

			using var selector = CardSelectorStack.SetTestSelector(new FirstCardSelector());
			var encounter = ModelDb.AllEncounters.First(e => e.RoomType == RoomType.Monster);
			await RunManager.Instance.EnterRoomDebug(RoomType.Monster, MapPointType.Monster, encounter.ToMutable(), true);
			for (var i = 0; i < 600 && NCombatRoom.Instance == null; i++) await Frames(1);
			await Frames(120);

			var filter = Environment.GetEnvironmentVariable("DOWNFALL_PROFILE_FILTER");
			foreach (var model in character.CardPool.AllCards
				         .Where(c => string.IsNullOrEmpty(filter) ||
				                     c.GetType().Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
				         .OrderBy(c => c.GetType().Name))
				await PlayCardAsync(model, player);
			exit = 0;
		}
		catch (Exception e)
		{
			Downfall.DownfallCode.Tests.TestMainFile.Logger.Error($"[ProfileRun] crashed: {e}");
		}
		finally
		{
			if (double.TryParse(Environment.GetEnvironmentVariable("DOWNFALL_PROFILE_HOLD_SECONDS"), out var hold) && hold > 0)
				await Task.Delay(TimeSpan.FromSeconds(hold));
			Tree.Quit(exit);
		}
	}

	private static async Task PlayCardAsync(CardModel model, Player player)
	{
		try
		{
			var combat = CombatManager.Instance.DebugOnlyGetState()!;
			var hand = PileType.Hand.GetPile(player).Cards.ToList();
			if (hand.Count > 0) await CardPileCmd.Add(hand, PileType.Discard);
			// Enemies that can't die, so every card plays out against a live combat.
			foreach (var enemy in combat.Enemies.Where(e => e.IsAlive))
			{
				await CreatureCmd.SetMaxHp(enemy, 9999);
				await CreatureCmd.SetCurrentHp(enemy, 9999);
			}

			var card = combat.CreateCard(model, player);
			await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
			var target = card.TargetType == TargetType.AnyEnemy ? combat.HittableEnemies.FirstOrDefault() : null;
			var play = CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), card, target);
			if (await Task.WhenAny(play, Task.Delay(TimeSpan.FromSeconds(20))) == play) await play;
			// Let the card's follow-up animations/VFX play out inside its own samples.
			await Frames(30);
		}
		catch (Exception e)
		{
			Downfall.DownfallCode.Tests.TestMainFile.Logger.Error($"[ProfileRun] {model.GetType().Name}: {e.Message}");
		}
	}
}
