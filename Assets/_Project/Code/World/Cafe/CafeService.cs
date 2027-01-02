using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>What a hand may hold at a cafe, or what lies at a place.</summary>
    public enum CafeThing { None, CleanBowl, FullBowl, EatenBowl, Coins, HalfBowl }

    public enum CafeGuest { Away, Waiting, Eating, Finished, Paying }

    /// <summary>What one reach of a hand does.</summary>
    public enum CafeDeed { None, TakeBowl, PutBowlBack, Fill, PourBack, Serve, TakeCoins, PutInTill, Clear, Wash, SetMeal, TakeMeal, Eat }

    /// <summary>
    /// <b>A morning's serving, as it stands now:</b> who waits, where every bowl is, what was paid. No body, no picture
    /// and no clock of its own in it. A deed is done whole or not at all, so a bowl is always in exactly one place.
    /// What the save keeps of it is in <see cref="CafeNotes"/>; nobody is the worse for slow service: a guest who leaves unserved just leaves.
    /// </summary>
    public sealed class CafeService
    {
        private struct Seat
        {
            public CafeGuest Guest;
            public CafeThing Bowl;
            public int Coins;
            public float Seconds;   // in the stage he is in, or since he left
            public bool ByPlayer, Paid;
        }

        private readonly CafeServing.Rules _rules;
        private readonly Seat[] _seats;

        public CafeService(CafeServing.Rules rules, int seats)
        {
            _rules = rules;
            _seats = new Seat[seats];
            CleanBowls = rules.Bowls;
            SoupLeft = rules.SoupBowls;
        }

        public int SeatCount => _seats.Length;
        public int CleanBowls { get; private set; }
        public int SoupLeft { get; private set; }
        public int Takings { get; private set; }
        public int ServedByPlayer { get; private set; }

        /// <summary>The breakfasts are about over, and whoever helped may sit down to a bowl too.</summary>
        public bool MealTime { get; set; }
        /// <summary>The player's own bowl on the counter, put there by the keeper.</summary>
        public bool MealOnCounter { get; private set; }
        public bool MealSet { get; private set; }
        public bool MealEaten { get; private set; }
        /// <summary>He has served somebody today, and the keeper has not yet set a bowl out for him.</summary>
        public bool MealDue => MealTime && ServedByPlayer > 0 && !MealSet && !MealEaten && SoupLeft > 0;

        public CafeGuest GuestAt(int seat) => _seats[seat].Guest;
        public CafeThing BowlAt(int seat) => _seats[seat].Bowl;
        /// <summary>The bowl before him as it looks now: it empties while he eats.</summary>
        public CafeThing BowlShownAt(int seat)
        {
            ref Seat s = ref _seats[seat];
            if (s.Guest != CafeGuest.Eating) return s.Bowl;
            float eaten = s.Seconds / _rules.EatSeconds;
            return eaten < _rules.HalfEatenAt01 ? CafeThing.FullBowl : eaten < _rules.EatenAt01 ? CafeThing.HalfBowl : CafeThing.EatenBowl;
        }

        public int CoinsAt(int seat) => _seats[seat].Coins;
        public float SecondsAt(int seat) => _seats[seat].Seconds;
        public bool PlayerServed(int seat) => _seats[seat].ByPlayer;

        /// <summary>The bowls lying somewhere; the rest are in hands.</summary>
        public int BowlsLaid
        {
            get
            {
                int n = CleanBowls + (MealOnCounter ? 1 : 0);
                foreach (Seat s in _seats) if (s.Bowl != CafeThing.None) n++;
                return n;
            }
        }

        public void Sit(int seat)
        {
            ref Seat s = ref _seats[seat];
            if (s.Guest != CafeGuest.Away) return;
            s.Guest = CafeGuest.Waiting;
            s.Seconds = 0f;
            s.ByPlayer = s.Paid = false;
        }

        /// <summary>Someone who has sat here since before anybody looked: he was served, and has eaten.</summary>
        public void SitServed(int seat)
        {
            Sit(seat);
            ref Seat s = ref _seats[seat];
            if (s.Bowl == CafeThing.None && CleanBowls > 0) { CleanBowls--; s.Bowl = CafeThing.EatenBowl; }
            else if (s.Bowl == CafeThing.None) return;
            Finish(ref s);
        }

        public void Rise(int seat)
        {
            ref Seat s = ref _seats[seat];
            if (s.Guest == CafeGuest.Away) return;
            if (s.Guest == CafeGuest.Eating || s.Guest == CafeGuest.Paying) Finish(ref s);
            s.Guest = CafeGuest.Away;
            s.Seconds = 0f;
        }

        private void Finish(ref Seat s)
        {
            s.Guest = CafeGuest.Finished;
            s.Bowl = CafeThing.EatenBowl;
            LayCoins(ref s);
            s.Seconds = 0f;
        }

        private void LayCoins(ref Seat s)
        {
            if (s.Paid) return;
            s.Paid = true;
            s.Coins += _rules.ChowderPrice;
        }

        /// <summary>He goes soon: whoever is still eating lays his spoon down in time to pay.</summary>
        public void LeavesIn(int seat, float seconds)
        {
            ref Seat s = ref _seats[seat];
            if (s.Guest == CafeGuest.Eating && seconds <= _rules.PayBeforeLeavingSeconds)
                s.Seconds = Mathf.Max(s.Seconds, _rules.EatSeconds - _rules.SpoonDown.Seconds);
        }

        public void Step(float seconds)
        {
            for (int i = 0; i < _seats.Length; i++)
            {
                ref Seat s = ref _seats[i];
                s.Seconds += seconds;
                if (s.Guest == CafeGuest.Eating && s.Seconds >= _rules.EatSeconds)
                {
                    s.Guest = CafeGuest.Paying;
                    s.Bowl = CafeThing.EatenBowl;
                    s.Seconds = 0f;
                }
                if (s.Guest != CafeGuest.Paying) continue;
                if (s.Seconds >= _rules.Pay.ContactSeconds) LayCoins(ref s);
                if (s.Seconds >= _rules.Pay.Seconds) Finish(ref s);
            }
        }

        /// <summary>Whether the deed can be done now by hands that hold <paramref name="held"/>.</summary>
        public bool Can(CafeDeed deed, CafeThing held, int seat = -1)
        {
            switch (deed)
            {
                case CafeDeed.TakeBowl: return held == CafeThing.None && CleanBowls > 0;
                case CafeDeed.PutBowlBack: return held == CafeThing.CleanBowl;
                case CafeDeed.Fill: return held == CafeThing.CleanBowl && SoupLeft > 0;
                case CafeDeed.PourBack: return held == CafeThing.FullBowl;
                case CafeDeed.Serve: return held == CafeThing.FullBowl && _seats[seat].Guest == CafeGuest.Waiting && _seats[seat].Bowl == CafeThing.None;
                case CafeDeed.TakeCoins: return held == CafeThing.None && _seats[seat].Coins > 0;
                case CafeDeed.PutInTill: return held == CafeThing.Coins;
                case CafeDeed.Clear: return held == CafeThing.None && _seats[seat].Bowl == CafeThing.EatenBowl && _seats[seat].Coins == 0
                                                && _seats[seat].Guest != CafeGuest.Eating && _seats[seat].Guest != CafeGuest.Paying;
                case CafeDeed.Wash: return held == CafeThing.EatenBowl;
                case CafeDeed.SetMeal: return held == CafeThing.FullBowl && MealTime && ServedByPlayer > 0 && !MealSet && !MealEaten;
                case CafeDeed.TakeMeal: return held == CafeThing.None && MealOnCounter;
                case CafeDeed.Eat: return held == CafeThing.FullBowl && MealTime && ServedByPlayer > 0 && !MealEaten;
                default: return false;
            }
        }

        /// <summary>Do it. <paramref name="held"/> and <paramref name="coins"/> are what the hands hold, before and after.</summary>
        public bool Do(CafeDeed deed, ref CafeThing held, ref int coins, int seat = -1, bool byPlayer = false)
        {
            if (!Can(deed, held, seat)) return false;
            switch (deed)
            {
                case CafeDeed.TakeBowl: CleanBowls--; held = CafeThing.CleanBowl; break;
                case CafeDeed.PutBowlBack: CleanBowls++; held = CafeThing.None; break;
                case CafeDeed.Fill: SoupLeft--; held = CafeThing.FullBowl; break;
                case CafeDeed.PourBack: SoupLeft++; held = CafeThing.CleanBowl; break;
                case CafeDeed.Serve:
                    _seats[seat].Bowl = held;
                    _seats[seat].Guest = CafeGuest.Eating;
                    _seats[seat].Seconds = 0f;
                    _seats[seat].ByPlayer = byPlayer;
                    if (byPlayer) ServedByPlayer++;
                    held = CafeThing.None;
                    break;
                case CafeDeed.TakeCoins: coins = _seats[seat].Coins; _seats[seat].Coins = 0; held = CafeThing.Coins; break;
                case CafeDeed.PutInTill: Takings += coins; coins = 0; held = CafeThing.None; break;
                case CafeDeed.Clear: _seats[seat].Bowl = CafeThing.None; held = CafeThing.EatenBowl; break;
                case CafeDeed.Wash: CleanBowls++; held = CafeThing.None; break;
                case CafeDeed.SetMeal: MealSet = MealOnCounter = true; held = CafeThing.None; break;
                case CafeDeed.TakeMeal: MealOnCounter = false; held = CafeThing.FullBowl; break;
                case CafeDeed.Eat: MealEaten = true; break;   // the bowl empties in his hands (CafeServing)
            }
            return true;
        }

        /// <summary>The same day goes on: so much was left in the pot, and he has had his meal or not.</summary>
        internal void GoOn(int soupLeft, bool mealEaten)
        {
            SoupLeft = Mathf.Clamp(soupLeft, 0, _rules.SoupBowls);
            MealEaten = mealEaten;
        }

        /// <summary>Something carried off out of the room comes home while nobody looks.</summary>
        public void BringHome(CafeThing thing, int coins)
        {
            if (thing == CafeThing.Coins) Takings += coins;
            else if (thing != CafeThing.None) CleanBowls = Math.Min(_rules.Bowls, CleanBowls + 1);
        }
    }

    /// <summary>
    /// <b>What the save keeps of a cafe:</b> the till, the soup of the day, how far he is in learning to serve, and the
    /// day of his last meal there. Where the guests and the bowls are is not kept: after a load they are as on any visit.
    /// </summary>
    public sealed class CafeNotes
    {
        private readonly string _cafe;
        private int _takings, _soup, _lessonUnsaved;
        private bool _ate;

        public CafeNotes(string cafeId) { _cafe = cafeId; }

        private static SaveData Save => GameServices.Save?.Current;

        /// <summary>0 nothing yet, 1 he was shown the serving, 2 he has served somebody.</summary>
        public int Lesson => Save == null ? _lessonUnsaved : (int)SaveNumbers.Get(Save, SaveNumberKeys.CafeLesson(_cafe), 0d);

        public void Reached(int lesson)
        {
            if (Save == null) _lessonUnsaved = Math.Max(_lessonUnsaved, lesson);
            else if (lesson > Lesson) SaveNumbers.Set(Save, SaveNumberKeys.CafeLesson(_cafe), lesson);
        }

        /// <summary>A service just begun takes up the day where the save has it.</summary>
        public void TakeUp(CafeService service, int day)
        {
            SaveData save = Save;
            bool today = SaveNumbers.Get(save, SaveNumberKeys.CafeSoupDay(_cafe), -1d) == day;
            service.GoOn(today ? (int)SaveNumbers.Get(save, SaveNumberKeys.CafeSoup(_cafe), service.SoupLeft) : service.SoupLeft,
                         SaveNumbers.Get(save, SaveNumberKeys.CafeMealDay(_cafe), -1d) == day);
            _takings = service.Takings;
            _soup = service.SoupLeft;
            _ate = service.MealEaten;
        }

        /// <summary>Write what has changed since the last look.</summary>
        public void Keep(CafeService service, int day)
        {
            SaveData save = Save;
            if (service.Takings != _takings)
            {
                string jar = SaveNumberKeys.CafeJar(_cafe);
                SaveNumbers.Set(save, jar, SaveNumbers.Get(save, jar, 0d) + service.Takings - _takings);
                _takings = service.Takings;
            }
            if (service.SoupLeft != _soup)
            {
                _soup = service.SoupLeft;
                SaveNumbers.Set(save, SaveNumberKeys.CafeSoup(_cafe), _soup);
                SaveNumbers.Set(save, SaveNumberKeys.CafeSoupDay(_cafe), day);
            }
            if (service.MealEaten == _ate) return;
            _ate = service.MealEaten;
            if (_ate) SaveNumbers.Set(save, SaveNumberKeys.CafeMealDay(_cafe), day);
        }
    }
}
