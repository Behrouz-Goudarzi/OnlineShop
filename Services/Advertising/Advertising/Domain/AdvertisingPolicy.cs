namespace OnlineShop.Services.Advertising.Domain;

public sealed class AdvertisingPolicy
{
    public Guid Id { get; private set; } = Guid.Parse("00000000-0000-0000-0000-000000000001");
    public bool Enabled { get; private set; } = true;
    public bool RequireDisclosure { get; private set; } = true;
    public int MaxAdsPerPlacement { get; private set; } = 3;
    public int DefaultDurationDays { get; private set; } = 30;
    public int FrequencyCapHours { get; private set; } = 24;

    public void Update(bool enabled, bool requireDisclosure, int maxAdsPerPlacement, int defaultDurationDays, int frequencyCapHours)
    {
        if (maxAdsPerPlacement is < 1 or > 50 || defaultDurationDays is < 1 or > 3650 || frequencyCapHours is < 0 or > 8760)
            throw new ArgumentOutOfRangeException(nameof(maxAdsPerPlacement));
        Enabled = enabled; RequireDisclosure = requireDisclosure; MaxAdsPerPlacement = maxAdsPerPlacement;
        DefaultDurationDays = defaultDurationDays; FrequencyCapHours = frequencyCapHours;
    }
}
