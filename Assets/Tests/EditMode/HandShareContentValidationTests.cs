using System.Linq;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Deckhand slice S2: the <see cref="HandShareDef"/> rules on hand-built Defs, and the one shipped
    /// asset (design: 15% for a new hand rising to 25% with trust, a 3 a.m. muster, six days a week).
    /// </summary>
    public class HandShareContentValidationTests
    {
        private const string ShippedPath = "Assets/_Project/Data/Resources/Crew/HandShare.asset";

        private static HandShareDef Make(params (RelationshipStage stage, float percent)[] rows)
        {
            var def = ScriptableObject.CreateInstance<HandShareDef>();
            def.Id = "handshare.test";
            def.HandRoleId = "role.deckhand";
            def.SharesByStage = rows.Select(r => new HandShareDef.StageShare { Stage = r.stage, SharePercent = r.percent }).ToArray();
            def.MusterHour = 3f;
            def.LateGraceMinutes = 10;
            def.HandDaysPerWeek = 6;
            return def;
        }

        [Test]
        public void ShareFor_TakesTheRowAtOrBelowTheStage_AndTheFirstRowWhenColder()
        {
            var def = Make((RelationshipStage.Stranger, 15f), (RelationshipStage.Friend, 22f), (RelationshipStage.Close, 25f));
            try
            {
                Assert.That(def.ValidationError(), Is.Null);
                Assert.That(def.ShareFor(RelationshipStage.Rival), Is.EqualTo(15f), "trust is never a bar");
                Assert.That(def.ShareFor(RelationshipStage.Strained), Is.EqualTo(15f));
                Assert.That(def.ShareFor(RelationshipStage.Stranger), Is.EqualTo(15f));
                Assert.That(def.ShareFor(RelationshipStage.Acquaintance), Is.EqualTo(15f), "between rows takes the row below");
                Assert.That(def.ShareFor(RelationshipStage.Friend), Is.EqualTo(22f));
                Assert.That(def.ShareFor(RelationshipStage.Close), Is.EqualTo(25f));
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void ShareFor_AnEmptyTable_IsZero_AndInvalid()
        {
            var def = Make();
            try
            {
                Assert.That(def.ShareFor(RelationshipStage.Close), Is.EqualTo(0f));
                Assert.That(def.ValidationError(), Is.Not.Null);
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void MusterDeadline_IsTheHourPlusTheGrace()
        {
            var def = Make((RelationshipStage.Stranger, 15f));
            try
            {
                def.MusterHour = 3f;
                def.LateGraceMinutes = 30;
                Assert.That(def.MusterDeadlineHour, Is.EqualTo(3.5f).Within(1e-5f));
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void ValidationError_CatchesEachMalformedField()
        {
            void Expect(System.Action<HandShareDef> spoil, string why)
            {
                var def = Make((RelationshipStage.Stranger, 15f), (RelationshipStage.Close, 25f));
                try
                {
                    spoil(def);
                    Assert.That(def.ValidationError(), Is.Not.Null, why);
                }
                finally { Object.DestroyImmediate(def); }
            }
            Expect(d => d.Id = "handshare.", "an id with no name");
            Expect(d => d.Id = "share.deckhand", "the wrong id prefix");
            Expect(d => d.HandRoleId = "deckhand", "a role that is not role.*");
            Expect(d => d.SharesByStage[1].SharePercent = 10f, "a share that falls as trust rises");
            Expect(d => d.SharesByStage[1].Stage = RelationshipStage.Stranger, "a stage listed twice");
            Expect(d => d.SharesByStage[0].SharePercent = 120f, "a share over 100%");
            Expect(d => d.SharesByStage[1] = null, "an empty row");
            Expect(d => d.LateGraceMinutes = -1, "a negative grace");
            Expect(d => { d.MusterHour = 23.5f; d.LateGraceMinutes = 60; }, "a deadline past midnight");
            Expect(d => d.HandDaysPerWeek = 0, "no days a week");
            Expect(d => d.HandDaysPerWeek = 8, "more days than a week has");
        }

        [Test]
        public void TheShippedAsset_IsTheOneHandShare_AndIsSound()
        {
            string[] all = AssetDatabase.FindAssets("t:" + nameof(HandShareDef), new[] { "Assets/_Project" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(all, Is.EquivalentTo(new[] { ShippedPath }), "one asset, at the Resources path");

            HandShareDef def = HandShareDef.Load();
            Assert.That(def, Is.Not.Null, "Resources/" + HandShareDef.ResourcesPath);
            Assert.That(AssetDatabase.GetAssetPath(def), Is.EqualTo(ShippedPath));
            Assert.That(def.ValidationError(), Is.Null);
            Assert.That(def.Id, Is.EqualTo("handshare.deckhand"));
        }

        [Test]
        public void TheShippedAsset_HoldsTheDesignsStartingNumbers()
        {
            HandShareDef def = HandShareDef.Load();
            Assert.That(def, Is.Not.Null);
            Assert.That(def.HandRoleId, Is.EqualTo("role.deckhand"));
            Assert.That(def.ShareFor(RelationshipStage.Stranger), Is.EqualTo(15f), "a new hand's share");
            Assert.That(def.ShareFor(RelationshipStage.Close), Is.EqualTo(25f), "the most trust earns");
            Assert.That(def.ShareFor(RelationshipStage.Rival), Is.EqualTo(15f));
            Assert.That(def.MusterHour, Is.EqualTo(3f), "the boat leaves at about 3 a.m.");
            Assert.That(def.HandDaysPerWeek, Is.EqualTo(6), "six days a week, the rest day off");
            Assert.That(def.LateGraceMinutes, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void TheShippedHandRole_IsARealRole()
        {
            HandShareDef def = HandShareDef.Load();
            Assert.That(def, Is.Not.Null);
            Assert.That(StaffRoleBook.FromResources().Contains(def.HandRoleId), Is.True, def.HandRoleId);
        }

        [Test]
        public void GameServices_LoadsTheShippedHandShare()
        {
            GameServices.Reset();
            try
            {
                Assert.That(GameServices.HandShare, Is.Not.Null);
                Assert.That(GameServices.HandShare.Id, Is.EqualTo("handshare.deckhand"));
            }
            finally { GameServices.Reset(); }
        }
    }
}
