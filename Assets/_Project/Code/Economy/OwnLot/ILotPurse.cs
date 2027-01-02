namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>Whose coins a lot spends and earns.</summary>
    public interface ILotPurse
    {
        int Coins { get; }
        void Earn(int coins);
        void Spend(int coins);
    }
}
