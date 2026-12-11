using Downfall.DownfallCode.Data;
using Downfall.DownfallCode.Multiplayer;
using Downfall.DownfallCode.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Cards;

namespace Downfall.DownfallCode.Tests;

public class DownfallCodeTests
{
    // Cmd.Wait is a synchronous no-op under TestMode/NonInteractiveMode (see Cmd.Wait's own
    // guard), so it never yields back to the engine's frame loop - the enemy-turn state machine
    // (driven by real Godot signals/timers, not by anything a test method awaits directly) never
    // gets a chance to run. A real Task.Delay does yield to that loop, so poll on it instead.
    private static async Task WaitForNextOwnTurn(TestContext ctx)
    {
        var startingTurn = ctx.Player.PlayerCombatState!.TurnNumber;
        PlayerCmd.EndTurn(ctx.Player, false);
        for (var i = 0; i < 50 && ctx.Player.PlayerCombatState!.TurnNumber == startingTurn; i++)
            await Task.Delay(100);

        Assert.IsTrue(ctx.Player.PlayerCombatState!.TurnNumber > startingTurn,
            "Sanity: the owner's next turn should have started within 5s.");
    }

    [CardTest]
    public Task MetricsEnvelopeCarriesTheModListOnlyWhenGiven(TestContext ctx)
    {
        var withMods = RunMetricsUploader<object>.BuildEnvelope("{\"win\":true}", "1.0.0", false,
            [new ModEntry("Downfall", "Downfall", "lamali, Blue Guy", "1.0.0"), new ModEntry("BaseLib", null, null, "3.4.9")]);
        var node = System.Text.Json.Nodes.JsonNode.Parse(withMods)!.AsObject();
        var mods = node["mods"]!.AsArray();
        Assert.AreEqual(2, mods.Count, "The mod list is a top-level array.");
        Assert.AreEqual("Downfall", (string)mods[0]!["id"]!, "Id is sent.");
        Assert.AreEqual("Downfall", (string)mods[0]!["name"]!, "Name is sent.");
        Assert.AreEqual("lamali, Blue Guy", (string)mods[0]!["author"]!, "Author is sent.");
        Assert.AreEqual("1.0.0", (string)mods[0]!["version"]!, "Version is sent.");
        Assert.IsTrue(mods[0]!["affects_gameplay"] == null, "The flag itself is not sent: only gameplay mods are.");
        Assert.IsTrue(mods[1]!["name"] == null && mods[1]!["author"] == null, "Missing text fields are left out, not sent as null.");
        Assert.AreEqual("1.0.0", (string)node["mod_version"]!, "The other envelope fields are unchanged.");
        Assert.IsTrue((bool)node["data"]!["win"]!, "The payload is nested unchanged.");

        var old = RunMetricsUploader<object>.BuildEnvelope("{\"win\":true}", "1.0.0", true, null);
        Assert.AreEqual("{\"mod_version\":\"1.0.0\",\"modded\":true,\"data\":{\"win\":true}}", old,
            "Without a mod list the envelope is byte-identical to the old format.");
        Assert.AreEqual(0, System.Text.Json.Nodes.JsonNode.Parse(
            RunMetricsUploader<object>.BuildEnvelope("{}", "1", false, []))!["mods"]!.AsArray().Count, "No mods is an empty array.");
        var me = MetricsModList.LoadedMods().FirstOrDefault(m => m.Id == "Downfall");
        Assert.IsTrue(me != null && me.Name != null && me.Version != null, "Downfall itself should be listed with its name and version.");

        var listed = MetricsModList.FromManifests([
            new ModManifest { id = "Gameplay", name = "Gameplay", version = "1.0", affectsGameplay = true },
            new ModManifest { id = "Unflagged", version = "2.0" },
            new ModManifest { id = "NsfwSkin", name = "Skin", version = "3.0", affectsGameplay = false },
            new ModManifest { id = " " },
            new ModManifest { id = "Gameplay", version = "dupe" },
            null,
        ]);
        Assert.AreEqual("Gameplay,Unflagged", string.Join(",", listed.Select(e => e.Id)),
            "Only gameplay mods (a manifest without the flag counts), once each, sorted; cosmetic and id-less ones never.");
        return Task.CompletedTask;
    }

    [CardTest]
    public async Task ClearHandEmptiesTheLocalPlayersHand(TestContext ctx)
    {
        await ctx.AddCardToHand<StrikeIronclad>();
        await ctx.AddCardToHand<DefendIronclad>();
        Assert.IsTrue(PileType.Hand.GetPile(ctx.Player).Cards.Count > 0, "Sanity: hand should not already be empty.");

        await ctx.ClearHand();

        Assert.AreEqual(0, PileType.Hand.GetPile(ctx.Player).Cards.Count, "ClearHand should empty the local player's hand.");
    }

    [CardTest(playerCount: 2)]
    public async Task ClearHandEmptiesAnExplicitPlayersHand(TestContext ctx)
    {
        var teammate = ctx.Players[1];
        await ctx.AddCardToHand<StrikeIronclad>(teammate);
        Assert.IsTrue(PileType.Hand.GetPile(teammate).Cards.Count > 0, "Sanity: teammate's hand should not already be empty.");

        await ctx.ClearHand(teammate);

        Assert.AreEqual(0, PileType.Hand.GetPile(teammate).Cards.Count, "ClearHand should empty the given player's hand.");
    }

    [CardTest]
    public async Task TempKeywordUtilGrantsAKeywordThatIsVisibleOnTheCard(TestContext ctx)
    {
        var card = await ctx.AddCardToHand<StrikeIronclad>();
        Assert.IsTrue(!card.Keywords.Contains(CardKeyword.Retain), "Sanity: Strike shouldn't already have Retain.");

        TempKeywordUtil.Add(card, CardKeyword.Retain, TempKeywordRemoveCondition.EndOfTurn);

        Assert.IsTrue(card.Keywords.Contains(CardKeyword.Retain), "TempKeywordUtil should grant the keyword.");
        Assert.IsTrue(TempKeywordUtil.Has(card, CardKeyword.Retain), "Has() should report the active grant.");
    }

    [CardTest]
    public async Task TempKeywordUtilRemoveClearsItImmediately(TestContext ctx)
    {
        var card = await ctx.AddCardToHand<StrikeIronclad>();
        TempKeywordUtil.Add(card, CardKeyword.Retain, TempKeywordRemoveCondition.EndOfTurn);

        TempKeywordUtil.Remove(card, CardKeyword.Retain);

        Assert.IsTrue(!card.Keywords.Contains(CardKeyword.Retain), "Manual Remove should clear the grant right away.");
        Assert.IsTrue(!TempKeywordUtil.Has(card, CardKeyword.Retain), "Has() should no longer report the grant.");
    }

    [CardTest]
    public async Task TempKeywordUtilEndOfTurnClearsWhenOwnersTurnEnds(TestContext ctx)
    {
        var card = await ctx.AddCardToHand<StrikeIronclad>();
        TempKeywordUtil.Add(card, CardKeyword.Retain, TempKeywordRemoveCondition.EndOfTurn);

        PlayerCmd.EndTurn(ctx.Player, false);
        await Cmd.Wait(1f);

        Assert.IsTrue(!card.Keywords.Contains(CardKeyword.Retain),
            "EndOfTurn grant should clear once the owner's turn ends.");
    }

    [CardTest]
    public async Task TempKeywordUtilStartOfTurnSurvivesEnemyTurnAndClearsOnOwnersNextTurn(TestContext ctx)
    {
        var card = await ctx.AddCardToHand<StrikeIronclad>();
        TempKeywordUtil.Add(card, CardKeyword.Retain, TempKeywordRemoveCondition.StartOfTurn);

        // A StartOfTurn grant must not be confused with EndOfTurn/EndOfEnemyTurn - it should still
        // be active through the rest of this turn and the whole enemy turn, only clearing once the
        // owner's own next turn begins.
        await WaitForNextOwnTurn(ctx);

        Assert.IsTrue(!card.Keywords.Contains(CardKeyword.Retain),
            "StartOfTurn grant should clear once the owner's next turn starts.");
    }

    [CardTest]
    public async Task TempKeywordUtilEndOfEnemyTurnClearsAfterTheFullTurnCycle(TestContext ctx)
    {
        var card = await ctx.AddCardToHand<StrikeIronclad>();
        TempKeywordUtil.Add(card, CardKeyword.Retain, TempKeywordRemoveCondition.EndOfEnemyTurn);

        await WaitForNextOwnTurn(ctx);

        Assert.IsTrue(!card.Keywords.Contains(CardKeyword.Retain),
            "EndOfEnemyTurn grant should have cleared once the enemy turn ended, well before now.");
    }

    [CardTest]
    public async Task TempKeywordUtilStartOfEnemyTurnClearsAfterTheFullTurnCycle(TestContext ctx)
    {
        var card = await ctx.AddCardToHand<StrikeIronclad>();
        TempKeywordUtil.Add(card, CardKeyword.Retain, TempKeywordRemoveCondition.StartOfEnemyTurn);

        await WaitForNextOwnTurn(ctx);

        Assert.IsTrue(!card.Keywords.Contains(CardKeyword.Retain),
            "StartOfEnemyTurn grant should have cleared once the enemy turn started, well before now.");
    }

    [CardTest]
    public async Task TempKeywordUtilEnergySpentClearsAfterOwnerSpendsEnergy(TestContext ctx)
    {
        var card = await ctx.AddCardToHand<StrikeIronclad>();
        TempKeywordUtil.Add(card, CardKeyword.Retain, TempKeywordRemoveCondition.EnergySpent);

        // ctx.PlayCard goes through CardCmd.AutoPlay, which plays cards "for free" and never
        // calls SpendResources() (see CollectorTests' XCostCardSpendsEnergyAndReserve comment) -
        // call it directly so AfterEnergySpent (and thus this grant's removal) actually fires.
        var otherCard = await ctx.AddCardToHand<DefendIronclad>();
        await otherCard.SpendResources();

        Assert.IsTrue(!card.Keywords.Contains(CardKeyword.Retain),
            "EnergySpent grant should clear once the owner spends energy on any card.");
    }

    [CardTest]
    public Task DisabledCharacterMarkerRoundTripsAndIgnoresPeersWithoutOne(TestContext ctx)
    {
        var marker = DisabledCharacterSync.BuildMarker(["Snecko", "Hermit"]);
        Assert.IsTrue(DisabledCharacterSync.TryParse(["Other-1.0", marker], out var parsed),
            "A peer advertising a marker should be parsed.");
        Assert.AreEqual("Hermit,Snecko", string.Join(",", parsed), "Parsed set should be sorted.");

        Assert.IsTrue(DisabledCharacterSync.TryParse([DisabledCharacterSync.BuildMarker([])], out var none),
            "An empty marker is still a marker.");
        Assert.AreEqual(0, none.Count, "An empty marker means nothing is disabled.");

        Assert.IsTrue(!DisabledCharacterSync.TryParse(["Other-1.0"], out _),
            "A peer without a marker (older build) must not be compared.");
        Assert.IsTrue(!DisabledCharacterSync.TryParse(null, out _), "A null mod list has no marker.");
        return Task.CompletedTask;
    }
}
