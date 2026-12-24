namespace PelletMonitor.Domain;

public sealed class RefillEntry
{
    public RefillEntry(
        Guid id,
        Guid seasonId,
        DateOnly date,
        RefillEntryType type,
        int bagCount,
        int bagWeightKg,
        int initialQuantityKg = 0)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Refill entry id cannot be empty.", nameof(id));
        }

        if (seasonId == Guid.Empty)
        {
            throw new ArgumentException("Season id cannot be empty.", nameof(seasonId));
        }

        if (date > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentOutOfRangeException(nameof(date), "Entry date cannot be in the future.");
        }

        if (initialQuantityKg < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialQuantityKg), "Initial quantity cannot be negative.");
        }

        if (type == RefillEntryType.SeasonStart)
        {
            if (bagCount != 0 || bagWeightKg != 0)
            {
                throw new ArgumentException("A season start is a state reference and must not contain refill bags.");
            }
        }
        else
        {
            if (bagCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bagCount), "Bag count must be positive.");
            }

            if (bagWeightKg <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bagWeightKg), "Bag weight must be positive.");
            }
        }

        Id = id;
        SeasonId = seasonId;
        Date = date;
        Type = type;
        BagCount = bagCount;
        BagWeightKg = bagWeightKg;
        InitialQuantityKg = initialQuantityKg;
        TotalKg = type == RefillEntryType.SeasonStart ? 0 : checked(bagCount * bagWeightKg);
    }

    public Guid Id { get; }

    public Guid SeasonId { get; }

    public DateOnly Date { get; }

    public RefillEntryType Type { get; }

    public int BagCount { get; }

    public int BagWeightKg { get; }

    public int InitialQuantityKg { get; }

    public int TotalKg { get; }

    public static RefillEntry SeasonStart(Guid id, Guid seasonId, DateOnly date, int initialQuantityKg = 0)
    {
        return new RefillEntry(id, seasonId, date, RefillEntryType.SeasonStart, 0, 0, initialQuantityKg);
    }

    public static RefillEntry Regular(Guid id, Guid seasonId, DateOnly date, int bagCount, int bagWeightKg)
    {
        return new RefillEntry(id, seasonId, date, RefillEntryType.Regular, bagCount, bagWeightKg);
    }

    public static RefillEntry SeasonEnd(Guid id, Guid seasonId, DateOnly date, int bagCount, int bagWeightKg)
    {
        return new RefillEntry(id, seasonId, date, RefillEntryType.SeasonEnd, bagCount, bagWeightKg);
    }
}
