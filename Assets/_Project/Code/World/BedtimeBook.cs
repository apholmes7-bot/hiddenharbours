using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    // Observe a whole day from midnight. A restore can publish a wallet delta, so discard
    // the entire partial day on GameLoaded. Reopening the book never settles or resets it.
    public sealed class BedtimeBook
    {
        int _day = -1;
        int _income, _spent;

        public void BeginDay(int day)
        {
            _day = day;
            _income = _spent = 0;
        }

        public void Record(MoneyChanged change)
        {
            if (change.Delta > 0) _income += change.Delta;
            else _spent -= change.Delta;
        }

        public string Read(IslandOpening opening, ISaveService save, IFlagStore flags,
                           int money, int day, string nextGoal)
        {
            string line = Goal(opening, save, flags, money, nextGoal);
            if (_day == day)
                line += "\n" + string.Format(opening.InOut, MoneyFormat.Balance(_income), MoneyFormat.Balance(_spent));
            return line;
        }

        public static string Overnight(IslandOpening opening, ISaveService save, double now, double wake, double day)
        {
            double? low = TideTurningPoints.NextLow(GameServices.Environment, GameServices.Config, now);
            string extra = low.HasValue
                ? "\n" + string.Format(opening.LowWater, PotNote.Stamp(low.Value, day, nearest: true)) : "";
            if (GameServices.Cooking.MealBy(opening.Stove, wake))
                extra += "\n" + opening.Breakfast;
            string pots = new PotNote().Read(save, now, day, detail: true);
            if (pots != null) extra += "\n" + pots;
            return extra;
        }

        static string Goal(IslandOpening opening, ISaveService save, IFlagStore flags, int money, string nextGoal)
        {
            var sale = opening.Sale;
            string balance = MoneyFormat.Balance(money);
            if (!SlipBoatSale.IsHis(sale, save))
                return money >= sale.Price ? string.Format(opening.Enough, balance)
                    : string.Format(opening.Saving, balance, MoneyFormat.Balance(sale.Price - money));

            if (save.Current.RepairedBoats.Contains(sale.BoatId))
            {
                string next = flags.Get(SlipDoryStory.OnTheSlipFlag) ? opening.Launch : nextGoal;
                return string.IsNullOrEmpty(next) ? balance : balance + "   " + next;   // after the word: the money alone
            }

            foreach (var job in opening.Jobs)
                if (job.Gift != null && !job.Gift.Used(flags)) return balance + "   " + job.NextJob;
            return balance + "   " + opening.Launch;
        }
    }
}
