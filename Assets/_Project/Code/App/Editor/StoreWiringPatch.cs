#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Economy;             // the vendors, the listings (ICatalogListing, CatalogSource), CatalogBookPresenter
using Doc = HiddenHarbours.App.Editor.StPetersLayerRefresh.Doc;
using IdAllocator = HiddenHarbours.App.Editor.StPetersLayerRefresh.IdAllocator;
using LayerPatch = HiddenHarbours.App.Editor.StPetersLayerRefresh.LayerPatch;
using ObjRef = HiddenHarbours.App.Editor.StPetersLayerRefresh.ObjRef;
using Refusal = HiddenHarbours.App.Editor.StPetersLayerRefresh.Refusal;
using SceneYaml = HiddenHarbours.App.Editor.StPetersLayerRefresh.SceneYaml;
using ScriptRef = HiddenHarbours.App.Editor.StPetersLayerRefresh.ScriptRef;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>THE STORE'S SELLER IDS AND WARES BOOKS, WRITTEN INTO THE COMMITTED SCENES</b> (O4). The builders
    /// give every store vendor its seller id and each region's DialogueUI its wares book
    /// (<see cref="CatalogBookPresenter"/>), but neither region can be rebuilt â€” Build() wipes the scene,
    /// and both carry hand work â€” so the committed StPeters.unity and NineMileCreek.unity hold vendors that
    /// sell as no one and no book, and a "show me your wares" row finds neither. This step writes the
    /// missing lines into the scene files as text, with <see cref="StPetersLayerRefresh"/>'s patches.
    ///
    /// <para><b>The wiring is a table per region</b> (<see cref="StPeters"/>, <see cref="NineMileCreek"/>): the
    /// root a vendor stands on, its class, the listing it stocks (by listing id, resolved to the listing
    /// asset's guid), and the seller id it sells as â€” always the builder's own constant, so the scene and the
    /// builder can only ever name the same id. A vendor is found by all three of root, class and wares, and
    /// anything but exactly one match refuses.</para>
    ///
    /// <para><b>One patch per root</b>, each sealed by <see cref="LayerPatch.Seal"/> before anything is
    /// written: a vendor gains one <c>_sellerId</c> line between its wares and its wallet, where Unity
    /// serialises the field, and the book joins DialogueUI as one new document, listed last among its
    /// components. Nothing is deleted. A vendor that already sells as its id, or a DialogueUI that already
    /// holds its book, is left alone, so a second plan is empty; a vendor that sells as a DIFFERENT id
    /// refuses: the step never overwrites an id.</para>
    ///
    /// <para><b>No scene is opened.</b> The scenes are files the menu reads and, only when asked to apply,
    /// writes, after every patch of both regions is planned and sealed; the patches go to
    /// <see cref="PatchFolder"/> first. <c>StoreWiringTests</c> hold the committed scenes to this step.</para>
    /// </summary>
    public static class StoreWiringPatch
    {
        public const string PatchFolder = "artifacts/store-wiring";
        public const string NineMileCreekScenePath = "Assets/_Project/Scenes/NineMileCreek.unity";

        /// <summary>The root each region's wares book hangs on: the GameObject both builders name DialogueUI.</summary>
        public const string BookRoot = "DialogueUI";

        const string SellerIdField = "_sellerId";
        const string WalletField = "_walletProvider";

        /// <summary>An id the scene can hold as a plain YAML scalar, as Unity writes one: <c>type.snake_case</c>.</summary>
        static readonly Regex PlainId = new Regex(@"^[a-z0-9_]+(\.[a-z0-9_]+)+$", RegexOptions.CultureInvariant);

        // =====================================================================================
        //  the wiring
        // =====================================================================================

        /// <summary>One vendor of the wiring: the root it stands on, its class, the listing id of what it
        /// stocks, and the seller id it sells as.</summary>
        public readonly struct Seller
        {
            public readonly string Root;
            public readonly Type Kind;
            public readonly string Wares;
            public readonly string SellerId;

            public Seller(string root, Type kind, string wares, string sellerId)
            {
                Root = root; Kind = kind; Wares = wares; SellerId = sellerId;
            }

            public override string ToString() => $"{Root}'s {Kind?.Name} ({Wares})";
        }

        /// <summary>One region's wiring: its scene file, its vendors in the order its builder adds them, and the
        /// vendors that have left it (<see cref="Retired"/>).</summary>
        public sealed class Region
        {
            public readonly string Name;
            public readonly string ScenePath;
            public readonly IReadOnlyList<Seller> Sellers;

            /// <summary>Vendors the region's scene must no longer hold: a ware that moved to another seller. A
            /// retired vendor still standing is taken off its root (its document deleted, its entry out of the
            /// root's component list); one already gone is nothing to do, so a second plan is empty.</summary>
            public readonly IReadOnlyList<Seller> Retired;

            public Region(string name, string scenePath, IReadOnlyList<Seller> sellers, IReadOnlyList<Seller> retired = null)
            {
                Name = name; ScenePath = scenePath; Sellers = sellers; Retired = retired ?? Array.Empty<Seller>();
            }
        }

        /// <summary>St Peters: the general store counter's fourteen vendors, all Marguerite's (the three hook baits of
        /// the store's fishing section and the three household goods joined 2026-11-25). The depth sounder left
        /// her counter for the Nine Mile Creek boat/gear wholesaler (ruling 11-23: the island store sells basic
        /// fishing gear, and boat hardware belongs to the mainland town).</summary>
        public static readonly Region StPeters = new Region("StPeters", StPetersLayerRefresh.ScenePath, new[]
        {
            new Seller("GeneralStoreCounter", typeof(GearShop), "gear.rod", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(BaitShop), "bait.capelin", StPetersBuilder.StoreSellerId),
            // The store's fishing section (2026-11-25, owner: baits for what St Peters' season fish take).
            new Seller("GeneralStoreCounter", typeof(BaitShop), "bait.sea_worm", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(BaitShop), "bait.squid_strip", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(BaitShop), "bait.shucked_clam", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(SupplyShop), "supply.ice", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(SupplyShop), "supply.bread", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(SupplyShop), "supply.oatcakes", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(SupplyShop), "supply.tinned_beans", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(SupplyShop), "supply.soap_bar", StPetersBuilder.StoreSellerId),
            // The household goods (2026-11-25, owner: matches, candles and lamp oil as real items).
            new Seller("GeneralStoreCounter", typeof(SupplyShop), "supply.matches", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(SupplyShop), "supply.candles", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(SupplyShop), "supply.lamp_oil", StPetersBuilder.StoreSellerId),
            new Seller("GeneralStoreCounter", typeof(LicenseVendor), "license.clam", StPetersBuilder.StoreSellerId),
            // The cod licence is sold over her counter too (ruling 2026-11-25); the harbourmaster keeps his.
            new Seller("GeneralStoreCounter", typeof(LicenseVendor), "license.cod", StPetersBuilder.StoreSellerId),
        }, new[]
        {
            new Seller("GeneralStoreCounter", typeof(InstrumentShop), "instrument.depth_sounder", StPetersBuilder.StoreSellerId),
        });

        /// <summary>
        /// The two wholesalers' counters (ruling 11-16), folded into <see cref="NineMileCreek"/>. Their roots
        /// were placed by <see cref="NmcWholesalerKeepers.Place"/>, which wires the vendors itself, so the plan
        /// for these rows is empty once the scene holds them (<c>docs/design/economy-item-sellers.md</c> §5.1).
        ///
        /// <para>The offers that name a wholesaler and nobody else are here, and the three hook baits St Peters'
        /// store lists too (its fishing section, 2026-11-25, a vendor on each counter). The other bait, the clam shovel and
        /// the clam bucket also name <c>seller.leblancs</c>, so listing them needs a St Peters vendor as well
        /// (guard 4 counts every seller a listed offer names); and the rake, tongs, sack and basket wait for
        /// hand-gathering. See <see cref="NmcWholesalerKeepers.Waiting"/>.</para>
        ///
        /// <para>Declared above <see cref="NineMileCreek"/> so it is initialised first when folded in.</para>
        /// </summary>
        public static readonly IReadOnlyList<Seller> NineMileCreekWholesalers = new[]
        {
            new Seller(NmcWholesalerKeepers.BoatGearCounterRoot, typeof(InstrumentShop), "instrument.loran", NmcWholesalerKeepers.BoatGearSellerId),
            new Seller(NmcWholesalerKeepers.BoatGearCounterRoot, typeof(InstrumentShop), "instrument.fish_finder", NmcWholesalerKeepers.BoatGearSellerId),
            new Seller(NmcWholesalerKeepers.BoatGearCounterRoot, typeof(InstrumentShop), "instrument.gps", NmcWholesalerKeepers.BoatGearSellerId),
            new Seller(NmcWholesalerKeepers.BoatGearCounterRoot, typeof(InstrumentShop), "instrument.depth_sounder", NmcWholesalerKeepers.BoatGearSellerId),
            new Seller(NmcWholesalerKeepers.FishingGearCounterRoot, typeof(GearShop), "gear.rod_rack", NmcWholesalerKeepers.FishingGearSellerId),
            // Also on LeBlanc's counter at St Peters (its fishing section, 2026-11-25): listed, so both vendors stand.
            new Seller(NmcWholesalerKeepers.FishingGearCounterRoot, typeof(BaitShop), "bait.sea_worm", NmcWholesalerKeepers.FishingGearSellerId),
            new Seller(NmcWholesalerKeepers.FishingGearCounterRoot, typeof(BaitShop), "bait.squid_strip", NmcWholesalerKeepers.FishingGearSellerId),
            new Seller(NmcWholesalerKeepers.FishingGearCounterRoot, typeof(BaitShop), "bait.shucked_clam", NmcWholesalerKeepers.FishingGearSellerId),
        };

        /// <summary>Nine Mile Creek: the yard's shed and dory yard, the harbourmaster, the chandlery, Hector's barrel,
        /// and the two wholesalers.</summary>
        public static readonly Region NineMileCreek = new Region("NineMileCreek", NineMileCreekScenePath, new[]
        {
            new Seller(NineMileCreekWharfYard.CatalogueName, typeof(Shipwright), "boat.punt", NineMileCreekBuilder.SellerYard),
            new Seller(NineMileCreekWharfYard.CatalogueName, typeof(PotShop), "offer.lobster_pot", NineMileCreekBuilder.SellerYard),
            new Seller(NineMileCreekWharfYard.CatalogueName, typeof(PotShop), "offer.crab_pot", NineMileCreekBuilder.SellerYard),
            new Seller(NineMileCreekWharfLandSide.OfficeVendorName, typeof(LicenseVendor), "license.cod", NineMileCreekBuilder.SellerHarbourmaster),
            new Seller("GeneralStore", typeof(GearShop), "gear.rod", NineMileCreekBuilder.SellerChandlery),
            new Seller(NineMileCreekWharfYard.DoryTradeName, typeof(Shipwright), "boat.dory", NineMileCreekBuilder.SellerYard),
            new Seller(NineMileCreekWharfYard.OutboardTradeName, typeof(Shipwright), "boat.dory_outboard", NineMileCreekBuilder.SellerHectorsBarrel),
        }.Concat(NineMileCreekWholesalers).ToArray());

        public static readonly IReadOnlyList<Region> Regions = new[] { StPeters, NineMileCreek };

        /// <summary>What the step reads from the project, so a test can hand it its own: a listing's asset by
        /// its id, and the script the book is written with.</summary>
        public interface IStoreWiringAssets
        {
            /// <summary>The guid of the one <paramref name="listingType"/> listing in the catalog whose id is
            /// <paramref name="listingId"/>; a refusal when there is not exactly one.</summary>
            string WaresGuid(Type listingType, string listingId);

            /// <summary>The script reference and class identifier a <see cref="CatalogBookPresenter"/> is written with.</summary>
            ScriptRef BookScript();
        }

        /// <summary>The menu's assets: the catalog's listings and the book's MonoScript, through the AssetDatabase.</summary>
        public sealed class EditorStoreWiringAssets : IStoreWiringAssets
        {
            public string WaresGuid(Type listingType, string listingId)
            {
                var hits = new List<string>();
                foreach (string guid in AssetDatabase.FindAssets("t:" + listingType.Name, new[] { CatalogSource.CatalogFolderPath }))
                    if (AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), listingType) is ICatalogListing listing &&
                        listing.ListingId == listingId)
                        hits.Add(guid);
                if (hits.Count != 1)
                    throw new Refusal($"{CatalogSource.CatalogFolderPath} holds {hits.Count} {listingType.Name} listings with the id " +
                                      $"'{listingId}'; the store wiring needs exactly one.");
                return hits[0];
            }

            public ScriptRef BookScript()
            {
                Type t = typeof(CatalogBookPresenter);
                foreach (string guid in AssetDatabase.FindAssets("t:MonoScript " + t.Name))
                {
                    var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                    if (script != null && script.GetClass() == t &&
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(script, out string g, out long local))
                        return new ScriptRef(new ObjRef(local, g, 3), t.Assembly.GetName().Name + "::" + t.FullName);
                }
                throw new Refusal($"no MonoScript holds {t.FullName}: the wares book cannot be written.");
            }
        }

        // =====================================================================================
        //  the step: a pure function of the scene text and the wiring
        // =====================================================================================

        /// <summary>
        /// The store's patches to one region's scene: one per root the wiring names, in the wiring's order,
        /// then DialogueUI's for the book â€” each sealed against the scene. Apply them with <see cref="ApplyAll"/>.
        /// </summary>
        public static List<LayerPatch> Plan(string sceneText, Region region, IStoreWiringAssets assets)
        {
            SceneYaml scene = SceneYaml.Parse(sceneText);
            var patches = new List<LayerPatch>();
            var claimed = new HashSet<long>();
            IEnumerable<string> roots = region.Sellers.Select(s => s.Root).Concat(region.Retired.Select(s => s.Root)).Distinct();
            foreach (string root in roots)
            {
                List<Seller> rows = region.Sellers.Where(s => s.Root == root).ToList();
                Doc go = scene.RootNamed(root);
                var patch = new LayerPatch(StepOf(region, root), root, go.FileId);
                List<Doc> comps = scene.ComponentsOf(go);
                HashSet<(Type, string)> added = AddMissingCopies(patch, scene, go, comps, rows, region, assets);
                foreach (Seller s in rows)
                    if (!added.Contains((s.Kind, s.Wares))) Wire(patch, comps, s, assets, claimed);
                Retire(patch, go, comps, region.Retired.Where(s => s.Root == root).ToList(), rows, assets, added.Count > 0);
                patches.Add(patch.Seal(scene));
            }
            patches.Add(Book(scene, region, assets).Seal(scene));
            return patches;
        }

        /// <summary>A region's scene text with its patches applied, in order. The patches touch disjoint roots,
        /// so each finds its documents as it planned them. The book's new document is then put with its
        /// GameObject's own (<see cref="PlaceBook"/>).</summary>
        public static string ApplyAll(string sceneText, IEnumerable<LayerPatch> patches) =>
            patches.Aggregate(sceneText, (text, p) => PlaceBook(p.ApplyTo(text), p));

        /// <summary>
        /// The book patch's new document, moved from where every patch adds documents, just before SceneRoots,
        /// to just after the last of its GameObject's own documents (the GameObject and its other components).
        /// The tail before SceneRoots holds the layer-refresh steps' new roots. The key scenes step's guard takes
        /// its root, the last in St Peters' tail, out and writes it back there (StPetersKeyScenesPatchTests'
        /// WithoutTheRoot), so a document of the store's in that tail would come back on the wrong side of that
        /// root. Placing it twice changes nothing.
        /// </summary>
        static string PlaceBook(string sceneText, LayerPatch patch)
        {
            StPetersLayerRefresh.Op add = patch.Root == BookRoot
                ? patch.Ops.SingleOrDefault(o => o.Kind == StPetersLayerRefresh.OpKind.Add)
                : null;
            if (add == null) return sceneText;
            SceneYaml scene = SceneYaml.Parse(sceneText);
            Doc book = scene.Require(add.FileId, $"{patch.Step}: the wares book");
            Doc go = scene.Require(patch.RootGameObject, $"{patch.Step}: {BookRoot}");
            var own = new HashSet<long>(scene.ComponentsOf(go).Select(c => c.FileId)) { go.FileId };
            own.Remove(book.FileId);
            List<Doc> docs = scene.Docs.Where(d => d.FileId != book.FileId).ToList();
            docs.Insert(docs.FindLastIndex(d => own.Contains(d.FileId)) + 1, book);
            return new SceneYaml(scene.Preamble, docs).Render();
        }

        static string StepOf(Region region, string root) => $"StoreWiring.{region.Name}.{root}";

        /// <summary>One vendor: found by root, class and wares; given its id unless it already sells as it.</summary>
        static void Wire(LayerPatch patch, List<Doc> comps, Seller s, IStoreWiringAssets assets, HashSet<long> claimed)
        {
            if (s.Kind == null || s.SellerId == null || !PlainId.IsMatch(s.SellerId))
                throw new Refusal($"{patch.Step}: {s} would sell as '{s.SellerId}', which is not a seller id (type.snake_case).");
            FieldInfo wares = WaresField(s.Kind);
            FieldInfo id = s.Kind.GetField(SellerIdField, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (id == null || id.FieldType != typeof(string) || !(id.IsPublic || id.IsDefined(typeof(SerializeField), false)))
                throw new Refusal($"{patch.Step}: {s.Kind.Name} serialises no string {SellerIdField}.");

            string guid = assets.WaresGuid(wares.FieldType, s.Wares);
            List<Doc> hits = comps.Where(c => c.IsScript(s.Kind.FullName) && ObjRef.Parse(c.Field(wares.Name)).Guid == guid).ToList();
            if (hits.Count != 1)
                throw new Refusal($"{patch.Step}: '{s.Root}' holds {hits.Count} {s.Kind.Name}s stocking {s.Wares} ({guid}); " +
                                  "the step needs exactly one.");
            Doc vendor = hits[0];
            if (!claimed.Add(vendor.FileId))
                throw new Refusal($"{patch.Step}: two rows of the wiring name {s} (&{vendor.FileId}).");

            string now = vendor.Field(SellerIdField);
            if (now == s.SellerId) return;
            if (!string.IsNullOrEmpty(now))
                throw new Refusal($"{patch.Step}: {s} (&{vendor.FileId}) sells as '{now}', and the wiring says '{s.SellerId}'. " +
                                  "The step never overwrites an id: put the scene or the wiring right by hand.");

            var lines = vendor.Lines.ToList();
            string line = $"  {SellerIdField}: {s.SellerId}";
            if (now == "") lines[lines.FindIndex(l => l.StartsWith($"  {SellerIdField}:", StringComparison.Ordinal))] = line;
            else
            {
                int at = lines.FindIndex(l => l.StartsWith($"  {wares.Name}: ", StringComparison.Ordinal));
                if (at < 0 || at + 1 >= lines.Count || !lines[at + 1].StartsWith($"  {WalletField}:", StringComparison.Ordinal))
                    throw new Refusal($"{patch.Step}: {s} (&{vendor.FileId}) does not hold its {WalletField} right after its " +
                                      $"{wares.Name}, where Unity writes its {SellerIdField} between them.");
                lines.Insert(at + 1, line);
            }
            patch.Edit(vendor, string.Join("\n", lines), $"{s} (&{vendor.FileId}): sells as {s.SellerId}");
            patch.Note($"{s.Root}'s {s.Kind.Name}", $"sells {s.Wares} as {s.SellerId}");
        }

        /// <summary>The vendor classes the step may ADD as a copy of one the counter already holds, in the order
        /// their new documents are written. Each is a plain wares + seller id + wallet + empty purchase event
        /// component, so a copy differs from its template by its wares and its id alone.</summary>
        // The bait shops first: St Peters' counter lists its three hook baits ahead of the four everyday goods,
        // so the food shops, added back alone, land last where the committed scene holds them.
        static readonly Type[] CopyableKinds = { typeof(BaitShop), typeof(SupplyShop), typeof(InstrumentShop) };

        /// <summary>
        /// The vendors the step may ADD: a <see cref="SupplyShop"/>, an <see cref="InstrumentShop"/> or a
        /// <see cref="BaitShop"/> (the St Peters store's hook baits, 2026-11-25; the same plain shape) the wiring
        /// lists on a counter that already holds at least one of that class. The new vendor is a copy of the
        /// counter's first of its class (same script, same GameObject, same <c>_walletProvider</c>, same empty
        /// purchase event), stocking the listed wares and selling as the row's id, written where Unity serialises
        /// <c>_sellerId</c>; it is listed last among the counter's components and its document follows the
        /// counter's own. Any other missing vendor is left to <see cref="Wire"/>, which refuses it. Returns the
        /// (class, wares) of the vendors added; one the counter already stocks is never added, so a second plan
        /// adds nothing.
        /// </summary>
        static HashSet<(Type, string)> AddMissingCopies(LayerPatch patch, SceneYaml scene, Doc go, List<Doc> comps,
                                                        List<Seller> rows, Region region, IStoreWiringAssets assets)
        {
            var added = new HashSet<(Type, string)>();
            IdAllocator ids = null;
            var entries = new List<string>();
            foreach (Type kind in CopyableKinds)
            {
                List<Seller> mine = rows.Where(s => s.Kind == kind).ToList();
                if (mine.Count == 0) continue;
                List<Doc> shops = comps.Where(c => c.IsScript(kind.FullName)).ToList();
                if (shops.Count == 0) continue;     // nothing to copy the wallet from: Wire refuses the missing one

                FieldInfo wares = WaresField(kind);
                var stocked = new HashSet<string>(shops.Select(c => ObjRef.Parse(c.Field(wares.Name)).Guid ?? ""), StringComparer.Ordinal);
                var missing = new List<(Seller Row, string Guid)>();
                foreach (Seller s in mine)
                {
                    string guid = assets.WaresGuid(wares.FieldType, s.Wares);
                    if (stocked.Contains(guid)) continue;
                    if (s.SellerId == null || !PlainId.IsMatch(s.SellerId))
                        throw new Refusal($"{patch.Step}: {s} would sell as '{s.SellerId}', which is not a seller id (type.snake_case).");
                    if (missing.Any(m => m.Guid == guid))
                        throw new Refusal($"{patch.Step}: two rows of the wiring name {s}.");
                    missing.Add((s, guid));
                }
                if (missing.Count == 0) continue;

                Doc template = shops[0];
                List<string> body = template.Lines.Skip(1).ToList();
                body.RemoveAll(l => l.StartsWith($"  {SellerIdField}:", StringComparison.Ordinal));
                int waresAt = body.FindIndex(l => l.StartsWith($"  {wares.Name}: ", StringComparison.Ordinal));
                if (waresAt < 0 || waresAt + 1 >= body.Count || !body[waresAt + 1].StartsWith($"  {WalletField}:", StringComparison.Ordinal))
                    throw new Refusal($"{patch.Step}: {NameOf(go)}'s {kind.Name} (&{template.FileId}) does not hold its {WalletField} right " +
                                      $"after its {wares.Name}; the step copies no shop it cannot read.");
                if (!body.Contains("      m_Calls: []"))
                    throw new Refusal($"{patch.Step}: {NameOf(go)}'s {kind.Name} (&{template.FileId}) has purchase calls wired; the step " +
                                      "copies only a shop with an empty purchase event.");
                ObjRef held = ObjRef.Parse(body[waresAt].Substring($"  {wares.Name}: ".Length));

                ids ??= new IdAllocator(scene);
                foreach ((Seller s, string guid) in missing)
                {
                    long id = ids.Next($"{region.Name}/{s.Root}/{kind.Name}/{s.Wares}");
                    string at = id.ToString(CultureInfo.InvariantCulture);
                    var lines = new List<string> { $"--- !u!114 &{at}" };
                    lines.AddRange(body);
                    lines[waresAt + 1] = $"  {wares.Name}: " + new ObjRef(held.FileId, guid, held.Type).Yaml;
                    lines.Insert(waresAt + 2, $"  {SellerIdField}: {s.SellerId}");
                    patch.Add(string.Join("\n", lines), $"{s} (&{at}), a copy of &{template.FileId} stocking {s.Wares}");
                    entries.Add($"  - component: {{fileID: {at}}}");
                    patch.Note($"{s.Root}'s {kind.Name}", $"added, sells {s.Wares} as {s.SellerId}");
                    added.Add((kind, s.Wares));
                }
            }
            if (entries.Count == 0) return added;

            var goLines = go.Lines.ToList();
            int head = goLines.IndexOf("  m_Component:");
            if (head < 0) throw new Refusal($"{patch.Step}: {NameOf(go)} (&{go.FileId}) lists no components.");
            int end = head + 1;
            while (end < goLines.Count && goLines[end].StartsWith("  - component: ", StringComparison.Ordinal)) end++;
            goLines.InsertRange(end, entries);
            patch.Edit(go, string.Join("\n", goLines), $"{NameOf(go)} (&{go.FileId}): lists its {entries.Count} new vendors last");

            var own = new HashSet<long>(comps.Select(c => c.FileId)) { go.FileId };
            patch.AddAfter = scene.Docs.Last(d => own.Contains(d.FileId)).FileId;
            return added;
        }

        /// <summary>
        /// The retired vendors still standing on one root, taken off it: each found by class and wares, exactly as
        /// <see cref="Wire"/> finds one, its document deleted and its entry taken out of the root's component list.
        /// A retired vendor must still sell as the row's id (the step never removes a vendor it cannot name), and
        /// a ware may not be both wired and retired on the same root. One already gone is nothing to do.
        /// </summary>
        static void Retire(LayerPatch patch, Doc go, List<Doc> comps, List<Seller> retired, List<Seller> wired,
                           IStoreWiringAssets assets, bool rootEdited)
        {
            var gone = new List<(Seller Row, Doc Vendor)>();
            foreach (Seller s in retired)
            {
                if (wired.Any(w => w.Kind == s.Kind && w.Wares == s.Wares))
                    throw new Refusal($"{patch.Step}: {s} is both wired and retired.");
                FieldInfo wares = WaresField(s.Kind);
                string guid = assets.WaresGuid(wares.FieldType, s.Wares);
                List<Doc> hits = comps.Where(c => c.IsScript(s.Kind.FullName) && ObjRef.Parse(c.Field(wares.Name)).Guid == guid).ToList();
                if (hits.Count == 0) continue;
                if (hits.Count > 1)
                    throw new Refusal($"{patch.Step}: '{s.Root}' holds {hits.Count} {s.Kind.Name}s stocking {s.Wares} ({guid}); " +
                                      "the step retires exactly one.");
                string now = hits[0].Field(SellerIdField);
                if (now != s.SellerId)
                    throw new Refusal($"{patch.Step}: {s} (&{hits[0].FileId}) sells as '{now}', and the retired row says '{s.SellerId}'. " +
                                      "The step removes only the vendor the row names.");
                gone.Add((s, hits[0]));
            }
            if (gone.Count == 0) return;
            if (rootEdited)
                throw new Refusal($"{patch.Step}: '{go.Field("m_Name")}' both gains and loses vendors in one plan. Apply one, then plan again.");

            var entries = new HashSet<string>(gone.Select(g => "  - component: {fileID: " + g.Vendor.FileId.ToString(CultureInfo.InvariantCulture) + "}"),
                                              StringComparer.Ordinal);
            List<string> goLines = go.Lines.Where(l => !entries.Contains(l)).ToList();
            if (goLines.Count != go.Lines.Length - gone.Count)
                throw new Refusal($"{patch.Step}: {NameOf(go)} (&{go.FileId}) does not list each retired vendor exactly once.");
            patch.Edit(go, string.Join("\n", goLines), $"{NameOf(go)} (&{go.FileId}): no longer lists its {gone.Count} retired vendors");
            foreach ((Seller s, Doc v) in gone)
            {
                patch.Delete(v, $"{s} (&{v.FileId}), retired");
                patch.Note($"{s.Root}'s {s.Kind.Name}", $"retired, no longer sells {s.Wares} as {s.SellerId}");
            }
        }

        static string NameOf(Doc go) => go.Field("m_Name") ?? "the counter";

        /// <summary>The one serialised field of a vendor class that holds its listing.</summary>
        internal static FieldInfo WaresField(Type kind)
        {
            List<FieldInfo> hits = kind.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(f => typeof(ICatalogListing).IsAssignableFrom(f.FieldType) &&
                            (f.IsPublic || f.IsDefined(typeof(SerializeField), false)))
                .ToList();
            if (hits.Count != 1)
                throw new Refusal($"StoreWiring: {kind.Name} serialises {hits.Count} fields holding a listing; the step needs exactly one.");
            return hits[0];
        }

        /// <summary>DialogueUI's patch: the wares book as a new document, listed last among its components,
        /// unless it holds one already. <see cref="ApplyAll"/> writes the document after DialogueUI's own.</summary>
        static LayerPatch Book(SceneYaml scene, Region region, IStoreWiringAssets assets)
        {
            Doc go = scene.RootNamed(BookRoot);
            var patch = new LayerPatch(StepOf(region, BookRoot), BookRoot, go.FileId);
            Type book = typeof(CatalogBookPresenter);
            int held = scene.ComponentsOf(go).Count(c => c.IsScript(book.FullName));
            if (held == 1) return patch;
            if (held > 1)
                throw new Refusal($"{patch.Step}: {BookRoot} (&{go.FileId}) holds {held} wares books; the step needs it to hold one at most.");

            ScriptRef script = assets.BookScript();
            long id = new IdAllocator(scene).Next($"{region.Name}/{BookRoot}/{book.Name}");
            string at = id.ToString(CultureInfo.InvariantCulture);
            patch.Add(string.Join("\n",
                          $"--- !u!114 &{at}",
                          "MonoBehaviour:",
                          "  m_ObjectHideFlags: 0",
                          "  m_CorrespondingSourceObject: {fileID: 0}",
                          "  m_PrefabInstance: {fileID: 0}",
                          "  m_PrefabAsset: {fileID: 0}",
                          $"  m_GameObject: {{fileID: {go.FileId.ToString(CultureInfo.InvariantCulture)}}}",
                          "  m_Enabled: 1",
                          "  m_EditorHideFlags: 0",
                          "  m_Script: " + script.Script.Yaml,
                          "  m_Name: ",
                          "  m_EditorClassIdentifier: " + script.ClassIdentifier),
                      $"{BookRoot}'s wares book, its {book.Name} (&{at})");

            var lines = go.Lines.ToList();
            int head = lines.IndexOf("  m_Component:");
            if (head < 0) throw new Refusal($"{patch.Step}: {BookRoot} (&{go.FileId}) lists no components.");
            int end = head + 1;
            while (end < lines.Count && lines[end].StartsWith("  - component: ", StringComparison.Ordinal)) end++;
            lines.Insert(end, $"  - component: {{fileID: {at}}}");
            patch.Edit(go, string.Join("\n", lines), $"{BookRoot} (&{go.FileId}): lists its wares book &{at} last");
            patch.Note(BookRoot, "holds the wares book", book.Name);
            return patch;
        }

        // =====================================================================================
        //  the menu: plan against the scene FILES, write the patches, apply only when asked
        // =====================================================================================

        [MenuItem("Hidden Harbours/World/Store Wiring/Write the Store Patches (dry run)")]
        static void WriteMenu() => FromMenu(apply: false);

        [MenuItem("Hidden Harbours/World/Store Wiring/Apply the Store Patches")]
        static void ApplyMenu()
        {
            if (EditorUtility.DisplayDialog("Store wiring",
                    "Write the store's seller ids and wares books into the StPeters.unity and NineMileCreek.unity FILES?\n\n" +
                    "Both scenes must be closed. The patches are written to " + PatchFolder + " first.", "Apply", "Cancel"))
                FromMenu(apply: true);
        }

        /// <summary>The dry run for <c>-executeMethod</c>: a refusal fails the run instead of logging.</summary>
        public static void WriteStorePatchesBatch() => Run(apply: false);

        /// <summary>The apply for <c>-executeMethod</c>, the menu's own path.</summary>
        public static void ApplyStorePatchesBatch() => Run(apply: true);

        static void FromMenu(bool apply)
        {
            try
            {
                Run(apply);
            }
            catch (Refusal r)
            {
                Debug.LogError(r.Message);
            }
        }

        /// <summary>Plan both regions' patches against their scene files, write them to <see cref="PatchFolder"/>,
        /// and apply them only when asked, with both scenes closed. Nothing is written until every patch of
        /// both regions is planned and sealed.</summary>
        public static List<LayerPatch> Run(bool apply)
        {
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    foreach (Region r in Regions)
                        if (string.Equals(SceneManager.GetSceneAt(i).path, r.ScenePath, StringComparison.Ordinal))
                            throw new Refusal($"{r.Name} is open in the editor. Close it first: an open scene would overwrite the file on its next save.");

            var assets = new EditorStoreWiringAssets();
            var texts = new List<string>();
            var plans = new List<List<LayerPatch>>();
            foreach (Region r in Regions)
            {
                string text = File.ReadAllText(r.ScenePath);
                texts.Add(text);
                plans.Add(Plan(text, r, assets));
            }

            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            var all = new List<LayerPatch>();
            for (int i = 0; i < Regions.Count; i++)
            {
                foreach (LayerPatch p in plans[i])
                    File.WriteAllText(Path.Combine(PatchFolder, p.Step + ".patch.yaml"), p.ToYaml(), utf8);
                string result = ApplyAll(texts[i], plans[i]);
                if (apply && result != texts[i]) File.WriteAllText(Regions[i].ScenePath, result, utf8);
                all.AddRange(plans[i]);
            }
            string summary = string.Join("\n", all.Select(p => p.Summary()));
            if (apply) Debug.Log($"[StoreWiringPatch] applied to {StPeters.ScenePath} and {NineMileCreek.ScenePath} (patches in {PatchFolder}):\n{summary}");
            else Debug.Log($"[StoreWiringPatch] dry run, nothing written to the scenes (patches in {PatchFolder}):\n{summary}");
            return all;
        }
    }
}
#endif
