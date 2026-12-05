using System;
using System.Collections.Generic;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>What a licence holder's arrangement adds to his conversation</b> (<see cref="UnderLicenceArrangementDef"/>;
    /// owner ruling 2026-12-04, the old St Peters fisher's lobster): once the arrangement's boat is mended, a
    /// row to take his pots, once; after that, while the arrangement stands, a row to hand him his catch.
    /// <see cref="WorldInteractor"/> asks this as a conversation opens, beside the supply runs, and the rows
    /// answer when they are picked (<see cref="DialogueOption.ReplyAtPick"/>), against the save and the hands
    /// as they stand then.
    ///
    /// <para><b>Nothing here before the boat is mended</b>: every conversation is untouched until then. The
    /// pots go into the save through Core (<see cref="UnderLicence.GivePots"/>); the catch goes to the Economy
    /// module by <see cref="UnderLicenceHandOverRequested"/>, which answers with the figures on the same
    /// publish (rule 4: World never names the economy). The words are the arrangement's authored lines.</para>
    /// </summary>
    public static class UnderLicenceTalk
    {
        /// <summary>
        /// <paramref name="rows"/> (a picker list, close row last, or null) with <paramref name="npcId"/>'s
        /// arrangement rows added before the close row. <paramref name="carried"/> reads the container in the
        /// acting player's hands at the moment the hand-over row is picked; <paramref name="host"/> says this
        /// machine resolves the one-time pots for the household.
        /// </summary>
        public static List<DialogueOption> WithRows(string npcId, List<DialogueOption> rows, ISaveService save,
                                                    Func<IHold> carried, Func<bool> host)
            => WithRows(npcId, rows, save, carried, host, UnderLicence.All());

        /// <summary><see cref="WithRows(string,List{DialogueOption},ISaveService,Func{IHold},Func{bool})"/>
        /// over explicit arrangements (tests).</summary>
        public static List<DialogueOption> WithRows(string npcId, List<DialogueOption> rows, ISaveService save,
                                                    Func<IHold> carried, Func<bool> host,
                                                    IReadOnlyList<UnderLicenceArrangementDef> arrangements)
        {
            SaveData data = save?.Current;
            if (string.IsNullOrEmpty(npcId) || data == null || arrangements == null) return rows;
            for (int i = 0; i < arrangements.Count; i++)
            {
                UnderLicenceArrangementDef def = arrangements[i];
                if (def == null || def.HolderNpcId != npcId) continue;
                if (UnderLicence.PotsDue(def, data))
                    rows = Insert(rows, PotsRow(def, save, host));
                else if (UnderLicence.Stands(def, data))
                    rows = Insert(rows, HandOverRow(def, carried));
            }
            return rows;
        }

        private static DialogueOption PotsRow(UnderLicenceArrangementDef def, ISaveService save, Func<bool> host)
            => new DialogueOption
            {
                Id = def.PotsOptionId,
                Label = def.PotsRowLabel,
                ReplyLines = Array.Empty<string>(),
                NothingToSellLines = Array.Empty<string>(),
                ReplyAtPick = () => TakePots(def, save, host == null || host()),
            };

        /// <summary>Pick the pots row: he hands the pots over (once) and says so. Already given, or not the
        /// host: nothing changes and nothing is said.</summary>
        public static string[] TakePots(UnderLicenceArrangementDef def, ISaveService save, bool host)
            => UnderLicence.GivePots(def, save, host) > 0 ? def.PotsGivenLines : null;

        private static DialogueOption HandOverRow(UnderLicenceArrangementDef def, Func<IHold> carried)
            => new DialogueOption
            {
                Id = def.HandOverOptionId,
                Label = def.HandOverRowLabel,
                ReplyLines = Array.Empty<string>(),
                NothingToSellLines = Array.Empty<string>(),
                ReplyAtPick = () => HandOver(def, carried != null ? carried() : null),
            };

        /// <summary>
        /// Pick the hand-over row: ask the economy to take his catch from <paramref name="carried"/> and return
        /// his words, with {payout} and {units} filled in, or his nothing-to-hand lines when none of it was his.
        /// </summary>
        public static string[] HandOver(UnderLicenceArrangementDef def, IHold carried)
        {
            if (def == null) return null;
            UnderLicenceHandOverReported report = default;
            bool answered = false;
            Action<UnderLicenceHandOverReported> onReported = r =>
            {
                if (r.ArrangementId != def.Id) return;
                report = r;
                answered = true;
            };
            EventBus.Subscribe(onReported);
            try { EventBus.Publish(new UnderLicenceHandOverRequested(def.Id, carried)); }
            finally { EventBus.Unsubscribe(onReported); }

            if (!answered || report.Units <= 0) return def.NothingToHandLines;
            return Fill(def.PaidLines, report.Payout, report.Units);
        }

        private static string[] Fill(string[] lines, int payout, int units)
        {
            if (lines == null) return null;
            var filled = new string[lines.Length];
            string p = payout.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string u = units.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (int i = 0; i < lines.Length; i++)
                filled[i] = lines[i]?.Replace(UnderLicenceArrangementDef.PayoutToken, p)
                                    .Replace(UnderLicenceArrangementDef.UnitsToken, u);
            return filled;
        }

        private static List<DialogueOption> Insert(List<DialogueOption> rows, DialogueOption row)
        {
            if (rows == null) return new List<DialogueOption>(2) { row, DialogueOption.Close };
            int at = rows.Count > 0 && rows[rows.Count - 1].Id == DialogueOption.CloseId ? rows.Count - 1 : rows.Count;
            rows.Insert(at, row);
            return rows;
        }
    }
}
