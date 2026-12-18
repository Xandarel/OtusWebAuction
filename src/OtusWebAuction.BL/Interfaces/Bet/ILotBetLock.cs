namespace OtusWebAuction.BL.Interfaces.Bet
{
    /// <summary>
    /// Блокировка строки лота на время приёма ставки.
    /// Откатывает транзакцию, если <see cref="CommitAsync"/> не вызывали.
    /// </summary>
    public interface ILotBetLock : IAsyncDisposable
    {
        Task CommitAsync(CancellationToken ct);
    }
}
