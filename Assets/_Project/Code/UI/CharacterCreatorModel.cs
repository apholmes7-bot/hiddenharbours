using System;
using System.Collections.Generic;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>Choices and input state only. The live player is the preview; Core owns every write.</summary>
    public sealed class CharacterCreatorModel
    {
        private readonly CharacterBuilderDef _builder;
        private readonly CharacterWardrobeDef _wardrobe;
        private readonly IPlayerAppearance _appearance;
        private readonly ITraitService _traits;
        private readonly List<TraitDef> _traitDefs = new List<TraitDef>();
        private readonly CharacterRecipe _openingRecipe;
        private readonly string _openingOutfit;
        private readonly string _openingName;
        private readonly List<string> _bodies = new List<string>();
        private readonly List<string> _unavailable = new List<string>();
        private readonly List<string> _outfits = new List<string> { string.Empty };
        private readonly List<string> _colourFields = new List<string>();
        private readonly Random _random = new Random();
        private readonly HashSet<string> _shownFields = new HashSet<string>(StringComparer.Ordinal);
        private readonly Stack<(CharacterRecipe Recipe, string Outfit)> _history = new Stack<(CharacterRecipe, string)>();
        private CharacterLook _look;
        private bool _stepping, _notifyOwed;
        private CharacterRecipe _recipe;
        private string _outfit;
        private string _name;
        private bool _axisHeld;
        private bool _awaitRelease = true;
        private bool _upperCase;
        private const string LettersAndDigits = "abcdefghijklmnopqrstuvwxyz0123456789";
        public const int KeyboardColumns = 10;
        public const int KeyboardKeyCount = 40;

        public CharacterCreatorModel(CharacterBuilderDef builder, CharacterWardrobeDef wardrobe,
            IPlayerAppearance appearance = null, ITraitService traits = null)
        {
            _builder = builder;
            _wardrobe = wardrobe;
            _appearance = appearance ?? GameServices.Appearance;
            _openingRecipe = _appearance.Committed.Clone();
            _openingOutfit = OutfitLocker.WornOutfitId();
            _openingName = PlayerName.Of(GameServices.Save?.Current);
            _recipe = _openingRecipe.Clone();
            _outfit = _openingOutfit;
            _name = _openingName;
            _traits = traits ?? GameServices.Traits;
            var offered = new List<string>();
            IReadOnlyList<TraitDef> catalog = _traits?.All;
            if (catalog != null)
                foreach (TraitDef def in catalog)
                    if (def != null && !string.IsNullOrEmpty(def.Id) && !offered.Contains(def.Id))
                    { offered.Add(def.Id); _traitDefs.Add(def); }
            // A character from before traits holds none; the picker simply starts empty.
            TraitPicks = new TraitPickModel(offered, GameServices.TraitPicksPerCharacter, _traits?.PlayerTraitIds);
            if (builder != null && builder.Builds != null)
                foreach (CharacterBuildDef build in builder.Builds)
                {
                    if (build == null) continue;
                    var recipe = new CharacterRecipe { BuildId = build.Id };
                    if (CharacterBuilder.TryBuild(builder, recipe, CharacterAudience.Player, out _, out string why))
                        _bodies.Add(build.Id);
                    else _unavailable.Add(why);
                }
            ReadColourFields();
            if (wardrobe != null && wardrobe.Outfits != null)
                foreach (CharacterOutfitDef outfit in wardrobe.Outfits)
                    if (outfit != null && !string.IsNullOrEmpty(outfit.Id) && !_outfits.Contains(outfit.Id))
                        _outfits.Add(outfit.Id);
            // A previously worn id remains the starting choice even if its content is unavailable.
            if (!_outfits.Contains(_outfit)) _outfits.Add(_outfit);
            if (_bodies.Count == 0) Refusal = _unavailable.Count > 0
                ? string.Join("\n", _unavailable) : CharacterCreatorStrings.NoBodies;
        }

        public event Action Changed;
        public IReadOnlyList<string> Bodies => _bodies.AsReadOnly();
        public IReadOnlyList<string> UnavailableBodies => _unavailable.AsReadOnly();
        public IReadOnlyList<string> ColourFields => _colourFields.AsReadOnly();
        public IReadOnlyList<string> Outfits => _outfits.AsReadOnly();
        public CharacterRecipe Recipe => _recipe.Clone();
        public string OutfitId => _outfit;
        public string Name => _name;
        public string Refusal { get; private set; }
        public bool IsOpen { get; private set; } = true;
        public bool NameEditing { get; private set; }
        /// <summary>Back was pressed with choices not kept: the next Back leaves, anything else stays.</summary>
        public bool LeaveAsked { get; private set; }
        /// <summary>True when leaving now would lose something the player chose.</summary>
        public bool HasChanges => !SameLook(_recipe, _openingRecipe) || _outfit != _openingOutfit
            || _name != _openingName || TraitPicks.IsChanged;
        /// <summary>A roll is offered only beside the body, colours and outfit, so a stray key elsewhere never takes one.</summary>
        public bool CanRandomize => OnAppearance && _bodies.Count > 0;
        public bool CanUndo => OnAppearance && _history.Count > 0;
        private bool OnAppearance => IsOpen && !NameEditing && FocusRow <= OutfitRow;
        public int FocusRow { get; private set; }
        public int KeyboardIndex { get; private set; }
        public int OutfitRow => _colourFields.Count + 1;
        public int NameRow => OutfitRow + 1;
        /// <summary>The first trait row; one row per offered trait follows, in catalog order.</summary>
        public int TraitRow => NameRow + 1;
        public int TraitRowCount => _traitDefs.Count;
        public int ResetRow => TraitRow + TraitRowCount;
        public int CancelRow => ResetRow + 1;
        public int ConfirmRow => CancelRow + 1;
        public int RowCount => ConfirmRow + 1;
        public TraitPickModel TraitPicks { get; }
        public bool IsTraitRow(int row) => row >= TraitRow && row < ResetRow;
        public TraitDef TraitAt(int row) => IsTraitRow(row) ? _traitDefs[row - TraitRow] : null;
        public string TraitDescription(int row) => TraitAt(row)?.Description ?? string.Empty;
        public bool IsTraitPicked(int row) => IsTraitRow(row) && TraitPicks.IsPicked(_traitDefs[row - TraitRow].Id);
        public int ColourSlotCount => CharacterBuilder.TryBuild(_builder, _recipe,
            CharacterAudience.Player, out CharacterLook look, out _) ? look.Colours.Length : 0;

        /// <summary>False for a colour the chosen body has nothing painted in: its row would do nothing.</summary>
        public bool IsRowOffered(int row) => row <= 0 || row >= OutfitRow || _shownFields.Contains(_colourFields[row - 1]);

        public bool PreviewRecipe(CharacterRecipe candidate)
        {
            if (!IsOpen) return false;
            if (!_appearance.Preview(candidate, out string refusal)) return Refuse(refusal);
            _recipe = candidate.Clone();
            ReadColourFields();
            FocusRow = Math.Min(FocusRow, ConfirmRow);
            if (!IsRowOffered(FocusRow)) FocusRow = 0;
            Refusal = null;
            Notify();
            return true;
        }

        /// <summary>Another body, in the colours already chosen. What was never chosen is the new body's own.</summary>
        public bool SelectBody(string id) => Step(() =>
        {
            var candidate = new CharacterRecipe { BuildId = id };
            foreach (string field in _colourFields)
            {
                string chosen = _recipe.Get(field);
                if (string.IsNullOrEmpty(chosen)) continue;
                CharacterRecipe trial = candidate.Clone();
                trial.Set(field, chosen);
                if (Builds(trial)) candidate = trial;
            }
            return PreviewRecipe(candidate);
        });

        /// <summary>Roll only offered data; the name and the save stay untouched. With <paramref name="keepBody"/> the
        /// body stays and only its colours and outfit are rolled.</summary>
        public bool Randomize(Random random = null, bool keepBody = false)
        {
            if (!IsOpen || _bodies.Count == 0) return false;
            return Step(() => Roll(random ?? _random, keepBody));
        }

        private bool Roll(Random random, bool keepBody)
        {
            var candidate = new CharacterRecipe { BuildId = keepBody ? BodyId : _bodies[random.Next(_bodies.Count)] };
            if (!CharacterBuilder.TryBuild(_builder, candidate, CharacterAudience.Player, out CharacterLook own, out string refused))
                return Refuse(refused);
            var shown = new HashSet<string>(StringComparer.Ordinal);
            ReadShownFields(own, shown);
            foreach (string field in _colourFields)
            {
                // A colour this body does not show is not rolled: nobody has seen it, so no later body should wear it.
                if (!shown.Contains(field)) continue;
                List<string> pool = RollPool(candidate, own, shown, field, random);
                if (pool.Count > 0) candidate.Set(field, pool[random.Next(pool.Count)]);
            }
            if (!CharacterBuilder.TryBuild(_builder, candidate, CharacterAudience.Player, out _, out string why)) return Refuse(why);
            if (!PreviewRecipe(candidate)) return false;
            var starters = new List<string>();
            if (_wardrobe != null && _wardrobe.Outfits != null)
                foreach (CharacterOutfitDef outfit in _wardrobe.Outfits)
                    if (outfit != null && !string.IsNullOrEmpty(outfit.Id)) starters.Add(outfit.Id);
            return starters.Count == 0 || SelectOutfit(starters[random.Next(starters.Count)]);
        }

        // The values a roll may pick for one field: hair greys by age, and nothing vanishes into what it is seen against.
        private List<string> RollPool(CharacterRecipe candidate, CharacterLook own, HashSet<string> shown, string field, Random random)
        {
            List<string> pool = OptionsOn(candidate, field);
            if (field == CharacterCreatorColours.Hair)
            {
                int age = _builder.Contract.FieldIndex(CharacterCreatorColours.Age);
                bool grey = random.NextDouble() < CharacterCreatorColours.GreyingChance(age >= 0 ? own.Values[age] : null);
                List<string> rolled = pool.FindAll(value => CharacterCreatorColours.IsGreying(value) == grey);
                if (rolled.Count > 0) pool = rolled;
            }
            string behind = CharacterCreatorColours.SeenAgainst(field);
            if (behind == null || !shown.Contains(behind)) return pool;
            CharacterRamp back = _builder.Ramps.Ramp(behind, candidate.Get(behind));
            List<string> clear = pool.FindAll(value => CharacterCreatorColours.Contrast(
                _builder.Ramps.Ramp(field, value), back) >= GameServices.CreatorMinColourContrast);
            return clear.Count > 0 ? clear : pool;
        }

        public IReadOnlyList<string> ColourOptions(string field) => OptionsOn(_recipe, field);

        /// <summary>The colour now showing in <paramref name="field"/>: the one chosen, or the body's own.</summary>
        public string ColourValue(string field)
        {
            int index = _look != null ? _builder.Contract.FieldIndex(field) : -1;
            return index >= 0 ? _look.Values[index] : _recipe.Get(field);
        }

        /// <summary>Where the row's current choice stands among its choices ("3 of 9"), counted from one.</summary>
        public bool TryPosition(int row, out int position, out int count)
        {
            position = count = 0;
            IReadOnlyList<string> options = row == 0 ? Bodies : row > 0 && row < OutfitRow ? ColourOptions(_colourFields[row - 1])
                : row == OutfitRow ? Outfits : null;
            if (options == null) return false;
            string current = row == 0 ? BodyId : row == OutfitRow ? _outfit : ColourValue(_colourFields[row - 1]);
            count = options.Count;
            for (int i = 0; i < count; i++) if (options[i] == current) position = i + 1;
            return position > 0;
        }

        private List<string> OptionsOn(CharacterRecipe recipe, string field)
        {
            var options = new List<string>();
            CharacterField spec = _builder != null && _builder.Contract != null
                ? _builder.Contract.Field(field) : null;
            if (spec == null || spec.Kind != CharacterFieldKind.Colour || spec.Options == null) return options;
            foreach (string value in spec.Options)
            {
                CharacterRecipe trial = recipe.Clone();
                trial.Set(field, value);
                if (Builds(trial)) options.Add(value);
            }
            return options;
        }

        public bool SelectColour(string field, string value)
        {
            if (!_colourFields.Contains(field)) return Refuse(CharacterCreatorStrings.UnknownColour);
            CharacterRecipe candidate = _recipe.Clone();
            candidate.Set(field, value);
            return Step(() => PreviewRecipe(candidate));
        }

        /// <summary>One step back through the body, colour, outfit, random and reset choices. A roll is one step. The
        /// name and the traits are not steps: a name can be typed again and a trait unpicked.</summary>
        public bool Undo()
        {
            if (!CanUndo) return false;
            (CharacterRecipe recipe, string outfit) = _history.Pop();
            return PreviewRecipe(recipe) && WearPreview(outfit);
        }

        public bool SelectOutfit(string id) => Step(() => WearPreview(id));

        private bool WearPreview(string id)
        {
            if (!IsOpen) return false;
            if (!_outfits.Contains(id ?? string.Empty)) return Refuse(CharacterCreatorStrings.UnknownOutfit);
            _outfit = id ?? string.Empty;
            EventBus.Publish(new OutfitPreviewRequested(_outfit));
            Refusal = null;
            Notify();
            return true;
        }

        public bool SetName(string candidate)
        {
            if (!IsOpen) return false;
            string why = PlayerName.Check(candidate);
            if (why != null) return Refuse(why);
            _name = candidate ?? string.Empty;
            Refusal = null;
            Notify();
            return true;
        }

        /// <summary>Pick or let go the trait with <paramref name="id"/>. Preview only: nothing is
        /// written until <see cref="Commit"/>.</summary>
        public bool ToggleTrait(string id)
        {
            if (!IsOpen) return false;
            if (!TraitPicks.Toggle(id, out string refusal)) return Refuse(refusal);
            Refusal = null;
            Notify();
            return true;
        }

        public bool Commit()
        {
            if (!IsOpen || _bodies.Count == 0) return false;
            string why = PlayerName.Check(_name);
            if (why != null) return Refuse(why);
            why = TraitPicks.Why;
            if (why != null) return Refuse(why);
            ISaveService save = GameServices.Save;
            if (save?.Current == null) return Refuse(CharacterCreatorStrings.NoSave);
            // Name validation precedes every mutation. Appearance is the only remaining refusal.
            using (save.DeferWrites())
            {
                if (!_appearance.Commit(_recipe, out why)) return Refuse(why);
                OutfitLocker.Wear(_outfit);
                PlayerName.Set(_name, out _);
                // Unchanged picks (a character from before traits keeping none) write nothing.
                TraitPicks.WriteTo(_traits, out _);
            }
            IsOpen = false;
            NameEditing = false;
            Refusal = null;
            Notify();
            return true;
        }

        public void Reset()
        {
            if (!IsOpen) return;
            if (!Step(() => PreviewRecipe(_openingRecipe) && WearPreview(_openingOutfit))) return;
            _name = _openingName;
            TraitPicks.Reset();
            NameEditing = false;
            Notify();
        }

        public void Cancel()
        {
            if (!IsOpen) return;
            _appearance.CancelPreview();
            EventBus.Publish(new OutfitPreviewRequested(_openingOutfit));
            _recipe = _openingRecipe.Clone();
            _outfit = _openingOutfit;
            _name = _openingName;
            ReadColourFields();
            IsOpen = false;
            NameEditing = false;
            Refusal = null;
            Notify();
        }

        public void Focus(int row)
        {
            if (!IsRowOffered(row)) return;
            if (!IsOpen || NameEditing || row < 0 || row >= RowCount || FocusRow == row) return;
            FocusRow = row;
            Notify();
        }

        public void Adjust(int direction)
        {
            if (!IsOpen || NameEditing) return;
            if (FocusRow == 0)
            {
                if (_bodies.Count > 0) SelectBody(_bodies[Wrap(_bodies.IndexOf(BodyId) + direction, _bodies.Count)]);
            }
            else if (FocusRow < OutfitRow)
            {
                string field = _colourFields[FocusRow - 1];
                IReadOnlyList<string> options = ColourOptions(field);
                if (options.Count == 0) return;
                string current = ColourValue(field);
                int index = 0;
                for (int i = 0; i < options.Count; i++) if (options[i] == current) index = i;
                SelectColour(field, options[Wrap(index + direction, options.Count)]);
            }
            else if (FocusRow == OutfitRow)
                SelectOutfit(_outfits[Wrap(_outfits.IndexOf(_outfit) + direction, _outfits.Count)]);
        }

        public void Activate()
        {
            if (!IsOpen) return;
            if (NameEditing) { PressKey(KeyboardIndex); return; }
            if (FocusRow <= OutfitRow) Adjust(1);
            else if (FocusRow == NameRow) { NameEditing = true; Notify(); }
            else if (IsTraitRow(FocusRow)) ToggleTrait(TraitAt(FocusRow).Id);
            else if (FocusRow == ResetRow) Reset();
            else if (FocusRow == CancelRow) Cancel();
            else if (FocusRow == ConfirmRow) Commit();
        }

        public void Back()
        {
            if (NameEditing) { NameEditing = false; Notify(); }
            else if (!IsOpen || LeaveAsked || !HasChanges) Cancel();
            else { Refusal = null; LeaveAsked = true; Changed?.Invoke(); }
        }

        public void Type(char character)
        {
            if (char.IsControl(character)) return;
            if (!NameEditing)
            {
                // On the name row the first letter typed starts the name; no other row takes letters.
                if (!IsOpen || FocusRow != NameRow || char.IsWhiteSpace(character)) return;
                NameEditing = true;
            }
            SetName(_name + character);
        }

        public void Backspace()
        {
            if (!NameEditing || _name.Length == 0) return;
            int remove = _name.Length > 1 && char.IsLowSurrogate(_name[_name.Length - 1])
                && char.IsHighSurrogate(_name[_name.Length - 2]) ? 2 : 1;
            SetName(_name.Substring(0, _name.Length - remove));
        }

        public string KeyLabel(int key) => key < LettersAndDigits.Length
            ? (_upperCase ? char.ToUpperInvariant(LettersAndDigits[key]) : LettersAndDigits[key]).ToString()
            : CharacterCreatorStrings.KeyActions[key - LettersAndDigits.Length];

        public void PressKey(int key)
        {
            if (!IsOpen || !NameEditing || key < 0 || key >= KeyboardKeyCount) return;
            KeyboardIndex = key;
            if (key < LettersAndDigits.Length) Type(KeyLabel(key)[0]);
            else if (key == LettersAndDigits.Length) Type(' ');
            else if (key == LettersAndDigits.Length + 1) Backspace();
            else if (key == LettersAndDigits.Length + 2) { _upperCase = !_upperCase; Notify(); }
            else { NameEditing = false; Notify(); }
        }

        public void Input(float x, float y, bool confirm, bool cancel)
        {
            bool pushed = Math.Abs(x) >= WardrobePickerModel.AxisThreshold || Math.Abs(y) >= WardrobePickerModel.AxisThreshold;
            if (_awaitRelease)
            {
                if (!pushed && !confirm && !cancel) _awaitRelease = false;
                return;
            }
            if (cancel) { Back(); return; }
            if (confirm) { if (LeaveAsked) Notify(); else Activate(); return; }
            if (!pushed) { _axisHeld = false; return; }
            if (_axisHeld) return;
            _axisHeld = true;
            if (NameEditing)
            {
                int step = Math.Abs(y) > Math.Abs(x) ? (y > 0 ? -KeyboardColumns : KeyboardColumns) : (x > 0 ? 1 : -1);
                KeyboardIndex = Wrap(KeyboardIndex + step, KeyboardKeyCount);
                Notify();
            }
            else if (Math.Abs(y) > Math.Abs(x)) Focus(NextRow(y > 0 ? -1 : 1));
            else Adjust(x > 0 ? 1 : -1);
        }

        private int NextRow(int direction)
        {
            int row = FocusRow;
            do row = Wrap(row + direction, RowCount); while (!IsRowOffered(row));
            return row;
        }

        public string RowLabel(int row)
        {
            if (row == 0)
            {
                CharacterBuildDef build = _builder != null ? _builder.Build(BodyId) : null;
                return CharacterCreatorStrings.Body + (build != null ? build.PlayerDisplayName : "");
            }
            if (row < OutfitRow)
            {
                string field = _colourFields[row - 1];
                return field + ": " + ColourValue(field);
            }
            if (row == OutfitRow)
            {
                CharacterOutfitDef outfit = _wardrobe != null ? _wardrobe.Outfit(_outfit) : null;
                return CharacterCreatorStrings.Outfit + (outfit != null ? outfit.Label
                    : string.IsNullOrEmpty(_outfit) ? CharacterCreatorStrings.AsBaked : _outfit);
            }
            if (row == NameRow) return CharacterCreatorStrings.Name + (string.IsNullOrWhiteSpace(_name) ? CharacterCreatorStrings.Optional : _name);
            if (IsTraitRow(row)) return TraitName(_traitDefs[row - TraitRow]);
            if (row == ResetRow) return CharacterCreatorStrings.Reset;
            if (row == CancelRow) return CharacterCreatorStrings.Cancel;
            string owed = TraitPicks.Why;
            return owed == null ? CharacterCreatorStrings.Confirm : CharacterCreatorStrings.Confirm + " (" + owed + ")";
        }

        /// <summary>The picked traits by name, for the ready page.</summary>
        public string TraitSummary()
        {
            if (TraitPicks.Picked.Count == 0) return CharacterCreatorStrings.Traits + CharacterCreatorStrings.NoTraits;
            var names = new string[TraitPicks.Picked.Count];
            for (int i = 0; i < names.Length; i++)
            {
                string id = TraitPicks.Picked[i];
                TraitDef def = null;
                foreach (TraitDef candidate in _traitDefs) if (candidate.Id == id) { def = candidate; break; }
                names[i] = def != null ? TraitName(def) : id;
            }
            return CharacterCreatorStrings.Traits + string.Join(", ", names);
        }

        private static string TraitName(TraitDef def) => string.IsNullOrWhiteSpace(def.DisplayName) ? def.Id : def.DisplayName;

        private bool Refuse(string reason) { Refusal = reason; Notify(); return false; }

        private void Notify()
        {
            LeaveAsked = false;
            if (_stepping) { _notifyOwed = true; return; }
            Changed?.Invoke();
        }

        // One choice as the player makes it, however many parts it has: one step to undo, one redraw.
        private bool Step(Func<bool> change)
        {
            if (_stepping) return change();
            CharacterRecipe recipe = _recipe.Clone();
            string outfit = _outfit;
            bool done;
            _stepping = true;
            try { done = change(); }
            finally { _stepping = false; }
            // Naming the colour already showing changes nothing, so there is nothing to undo.
            if (!SameLook(_recipe, recipe) || _outfit != outfit) _history.Push((recipe, outfit));
            if (_notifyOwed) { _notifyOwed = false; Notify(); }
            return done;
        }

        private string BodyId => string.IsNullOrEmpty(_recipe.BuildId) && _builder != null
            ? _builder.PlayerDefaultBuildId : _recipe.BuildId;

        private bool Builds(CharacterRecipe recipe) =>
            CharacterBuilder.TryBuild(_builder, recipe, CharacterAudience.Player, out _, out _);

        // The same person on screen, whether a colour was chosen or is the body's own.
        private bool SameLook(CharacterRecipe a, CharacterRecipe b)
        {
            if (a.SameAs(b)) return true;
            if (!CharacterBuilder.TryBuild(_builder, a, CharacterAudience.Player, out CharacterLook one, out _)
                || !CharacterBuilder.TryBuild(_builder, b, CharacterAudience.Player, out CharacterLook other, out _)
                || one.Build != other.Build) return false;
            for (int i = 0; i < one.Values.Length; i++) if (one.Values[i] != other.Values[i]) return false;
            return true;
        }

        private static int Wrap(int value, int count) => (value % count + count) % count;

        private void ReadColourFields()
        {
            _colourFields.Clear();
            if (_builder == null || _builder.Contract == null) return;
            foreach (CharacterField field in _builder.Contract.Fields)
                if (field != null && field.Kind == CharacterFieldKind.Colour)
                    _colourFields.Add(field.Name);
            CharacterBuilder.TryBuild(_builder, _recipe, CharacterAudience.Player, out _look, out _);
            _shownFields.Clear();
            // With no body to read, every row stays: a refusal is shown there, not hidden.
            if (_look == null) _shownFields.UnionWith(_colourFields);
            else ReadShownFields(_look, _shownFields);
        }

        // The colour fields the body's own materials are painted from, by the contract's paint rules.
        private void ReadShownFields(CharacterLook look, HashSet<string> shown)
        {
            if (look.Skin.Materials == null) return;
            foreach (CharacterSkinDef.Material material in look.Skin.Materials)
            {
                CharacterPaintRule rule = _builder.Contract.Rule(material.Name);
                if (rule == null) continue;
                if (rule.Source == CharacterPaintSource.Axis) shown.Add(rule.Field);
                else if (rule.Source == CharacterPaintSource.Table && rule.TableFields != null) shown.UnionWith(rule.TableFields);
            }
        }
    }

    // Player-facing copy stays together, following WardrobeStrings.
    internal static class CharacterCreatorStrings
    {
        public const string Title = "Make yourself at home";
        public const string Body = "Body: ";
        public const string Outfit = "Starter outfit: ";
        public const string Name = "Name: ";
        public const string Optional = "optional";
        public const string AsBaked = "What I came in";
        public const string Reset = "Reset to opening choices";
        public const string Cancel = "Leave my choices as they were";
        public const string Confirm = "Keep these choices";
        public const string Hint = KeyNames.ArrowsEither + KeyNames.Says + "choose and change" + KeyNames.Gap + KeyNames.ConfirmEither + KeyNames.Says + "select" + KeyNames.Gap + KeyNames.BackEither + KeyNames.Says + "back";
        public const string NameHint = "Type a name, or choose keys" + KeyNames.Gap + KeyNames.Confirm + "/" + KeyNames.PadStart + KeyNames.Says + "finish" + KeyNames.Gap + KeyNames.BackEither + KeyNames.Says + "back";
        public const string NoBodies = "The builder has no available player body.";
        public const string UnknownColour = "That colour field is not offered by this body.";
        public const string UnknownOutfit = "That starter outfit is not in the wardrobe.";
        public const string NoSave = "No game is loaded, so there is nowhere to keep these choices.";
        public static readonly string[] KeyActions = { "Space", "Delete", "A/a", "Done" };
        public const string Traits = "Traits: ";
        public const string NoTraits = "none yet";
        public const string Greying = ", greying";
        public const string MostlyGrey = ", mostly grey";
        public static string Position(int position, int count) => $"{position} of {count}";
        public const string UnknownTrait = "That trait is not on offer.";
        public const string NoTraitService = "Traits are unavailable, so there is nowhere to keep them.";
        public static string TraitsOwed(int remaining, int required) => remaining == required
            ? $"Pick {required} {Plural(required)} to continue."
            : $"Pick {remaining} more {Plural(remaining)} to continue.";
        public static string TraitsFull(int required) =>
            $"You already have {required} {Plural(required)}. Unpick one to choose this one.";
        public static string TraitsPicked(int picked, int required) => $"{picked} of {required} picked.";
        private static string Plural(int count) => count == 1 ? "trait" : "traits";
    }
}
