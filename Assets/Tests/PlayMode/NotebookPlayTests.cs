using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The notebook, taken out and put away for real.</b> The real pause menu, its real Notebook row,
    /// the real Core signal, and the real presenter answering it — end to end, with nothing stubbed
    /// between the click and the book.
    ///
    /// <para><b>What this proves that EditMode cannot.</b> Four things, and the first two are the whole
    /// reason the file exists. (1) The book <b>installs itself</b>: <c>[RuntimeInitializeOnLoadMethod]</c>
    /// does not run in EditMode, so only here can "something answers the row" be asserted rather than
    /// assumed — before this landed, the row published into an empty room. (2) The two modules are
    /// actually wired: UI publishes, World answers, and neither references the other. (3) The cancel-key
    /// latch EXPIRES — that needs a frame to pass, and a frame is exactly what EditMode does not have.
    /// (4) The holds are released across real <c>Update</c>s rather than inside one call stack.</para>
    ///
    /// <para><b>⚠ Driven through the component API, never through keys.</b> A virtual key press is
    /// undeliverable to the new Input System's device state in a headless run, so a test that "pressed
    /// Esc" would be asserting on a press that never happened. <see cref="NotebookPresenter.Close"/> is
    /// the same method this component's own <c>Update</c> calls on that press, so what is driven here is
    /// what the press does.</para>
    ///
    /// <para><b>⚠ The book under test is the INSTALLED one.</b> It self-installs onto a
    /// <c>DontDestroyOnLoad</c> host and destroys any rival, so standing up a second would be testing an
    /// object torn down underneath the assertions. <see cref="NotebookPresenter.Instance"/> is that
    /// one.</para>
    ///
    /// <para>The scene is created here and unloaded in teardown — a scene left resident reds other files
    /// with failures that read like gameplay bugs.</para>
    /// </summary>
    public class NotebookPlayTests
    {
        const string SceneName = "Notebook_Test";

        Scene _scene;
        NotebookPresenter _book;

        static Button FindButton(string name)
            => Object.FindObjectsByType<Button>()
                     .FirstOrDefault(b => b.gameObject.activeInHierarchy && b.name == name);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _scene = SceneManager.CreateScene(SceneName);
            SceneManager.SetActiveScene(_scene);

            // One listener, so a play-mode scene does not log "there are no audio listeners" every frame.
            new GameObject("Rig", typeof(AudioListener));

            _book = NotebookPresenter.Instance;
            Assert.NotNull(_book, "⭐ the book self-installs at AfterSceneLoad; if it did not, NOTHING in " +
                                  "the game answers the pause menu's Notebook row");

            // ⚠️ RE-ARM THE SUBSCRIPTION. The presenter subscribes once, in OnEnable, at install — and any
            // test in the suite that calls EventBus.Clear<NotebookRequested>() to isolate its own
            // assertion would drop every handler on that channel including this one. Whether that has
            // happened depends on test order, so this cycles OnDisable/OnEnable to put it back rather
            // than betting on running first. (Close on the way down is a no-op while shut.)
            _book.enabled = false;
            _book.enabled = true;

            InteractionGate.Reset();
            MoveActionClaim.Reset();
            CancelKeyClaim.Reset();

            yield return null;   // let Awake/OnEnable/Start land before anything is driven
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_book != null) { _book.OverrideJuice(null); _book.Close(); }
            PauseMenu.CloseIfOpen();
            ShellPause.Reset();

            // The purse follows money all the time, not only while the book is up — so a wallet or a
            // sale left behind here would letter the next test's head with the last one's balance.
            GameServices.Wallet = null;
            EventBus.Publish(new MoneyChanged(newBalance: 0, delta: -1));

            InteractionGate.Reset();
            MoveActionClaim.Reset();
            CancelKeyClaim.Reset();

            if (_scene.IsValid() && _scene.isLoaded) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(_scene);
        }

        // =============================================================================
        //  opening it
        // =============================================================================

        [UnityTest]
        public IEnumerator The_pause_menus_Notebook_row_actually_opens_the_book()
        {
            PauseMenu.Open();
            yield return null;
            Assert.IsTrue(PauseMenu.IsOpen, "…the menu is up to be clicked");

            Button row = FindButton("Notebook");
            Assert.NotNull(row, "the row the whole binding hangs off");

            row.onClick.Invoke();
            yield return null;

            Assert.IsFalse(PauseMenu.IsOpen,
                           "the menu goes away first — the book is a thing she holds standing in the " +
                           "world, not another page of the menu");
            Assert.IsTrue(_book.IsOpen,
                          "⭐ AND THE BOOK IS UP. UI published, World answered, and neither names the other");
        }

        [UnityTest]
        public IEnumerator An_open_book_owns_the_verb_the_axis_and_the_cancel_key()
        {
            EventBus.Publish(new NotebookRequested("test"));
            yield return null;

            Assert.IsTrue(_book.IsOpen);
            Assert.IsTrue(InteractionGate.IsBlocked,
                          "so the press that turns a page cannot also board a boat");
            Assert.IsTrue(MoveActionClaim.IsClaimed,
                          "⭐ the walk keys are dead: PlayerWalkController.ReadInput returns zero while " +
                          "this is up, which is what stops a page turn walking her off the wharf");
            Assert.IsTrue(NotebookPresenter.OwnsCancelKey, "and Esc is the book's");
        }

        [UnityTest]
        public IEnumerator The_skipper_putting_him_ashore_shuts_the_book()
        {
            EventBus.Publish(new NotebookRequested("test"));
            yield return null;
            Assert.IsTrue(_book.IsOpen);
            EventBus.Publish(new CalledAshore());
            Assert.IsFalse(_book.IsOpen);
            Assert.IsFalse(InteractionGate.IsBlocked, "and the world has its keys back");
            Assert.IsFalse(MoveActionClaim.IsClaimed);
        }

        [UnityTest]
        public IEnumerator The_book_stays_up_across_frames_rather_than_being_shut_by_the_press_that_opened_it()
        {
            EventBus.Publish(new NotebookRequested("test"));

            // Three frames of the real Update. Nothing is pressed, so nothing may close it — and in
            // particular the _openedFrame guard must not be the only thing holding it open.
            yield return null;
            yield return null;
            yield return null;

            Assert.IsTrue(_book.IsOpen, "a book that shut itself would be a book nobody ever saw");
            Assert.IsTrue(InteractionGate.IsBlocked, "and the holds are still up with it");
            Assert.IsTrue(MoveActionClaim.IsClaimed);
        }

        // =============================================================================
        //  shutting it — the race the wardrobe lane measured
        // =============================================================================

        [UnityTest]
        public IEnumerator Shutting_it_hands_everything_back_and_the_pause_menu_does_not_open_behind_it()
        {
            EventBus.Publish(new NotebookRequested("test"));
            yield return null;
            Assert.IsTrue(_book.IsOpen);

            _book.Close();

            // ⭐ NO YIELD. This is the frame the Esc press landed on, and it is the whole point:
            // ShellPresenter reads the same key in its own Update, in an order Unity does not define, so
            // on this frame the answer must still be "the book's" even though the book has already gone.
            // Without it, whether Esc also opened the pause menu on the way out would be a coin toss on
            // component order.
            Assert.IsFalse(_book.IsOpen, "…the book really is shut");
            Assert.IsTrue(NotebookPresenter.OwnsCancelKey,
                          "⭐ but the press is spent — which is what CanTogglePause reads, and why it declines");
            Assert.IsFalse(PauseMenu.IsOpen, "so no pause menu appeared behind the closing book");

            Assert.IsFalse(InteractionGate.IsBlocked, "the world's keys are the world's again");
            Assert.IsFalse(MoveActionClaim.IsClaimed, "⭐ and she can walk");

            yield return null;
            Assert.IsFalse(NotebookPresenter.OwnsCancelKey,
                           "⭐ and by the NEXT frame Esc is the shell's again — the latch is one frame " +
                           "wide, or it would wedge the pause menu off for good");
            Assert.IsFalse(PauseMenu.IsOpen);
        }

        [UnityTest]
        public IEnumerator A_second_ask_puts_it_away_as_surely_as_the_first_took_it_out()
        {
            EventBus.Publish(new NotebookRequested("test"));
            yield return null;
            Assert.IsTrue(_book.IsOpen);

            EventBus.Publish(new NotebookRequested("test"));
            yield return null;

            Assert.IsFalse(_book.IsOpen, "the same signal is the toggle — a desk, a bedside table, the row");
            Assert.IsFalse(InteractionGate.IsBlocked);
            Assert.IsFalse(MoveActionClaim.IsClaimed);
        }

        [UnityTest]
        public IEnumerator A_book_left_open_when_its_host_is_disabled_still_gives_the_player_back()
        {
            EventBus.Publish(new NotebookRequested("test"));
            yield return null;
            Assert.IsTrue(MoveActionClaim.IsClaimed);

            // The one nobody presses: the component going away with the book still up.
            _book.enabled = false;
            yield return null;

            Assert.IsFalse(_book.IsOpen);
            Assert.IsFalse(InteractionGate.IsBlocked);
            Assert.IsFalse(MoveActionClaim.IsClaimed, "⭐ a torn-down book cannot leave her unable to move");

            _book.enabled = true;   // put the installed one back for whoever runs next
            yield return null;
        }

        // =============================================================================
        //  what is actually on the page
        // =============================================================================

        [UnityTest]
        public IEnumerator It_opens_onto_the_games_own_contents_with_nobody_having_wired_them()
        {
            EventBus.Publish(new NotebookRequested("test"));
            yield return null;

            // Nothing called WireContent — the installed book resolved its own sources. The permanent
            // stubs are the readable proof that it did: TASKS, DONE and NOTES are furniture, and their
            // presence means Build() ran over real suppliers rather than over four nulls.
            Assert.GreaterOrEqual(_book.Tabs.Count, 3,
                                  "the three permanent stubs at least — the book found its own contents");
            Assert.LessOrEqual(_book.Chips().Count, 6,
                               "and never more stubs than the fore-edge holds");

            Assert.Greater(_book.Fit.Cols, 0, "it laid out at a real size for this screen");
            Assert.Greater(_book.Fit.Lines, 0);
        }

        [UnityTest]
        public IEnumerator It_dresses_itself_from_Resources_since_no_builder_can_hand_it_anything()
        {
            EventBus.Publish(new NotebookRequested("test"));
            yield return null;

            // The face is the readable half of "did the runtime art path work at all" — it is a single
            // asset, loaded by key, through the same mechanism as all 26 pieces. A null here in a project
            // where the bake IS committed means the Resources root moved, and the whole book would be
            // drawn in grey rectangles and the built-in legacy font.
            Assert.IsTrue(_book.HasKitFace,
                          "⭐ the book is set in the kit's own hand, resolved at runtime with nothing " +
                          "wired — if this is red, check that the baked face is still inside a folder " +
                          "named 'Resources' (HarbourType.ResourceKey)");
        }

        // =============================================================================
        //  the purse — where the money went on 2026-08-22
        // =============================================================================
        //  The owner's diegetic ruling took the balance off the HUD band: a balance is something she
        //  KEEPS, so it is looked up in the book she keeps it in. These prove the head actually letters
        //  it, and that the payout the band used to flash survives in its new home.

        [UnityTest]
        public IEnumerator The_purse_letters_the_wallet_balance()
        {
            var wallet = new FakePurse();
            wallet.Add(1240);
            GameServices.Wallet = wallet;

            _book.Open();
            yield return null;

            Assert.AreEqual("₲1,240", _book.PurseLine(),
                            "⭐ the money is in the book now — the head reads what she is carrying");
        }

        [UnityTest]
        public IEnumerator The_purse_follows_a_balance_with_no_wallet_to_ask()
        {
            // The greybox and the dev cores run without an IWallet; a MoneyChanged still carries the
            // authoritative number, and the book must take it rather than letter a confident zero.
            GameServices.Wallet = null;

            _book.Open();
            yield return null;

            EventBus.Publish(new MoneyChanged(newBalance: 96, delta: 96));
            yield return null;

            Assert.AreEqual("₲96", _book.PurseLine());
        }

        [UnityTest]
        public IEnumerator A_sale_annotates_the_purse_and_a_spend_clears_it()
        {
            var wallet = new FakePurse();
            wallet.Add(1240);
            GameServices.Wallet = wallet;

            _book.Open();
            yield return null;
            Assert.AreEqual("₲1,240", _book.PurseLine(), "precondition: just the balance");

            // The payout the HUD band used to flash, in its new home: beside the balance it moved. Since the
            // three moments (#816, docs/design/three-moments.md §4.2) the sale PLAYS first — coins crate → purse
            // with the balance climbing behind them on unscaled time — and the note is the receipt once the
            // climb has landed. With the moments off (GameConfig.Juice.MomentsEnabled) the receipt is immediate.
            // ⚠️ PIN THE KNOB — BOTH WAYS. The presenter reads GameConfig.Juice and falls back to
            // JuiceSettings.Default (moments ON) when no config is wired, which is the case in this bare
            // fixture scene on CI. A test that reads the knob from a DIFFERENT source than the presenter
            // (run 34377592807 read "off" from a null config while the presenter played) is a test of the
            // fixture, not the book; and a test that only ever takes the branch the fixture happens to land
            // in leaves the other branch untested. So: pin OFF and sell, pin ON and sell. Both branches
            // always execute. Production's Default fallback is not touched.

            // OFF: the shipped behaviour before #816 — the receipt is there the next frame.
            JuiceSettings off = JuiceSettings.Default;
            off.MomentsEnabled = false;
            _book.OverrideJuice(off);
            EventBus.Publish(new CatchSold(totalPaid: 48, count: 3));
            yield return null;
            Assert.IsFalse(_book.SaleAnimating, "moments off: nothing plays");
            StringAssert.Contains("+₲48", _book.PurseLine(), "moments off: the receipt is immediate");

            // ...and it must not outlive the money. "+₲48" beside a balance she has since spent is a
            // claim about a balance that no longer contains it.
            EventBus.Publish(new MoneyChanged(newBalance: 1000, delta: -288));
            yield return null;
            Assert.AreEqual("₲1,000", _book.PurseLine(), "spending clears the last sale's annotation");

            // ON: the sale PLAYS first, and the note is the receipt once the climb has landed.
            JuiceSettings on = JuiceSettings.Default;
            on.MomentsEnabled = true;
            _book.OverrideJuice(on);
            EventBus.Publish(new CatchSold(totalPaid: 60, count: 4));
            yield return null;
            Assert.IsTrue(_book.SaleAnimating, "moments on: the sale plays first — the coins and the balance's climb");
            StringAssert.DoesNotContain("+₲60", _book.PurseLine(), "no receipt while the balance is still climbing");
            // WALL time, not frames: the presenter ticks the climb on unscaledDeltaTime, and a CI frame is
            // not a fixed slice of time. Wait until the climb reports landed or 5 real seconds have passed.
            float deadline = Time.realtimeSinceStartup + 5f;
            while (_book.SaleAnimating && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(_book.SaleAnimating, "the coins and the climb land in CoinFly*/SaleCountUpSeconds, well under 5 s of wall time");
            StringAssert.Contains("+₲60", _book.PurseLine(),
                                  "the sale is READ in the book rather than flashed over the game");

            EventBus.Publish(new MoneyChanged(newBalance: 700, delta: -300));
            yield return null;
            Assert.AreEqual("₲700", _book.PurseLine(), "moments on: spending clears the receipt just the same");
        }

        [UnityTest]
        public IEnumerator A_sale_made_while_the_book_was_shut_is_there_when_it_opens()
        {
            // The ordinary case, and the reason the purse follows money even while the book is away:
            // she sells on the wharf and checks her book afterwards.
            GameServices.Wallet = null;

            EventBus.Publish(new MoneyChanged(newBalance: 288, delta: 288));
            EventBus.Publish(new CatchSold(totalPaid: 288, count: 12));
            yield return null;
            Assert.IsFalse(_book.IsOpen, "precondition: it all happened with the book shut");

            _book.Open();
            yield return null;

            StringAssert.Contains("₲288", _book.PurseLine());
            StringAssert.Contains("+₲288", _book.PurseLine());
        }

        private sealed class FakePurse : IWallet
        {
            public int Money { get; private set; }
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount) { if (amount > Money) return false; Money -= amount; return true; }
        }
    }
}
