#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.World;
using UnityEngine;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.App.Editor
{
    /// <summary>What The Big Pot's serving needs from the kit: its pictures, whose chair is whose, and, the first time,
    /// where things are in the room. Hours, seconds, prices and words belong to the asset and are never written over.</summary>
    public static partial class StPetersBigPot
    {
        const string CoinsStem = "bigPot_Coins_1", ServingFolder = "docs/art/rigs/cafe-serving-1";

        // The soup's own pictures, drawn with the movements; here they are called bigPot_ and their name.
        static readonly string[] SoupPieces = { "Bowl_full", "Bowl_half", "Bowl_used", "Bowls_1", "Bowls_2", "Bowls_3", "Bowls_4", "Spoon", "Sink_clear", LadleOut };
        const string LadleOut = "BigPot_ladleOut";

        static readonly string[] ServingStems = { CoinsStem };

        static string SoupStem(string piece) => "bigPot_" + piece;

        static Sprite Soup(string piece, int cell = 0) => Load(SpritePath(SoupStem(piece)), CellName(SoupStem(piece), cell));

        static void BringServing()
        {
            Json pictures = Json.Parse(File.ReadAllText(ServingFolder + "/pieces.json"), "the soup's pieces").Get("pictures");
            foreach (string piece in SoupPieces)
            {
                Json p = pictures.Get(piece);
                List<Json> cell = (p.Get("cell") ?? p.Get("size")).Items;
                string stem = SoupStem(piece);
                Bring($"{ServingFolder}/pictures/{piece}.png", stem);
                if (!ApplianceSheetSlicer.Slice(SpritePath(stem), 1, p.Get("headings").Int(piece), cell[0].Int(piece), cell[1].Int(piece),
                                                Pair(p.Get("pivot"), piece), StPetersTavern.PixelsPerUnit, (r, n) => CellName(stem, n)))
                    throw new InvalidOperationException("slicing " + stem + " failed; see above.");
            }
        }

        // The player's own bowl and what is said came after the rest: written once, then the asset's own.
        static void WriteHisBowlAndTheLines(CafeDef def)
        {
            CafeServing.Rules s = def.Serving;
            if (!string.IsNullOrEmpty(def.Lines.WatchMe)) return;
            def.Words.Eat = "Eat";
            s.Counter = new CafePost { Stand = new Vector2(1.25f, 1.55f), HeadingDegrees = 180f, At = new Vector2(1.25f, 1f), UpMetres = 0.93f };
            def.Lines = new CafeLines
            {
                WatchMe = "Watch me do this one. Bowl, pot, table. The next one's yours, if you like.",
                FirstServed = "There. Hot, and not a drop on the floor.",
                ServedForHim = "I got that one. No harm done.",
                HisMeal = "Sit down a minute. Nobody works here on an empty stomach.",
                Guests = new[]
                {
                    new CafeGuestLine { NpcId = "npc.paul_landry", Text = "That'll do me till supper." },
                    new CafeGuestLine { NpcId = "npc.rene_chiasson", Text = "Ginny's got you working, eh? Good soup." },
                    new CafeGuestLine { NpcId = "npc.dougie_macneil", Text = "Smells better than my boat." },
                    new CafeGuestLine { NpcId = "npc.theresa_gillis", Text = "Thank you, dear. Set it right there." },
                    new CafeGuestLine { NpcId = "npc.angus_gillis", Text = "Kind of you." },
                },
            };
        }

        static void WriteServing(CafeDef def)
        {
            CafeServing.Rules s = def.Serving;
            s.On = true;
            s.Stacks = new[] { Soup("Bowls_1"), Soup("Bowls_2"), Soup("Bowls_3"), Soup("Bowls_4") };
            s.CleanBowl = Soup("Bowls_1");
            s.FullBowl = Soup("Bowl_full");
            s.HalfBowl = Soup("Bowl_half");
            s.EatenBowl = Soup("Bowl_used");
            s.Spoon = Soup("Spoon");
            s.SinkClear = Soup("Sink_clear");
            s.Coins = Load(SpritePath(CoinsStem), CellName(CoinsStem, 0));
            def.ServingStations = new CafeServing.Stations { Seats = SeatStations, Keeper = StationCounter };
            WriteHisBowlAndTheLines(def);
            if (s.Lane.Length > 0) return;
            s.Lane = new[]
            {
                new Vector2(2.05f, KitchenNorth), new Vector2(PastThePotEast, KitchenNorth),
                new Vector2(PastThePotEast, FrontAisleNorth), new Vector2(BigTableEastEast, FrontAisleNorth),
            };
            s.AisleNorth = FrontAisleNorth;
            // One spot before the sink for both: the basin before him, the clean bowls on the board at his right.
            var atSink = new Vector2(0.02f, 2.4f);
            s.Stack = new CafePost { Stand = atSink, HeadingDegrees = 0f, At = new Vector2(0.5f, 3.05f), UpMetres = 0.9f };
            s.Sink = new CafePost { Stand = atSink, HeadingDegrees = 0f, At = new Vector2(0.19f, 3.02f), UpMetres = 0.9f };
            s.Pot = new CafePost { Stand = PotStands + new Vector2(0.7f, 0f), HeadingDegrees = 270f, At = PotStands, UpMetres = 1.12f };
            s.Till = new CafePost { Stand = new Vector2(2.05f, 1.55f), HeadingDegrees = 180f, At = new Vector2(2.05f, 1f), UpMetres = 1.1f };
            def.Words = new CafeWords
            {
                TakeBowl = "Take a bowl", PutBowlBack = "Put the bowl back", Fill = "Fill the bowl", PourBack = "Pour it back",
                Serve = "Set the bowl down", TakeCoins = "Take the coins", PutInTill = "Put it in the till", Clear = "Clear the bowl",
                Wash = "Wash the bowl", SetDown = "Set it down", PickUp = "Pick it up", Eat = "Eat",
            };
        }
    }
}
#endif
