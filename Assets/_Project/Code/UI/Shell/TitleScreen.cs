using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// The title page (M1 §7.8) — the first thing a tester sees, and the only door into the game.
    /// Continue, New game, Quit; and the confirm that stands between an impatient click and somebody's
    /// harbour.
    ///
    /// <para><b>It is a view, not the state.</b> <see cref="ShellFlow"/> owns the phase and stopped the
    /// clock before this page existed; the page renders that phase and reports the player's choice back.
    /// It never freezes time itself, so there is exactly one thing in the project that can stop the world
    /// (rule 5, and the tide table's precedent).</para>
    ///
    /// <para><b>The picture is a painted harbour</b> (<see cref="TitlePictureDef"/>), with the title drawn
    /// over the dark water and the choices on slips of paper. The live world still stands stopped behind it;
    /// if the painting is ever missing, the page falls back to a wash over that.</para>
    ///
    /// <para><b>And it says which build it is</b> (<see cref="BuildInfo"/>), in the corner — §7.8's exit
    /// criterion. A playtest report that cannot be pinned to a build is worth very little.</para>
    ///
    /// <para>Self-building and code-driven (no prefab), like the HUD, the tide table and the market
    /// screens; reads state only through Core, which the UI assembly's references structurally enforce.
    /// Laid out by <see cref="TitleLayout"/> in whole screen pixels when it opens and again when the window
    /// changes size; between those it does nothing per frame but slide the picture (rule 7).</para>
    /// </summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        private static TitleScreen _instance;

        /// <summary>True while the page is up.</summary>
        public static bool IsOpen => _instance != null;

        // The words and paper stand one step above the painting, which has a canvas of its own.
        private const int PageOrder = PaperUi.TitleSortingOrder + 1;

        private readonly TitlePaper _paper = new TitlePaper();
        private Canvas _picture, _page;
        private TitleHarbour _harbour;
        private TitleLayout _layout;
        private RectTransform _host;
        private Image _shade;           // over the painting: clear on the menu, dusk behind the card
        private GameObject _menu;       // the title and its lines
        private GameObject _confirm;    // the New Game confirm, built lazily and toggled
        private GameObject _lastChosen;

        /// <summary>Open the page (reusing the one that is up, if any). Argument-free so any opener can
        /// call it — today the shell presenter, on the phase edge.</summary>
        public static TitleScreen Open()
        {
            if (_instance == null)
            {
                var go = new GameObject("TitleScreen");
                _instance = go.AddComponent<TitleScreen>();   // Awake builds the page
            }
            return _instance;
        }

        /// <summary>Take the page down, if it is up. Safe to call when it is not.</summary>
        public static void CloseIfOpen()
        {
            if (_instance != null) _instance.Close();
        }

        private void Awake()
        {
            PaperUi.EnsureEventSystem();
            Build();
        }

        private void OnDestroy()
        {
            if (_instance == this) { _instance = null; _paper.LetGo(); }
        }

        /// <summary>Release the slot NOW rather than at end of frame — <see cref="Object.Destroy"/> only
        /// resolves when the frame does, and until then a closed page would still answer
        /// <see cref="IsOpen"/> and a same-frame reopen would hand back the page on its way out (the
        /// tide table's regression, avoided here by construction). The pictures go now too, after the page
        /// has stopped drawing them: a page opened later this frame loads its own.</summary>
        private void Close()
        {
            if (_instance == this) _instance = null;
            gameObject.SetActive(false);
            _paper.LetGo();
            Destroy(gameObject);
        }

        // Cancel backs out of the confirm — the destructive question is never a trap you have to answer.
        // At the top level there is nothing to cancel to: Quit is a line on the menu, not a keypress.
        private void Update()
        {
            KeepAChoice();
            FitWindow();
            if (_confirm == null || !_confirm.activeSelf) return;

            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) ||
                (pad != null && pad.buttonEast.wasPressedThisFrame))
                ShowMenu();
        }

        // ---- the page ---------------------------------------------------------------------------

        private void Build()
        {
            _picture = TitlePaper.MakeCanvas(transform, "TitlePicture_Canvas", PaperUi.TitleSortingOrder);
            _page = TitlePaper.MakeCanvas(transform, "TitleScreen_Canvas", PageOrder);
            _page.gameObject.AddComponent<GraphicRaycaster>();

            _harbour = _picture.gameObject.AddComponent<TitleHarbour>();
            if (!_harbour.Show(TitlePictureDef.Load(), _paper, _picture.transform))
            {
                Debug.LogWarning("[Shell] The title's painting is missing; the live harbour shows instead.");
                var ground = TitlePaper.MakeRect(_picture.transform, "Ground", 0, 0, 0, 0);
                PaperUi.MakeWash(ground, PaperUi.WashNear, PaperUi.WashFar, horizontal: true);
            }
            FitWindow();
        }

        /// <summary>Lay the page out for the window it is in, and again whenever that changes size. The
        /// player stays where he was: on the same line, with the question still open if it was.</summary>
        private void FitWindow()
        {
            Vector2 size = _page.pixelRect.size;
            if (size.x < 1f || size.y < 1f) size = new Vector2(Screen.width, Screen.height);
            int w = Mathf.RoundToInt(size.x), h = Mathf.RoundToInt(size.y);
            if (_host != null && w == _layout.W && h == _layout.H) return;

            bool asking = _confirm != null && _confirm.activeSelf;
            string chosen = _lastChosen != null ? _lastChosen.name : null;
            var events = EventSystem.current;
            GameObject elsewhere = events != null ? events.currentSelectedGameObject : null;
            if (_host != null)
            {
                _host.gameObject.SetActive(false);
                Destroy(_host.gameObject);
                _confirm = null;
            }

            _layout = new TitleLayout(w, h);
            _harbour.Fit(_layout);
            _host = TitlePaper.MakeRect(_page.transform, "Content", 0, 0, w, h);

            _shade = TitlePaper.MakeFill(_host, "Shade", 0, 0, w, h, Color.clear);
            _shade.raycastTarget = true;   // eats clicks meant for the world
            BuildFoot();
            BuildMenu();
            if (asking) ShowConfirm();

            Transform again = chosen != null ? (asking ? _confirm : _menu).transform.Find(chosen) : null;
            if (again != null) Choose(again);

            // Behind the settings sheet the choice belongs to the sheet.
            if (events != null && !_page.gameObject.activeInHierarchy) events.SetSelectedGameObject(elsewhere);
        }

        private void BuildFoot()
        {
            TitleLayout at = _layout;
            int t = at.Letter;
            TitlePaper.MakeFill(_host, "Foot", 0, at.BarTop, at.W, at.BarHeight, TitlePaper.Bar);
            TitlePaper.MakeFill(_host, "FootEdge", 0, at.BarTop, at.W, Mathf.Max(1, at.Paper / 2), TitlePaper.BarEdge);

            int x = MakeHint(at.MarginX, KeyNames.ArrowsEither, ShellStrings.HintChoose);
            MakeHint(x, KeyNames.ConfirmEither, ShellStrings.HintPick);

            // Which build this is, in the corner where a version belongs — §7.8's exit criterion. Quiet
            // enough to ignore while playing, and right there in the first screenshot of any bug report.
            string line = BuildInfo.StampLine;
            _paper.MakeWords(_host, "BuildStamp", line, t, at.StampX(line), at.FootTextY,
                             TitleLayout.WordsWidth(line, t), TitleLayout.Line * t, TitlePaper.ChalkSoft);
        }

        /// <summary>A key cap and what it does; returns where the next one starts.</summary>
        private int MakeHint(int x, string key, string does)
        {
            int t = _layout.Letter, y = _layout.FootTextY;
            RectInt cap = _layout.Key(x, key);
            TitlePaper.MakeSheet(_host, "Key", _paper.Part("paper_key"), cap, t);
            _paper.MakeWords(_host, "KeyName", key, t, x + 4 * t, y, cap.width, TitleLayout.Line * t, TitlePaper.Ink);
            int after = cap.xMax + 4 * t, wide = TitleLayout.WordsWidth(does, t);
            _paper.MakeWords(_host, "KeyDoes", does, t, after, y, wide, TitleLayout.Line * t, TitlePaper.ChalkSoft);
            return after + wide + 9 * t;
        }

        private void BuildMenu()
        {
            TitleLayout at = _layout;
            _menu = MakeColumn("Menu");
            Transform column = _menu.transform;

            Image drawn = TitlePaper.MakePicture(column, "Wordmark", _paper.Part(at.WordmarkName),
                                                 at.Wordmark.x, at.Wordmark.y, at.Paper);
            // The same title as words, for the day the drawing is missing.
            Text spelled = _paper.MakeWords(column, "WordmarkWords", ShellStrings.GameTitle, 2 * at.Letter,
                                            at.MarginX, at.Wordmark.y, at.W - at.MarginX, 20 * at.Letter, TitlePaper.Chalk);
            spelled.enabled = drawn.sprite == null;
            if (!at.Small)
                TitlePaper.MakePicture(column, "Wave", _paper.Part("title_wave_4"), at.Wave.x, at.Wave.y, at.Paper);

            // Up to four lines, built in the order the player should walk them. Continue is offered only
            // when there is something behind it — a first launch must not dangle a button that loads
            // nothing (and would silently mean "new game" if it were pressed).
            bool canContinue = ShellFlow.HasGameToContinue;
            var items = new Selectable[canContinue ? 4 : 3];
            int n = 0;

            MakeTag(column, at.Row(0), canContinue ? DescribeSavedGame() : ShellStrings.NoGameYet);
            if (canContinue) items[n] = MenuLine(column, "Continue", ShellStrings.Continue, n++, OnContinue);
            items[n] = MenuLine(column, "NewGame", ShellStrings.NewGame, n++, OnNewGame);
            items[n] = MenuLine(column, "Settings", ShellStrings.Settings, n++, OnSettings);
            items[n] = MenuLine(column, "Quit", ShellStrings.Quit, n, OnQuit);

            PaperUi.WireVerticalNavigation(items);
        }

        private TitleLine MenuLine(Transform column, string name, string words, int row,
                                   UnityEngine.Events.UnityAction onClick)
            => _paper.MakeLine(column, name, words, _layout.Row(row), _layout, onPaper: false, danger: false, onClick);

        /// <summary>The paper tag beside the first line: which game is waiting, or that none is.</summary>
        private void MakeTag(Transform column, RectInt row, string words)
        {
            if (words.Length == 0) return;
            int t = _layout.Letter;
            RectInt tag = _layout.Tag(row, words);
            TitlePaper.MakeSheet(column, "Tag", _paper.Part("paper_tag"), tag, t);
            _paper.MakeWords(column, "TagWords", words, t, tag.x + 5 * t, tag.y + 2 * t,
                             tag.width - 9 * t, tag.height, TitlePaper.Ink, fold: true);
        }

        /// <summary>The line beside Continue: which game is waiting. A missing or not-yet-loaded save
        /// service degrades to no line at all rather than a plausible wrong one (P1 truth).</summary>
        private static string DescribeSavedGame()
        {
            var save = GameServices.Save;
            SaveData data = save != null ? save.Current : null;
            return data == null ? string.Empty : ShellStrings.SavedGameSummary(data.DayIndex, data.Money);
        }

        // ---- the confirm ------------------------------------------------------------------------

        /// <summary>
        /// The guard on the destructive line. Built lazily (a first launch never sees it) and kept
        /// alongside the menu rather than replacing it, so backing out is instant and cannot half-build.
        /// The SAFE answer is first and takes the selection — a player who mashes Enter keeps their game.
        /// </summary>
        private void ShowConfirm()
        {
            if (_confirm == null) BuildConfirm();
            _menu.SetActive(false);
            _confirm.SetActive(true);
            _shade.color = TitlePaper.Shade;
            Choose(_confirm.transform.Find("KeepGame"));
        }

        private void ShowMenu()
        {
            if (_confirm != null) _confirm.SetActive(false);
            _menu.SetActive(true);
            _shade.color = Color.clear;
            Choose(_menu.transform.Find("NewGame"));
        }

        private void BuildConfirm()
        {
            TitleLayout at = _layout;
            int t = at.Letter;
            TitleLayout.CardRects card = at.Card(ShellStrings.ConfirmNewGameBody);
            _confirm = MakeColumn("Confirm");
            Transform column = _confirm.transform;

            TitlePaper.MakeSheet(column, "Card", _paper.Part("paper_card"), card.Card, at.Paper);
            TitlePaper.MakePicture(column, "Tape", _paper.Part("tape_36"), card.Tape.x, card.Tape.y, at.Paper);

            MakeWords(column, "Title", ShellStrings.ConfirmNewGameTitle, card.TitleLetter, card.Title, TitlePaper.Ink);
            MakeWords(column, "Body", ShellStrings.ConfirmNewGameBody, t, card.Body, TitlePaper.Ink, fold: true);
            // What is actually at stake, in the same words the menu used to describe it.
            MakeWords(column, "Saved", DescribeSavedGame(), t, card.Saved, TitlePaper.InkSoft);

            TitleLine keep = _paper.MakeLine(column, "KeepGame", ShellStrings.ConfirmNewGameNo, card.Keep, at,
                                             onPaper: true, danger: false, ShowMenu);
            TitleLine overwrite = _paper.MakeLine(column, "Overwrite", ShellStrings.ConfirmNewGameYes, card.Overwrite, at,
                                                  onPaper: true, danger: true, OnConfirmNewGame);

            PaperUi.WireVerticalNavigation(new Selectable[] { keep, overwrite });
            if (at.Small) { BesideEachOther(keep, overwrite); BesideEachOther(overwrite, keep); }
        }

        private void MakeWords(Transform column, string name, string words, int letter, RectInt at, Color ink,
                               bool fold = false)
            => _paper.MakeWords(column, name, words, letter, at.x, at.y, at.width, at.height, ink, fold);

        /// <summary>On a small page the two answers stand side by side, so left and right walk them too.</summary>
        private static void BesideEachOther(Selectable line, Selectable other)
        {
            Navigation nav = line.navigation;
            nav.selectOnLeft = nav.selectOnRight = other;
            line.navigation = nav;
        }

        // ---- choices ----------------------------------------------------------------------------

        private void OnContinue() => ShellFlow.ContinueGame();

        private void OnNewGame()
        {
            // Nothing to lose on a first launch — the confirm would be a question with one answer.
            if (ShellFlow.HasGameToContinue) ShowConfirm();
            else ShellFlow.StartNewGame();
        }

        private void OnConfirmNewGame() => ShellFlow.StartNewGame();

        /// <summary>The settings sheet opens over the page and hides it, so Back lands back on the title
        /// rather than dumping the player somewhere. A tester must be able to fix the volume BEFORE
        /// starting, not only after being startled by it.</summary>
        private void OnSettings()
        {
            PaperUi.SetPageVisible(_host, false);   // the painting stays up behind the sheet
            SettingsSheet.Open(ReturnFromSettings);
        }

        private void ReturnFromSettings()
        {
            if (_host == null) return;
            PaperUi.SetPageVisible(_host, true);
            Choose(_host.Find("Menu/Settings"));
        }

        private void OnQuit() => ShellQuit.QuitApplication();

        // ---- helpers ----------------------------------------------------------------------------

        private void Choose(Transform line)
        {
            var events = EventSystem.current;
            if (events == null || line == null) return;
            _lastChosen = line.gameObject;
            events.SetSelectedGameObject(_lastChosen);
        }

        /// <summary>A click on the open water takes the choice away from every line. Give it back to the
        /// line that had it, so there is always a slip on the page and the keys always have a place to start.</summary>
        private void KeepAChoice()
        {
            var events = EventSystem.current;
            if (events == null || !_page.gameObject.activeInHierarchy) return;
            GameObject chosen = events.currentSelectedGameObject;
            if (chosen != null && chosen.activeInHierarchy) _lastChosen = chosen;
            else if (_lastChosen != null && _lastChosen.activeInHierarchy) events.SetSelectedGameObject(_lastChosen);
        }

        /// <summary>A full-size group inside the page, so a whole column of content can be shown or hidden
        /// as one thing.</summary>
        private GameObject MakeColumn(string name)
            => TitlePaper.MakeRect(_host, name, 0, 0, _layout.W, _layout.H).gameObject;
    }
}