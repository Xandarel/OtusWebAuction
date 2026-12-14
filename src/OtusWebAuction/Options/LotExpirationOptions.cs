namespace OtusWebAuction.Options
{
    public sealed class LotExpirationOptions
    {
        public const string SectionName = "LotExpiration";

        public int PollIntervalSeconds { get; set; } = 15;
    }
}