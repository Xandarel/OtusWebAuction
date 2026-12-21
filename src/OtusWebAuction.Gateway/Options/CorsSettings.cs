namespace OtusWebAuction.Gateway.Options
{
    public sealed class CorsSettings
    {
        public const string SectionName = "Cors";
        public const string PolicyName = "Frontend";

        public string[] AllowedOrigins { get; set; } = [];
    }
}
