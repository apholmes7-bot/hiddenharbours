using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Deckhand slice S2: the live voyage catalog is registered with Core, so the crew roster stops
    /// answering "unknown hull" for boats the game has met, and a boat owner's id names a hull. The shipped
    /// library is checked to list every voyage record, and every shipped boat owner to resolve.
    /// </summary>
    public class BoatVoyageRegistrationTests
    {
        private const string ContentRoot = "Assets/_Project";
        private const string Player = "player.test";
        private static readonly Regex DisposableProof = new Regex("_[0-9a-f]{32}(/|\\.|$)");

        private readonly List<Object> _made = new List<Object>();

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _made.Add(o);
            return o;
        }

        private BoatHullDef Hull(string id, int slots)
        {
            var h = Make<BoatHullDef>();
            h.Id = id;
            h.CrewSlots = slots;
            return h;
        }

        private BoatVoyageDef Voyage(string hullId)
        {
            var v = Make<BoatVoyageDef>();
            v.Id = "voyage." + hullId.Substring("boat.".Length);
            v.HullId = hullId;
            return v;
        }

        private BoatOwnerDef Owner(string id, BoatHullDef boat)
        {
            var o = Make<BoatOwnerDef>();
            o.Id = id;
            o.Boat = boat;
            return o;
        }

        private BoatVoyageLibrary Library(params BoatVoyageDef[] voyages)
        {
            var l = Make<BoatVoyageLibrary>();
            l.Voyages = voyages;
            return l;
        }

        private static List<T> Load<T>() where T : ScriptableObject
            => AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { ContentRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => !DisposableProof.IsMatch(path))
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .Where(asset => asset != null)
                .ToList();

        [SetUp]
        public void SetUp() => GameServices.Reset();

        [TearDown]
        public void TearDown()
        {
            GameServices.Reset();
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void Ensure_RegistersOneCatalog_AsBothVoyagesAndOwnerHulls()
        {
            BoatVoyageCatalog live = BoatVoyageRegistration.Ensure(Library(Voyage("boat.test_lobster")));
            Assert.That(live, Is.Not.Null);
            Assert.That(GameServices.Voyages, Is.SameAs(live));
            Assert.That(GameServices.BoatOwnerHulls, Is.SameAs(live));
            Assert.That(BoatVoyageRegistration.Live, Is.SameAs(live), "installed once, then reused");
            Assert.That(live.Count, Is.EqualTo(0), "no hull is joined until the game meets it");
        }

        [Test]
        public void ARegisteredOwner_IsAKnownHull_ToTheLiveRoster()
        {
            BoatHullDef hull = Hull("boat.test_lobster", 2);
            BoatVoyageRegistration.Ensure(Library(Voyage(hull.Id)));
            Assert.That(GameServices.Crew.TryBoard("owner.test", hull.Id, CrewMember.Hand("npc.a", "role.skipper")).Reason,
                Is.EqualTo(VoyageRefusal.UnknownHull), "not met yet");

            Assert.That(BoatVoyageRegistration.RegisterOwner(Owner("owner.test", hull)), Is.True);
            Assert.That(GameServices.BoatOwnerHulls.TryGetHull("owner.test", out string hullId), Is.True);
            Assert.That(hullId, Is.EqualTo(hull.Id));
            Assert.That(GameServices.Voyages.TryGet(hull.Id, out VoyageSpec spec), Is.True);
            Assert.That(spec.DayMax, Is.EqualTo(2), "the hull's own crew slots");
            Assert.That(spec.Bunks, Is.EqualTo(0), "no visual, no bunk");
            Assert.That(GameServices.Crew.TryBoard("owner.test", hull.Id, CrewMember.Hand("npc.a", "role.skipper")).Allowed, Is.True);
        }

        [Test]
        public void ThePlayerSignsOn_ToARegisteredOwnersBoat_AsDeckhand_OnTheLiveServices()
        {
            BoatHullDef hull = Hull("boat.test_lobster", 2);
            BoatVoyageRegistration.Ensure(Library(Voyage(hull.Id)));
            BoatVoyageRegistration.RegisterOwner(Owner("owner.test", hull));

            VoyageVerdict v = GameServices.CrewAboard.SignOnPlayer("owner.test", Player);
            Assert.That(v.Allowed, Is.True, v.ToString());
            Assert.That(GameServices.Crew.TryGetBoatOf(Player, out string key), Is.True);
            Assert.That(key, Is.EqualTo("owner.test"));
            Assert.That(GameServices.Crew.Aboard("owner.test")[0].RoleId, Is.EqualTo("role.deckhand"));
        }

        [Test]
        public void AHullWithNoRecord_OrAnOwnerWithNoBoat_IsNotRegistered()
        {
            BoatVoyageRegistration.Ensure(Library(Voyage("boat.test_lobster")));
            Assert.That(BoatVoyageRegistration.RegisterHull(Hull("boat.unrecorded", 2)), Is.False);
            Assert.That(BoatVoyageRegistration.RegisterHull(null), Is.False);
            Assert.That(BoatVoyageRegistration.RegisterOwner(Owner("owner.boatless", null)), Is.False);
            Assert.That(BoatVoyageRegistration.RegisterOwner(null), Is.False);
            Assert.That(GameServices.BoatOwnerHulls.TryGetHull("owner.boatless", out _), Is.False);
        }

        [Test]
        public void AnOwnerKeepsItsFirstHull_AndRegisteringTwiceIsHarmless()
        {
            BoatHullDef a = Hull("boat.test_a", 2), b = Hull("boat.test_b", 3);
            BoatVoyageRegistration.Ensure(Library(Voyage(a.Id), Voyage(b.Id)));
            Assert.That(BoatVoyageRegistration.RegisterOwner(Owner("owner.test", a)), Is.True);
            Assert.That(BoatVoyageRegistration.RegisterOwner(Owner("owner.test", a)), Is.True);
            Assert.That(BoatVoyageRegistration.RegisterOwner(Owner("owner.test", b)), Is.True);
            GameServices.BoatOwnerHulls.TryGetHull("owner.test", out string hullId);
            Assert.That(hullId, Is.EqualTo(a.Id));
            Assert.That(BoatVoyageRegistration.Live.Count, Is.EqualTo(2));
        }

        [Test]
        public void ACatalogSomeoneElseRegistered_IsLeftAlone()
        {
            var theirs = new VoyageSpecCatalog(new VoyageSpec[0]);
            GameServices.Voyages = theirs;
            Assert.That(BoatVoyageRegistration.Live, Is.Null);
            Assert.That(BoatVoyageRegistration.RegisterHull(Hull("boat.test_lobster", 2)), Is.False);
            Assert.That(GameServices.Voyages, Is.SameAs(theirs));
            Assert.That(GameServices.BoatOwnerHulls, Is.SameAs(EmptyBoatOwnerHulls.Instance));
        }

        [Test]
        public void AfterAReset_TheNextCallInstallsAFreshCatalog()
        {
            BoatVoyageCatalog first = BoatVoyageRegistration.Ensure(Library(Voyage("boat.test_lobster")));
            GameServices.Reset();
            Assert.That(GameServices.Voyages, Is.SameAs(EmptyVoyageCatalog.Instance));
            BoatVoyageCatalog second = BoatVoyageRegistration.Ensure(Library(Voyage("boat.test_lobster")));
            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(GameServices.Voyages, Is.SameAs(second));
        }

        [Test]
        public void TheCatalog_BuiltWhole_StillJoinsOnlyTheHullsItIsGiven()
        {
            BoatHullDef a = Hull("boat.test_a", 2);
            var catalog = new BoatVoyageCatalog(new[] { a, null }, new[] { Voyage(a.Id), Voyage("boat.test_absent"), null });
            Assert.That(catalog.Count, Is.EqualTo(1));
            Assert.That(catalog.TryGet(a.Id, out _), Is.True);
            Assert.That(catalog.TryGet("boat.test_absent", out _), Is.False, "no spec is better than made-up limits");
            Assert.That(catalog.TryGetHull("owner.none", out _), Is.False);
        }

        [Test]
        public void TheShippedLibrary_ListsEveryVoyageRecord_ExactlyOnce()
        {
            BoatVoyageLibrary library = BoatVoyageLibrary.Load();
            Assert.That(library, Is.Not.Null, "Resources/" + BoatVoyageLibrary.ResourcesPath);
            Assert.That(library.Voyages, Has.None.Null);
            var listed = library.Voyages.Select(AssetDatabase.GetAssetPath).ToList();
            var shipped = Load<BoatVoyageDef>().Select(AssetDatabase.GetAssetPath).ToList();
            CollectionAssert.AllItemsAreUnique(listed);
            CollectionAssert.AreEquivalent(shipped, listed,
                "add every new voyage record to Data/Resources/Boats/BoatVoyageLibrary.asset");
        }

        [Test]
        public void EveryShippedBoatOwner_ResolvesToAHullTheRosterKnows()
        {
            BoatVoyageCatalog live = BoatVoyageRegistration.Ensure(null);
            Assert.That(live, Is.Not.Null);
            var owners = Load<BoatOwnerDef>().Where(o => o.Boat != null).ToList();
            Assert.That(owners, Is.Not.Empty);
            var missing = new List<string>();
            foreach (BoatOwnerDef owner in owners)
            {
                if (!BoatVoyageRegistration.RegisterOwner(owner)) { missing.Add(owner.Id + " (" + owner.Boat.Id + ")"); continue; }
                Assert.That(GameServices.BoatOwnerHulls.TryGetHull(owner.Id, out string hullId), Is.True, owner.Id);
                Assert.That(GameServices.Voyages.TryGet(hullId, out VoyageSpec spec), Is.True, owner.Id);
                Assert.That(spec.DayMax, Is.EqualTo(owner.Boat.CrewSlots), owner.Id);
            }
            Assert.That(missing, Is.Empty, "boat owners whose hull has no voyage record");
        }
    }
}
