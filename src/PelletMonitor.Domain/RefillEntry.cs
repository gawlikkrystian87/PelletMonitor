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
        int initialQuantityKg = 0,
        bool isHopperFull = false)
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

            if (isHopperFull && initialQuantityKg != 0)
            {
                throw new ArgumentException("A full hopper cannot have an initial quantity.");
            }
        }
        else
        {
            if (initialQuantityKg != 0 || isHopperFull)
            {
                throw new ArgumentException("Only a season start can contain an initial hopper state.");
            }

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
        IsHopperFull = type == RefillEntryType.SeasonStart && isHopperFull;
        TotalKg = type == RefillEntryType.SeasonStart ? 0 : checked(bagCount * bagWeightKg);
    }

    public Guid Id { get; }

    public Guid SeasonId { get; }

    public DateOnly Date { get; private set; }

    public RefillEntryType Type { get; private set; }

    public int BagCount { get; private set; }

    public int BagWeightKg { get; private set; }

    public int InitialQuantityKg { get; private set; }

    public bool IsHopperFull { get; private set; }

    public int TotalKg { get; private set; }

    public static RefillEntry SeasonStart(Guid id, Guid seasonId, DateOnly date)
    {
        return new RefillEntry(
            id,
            seasonId,
            date,
            RefillEntryType.SeasonStart,
            0,
            0,
            0,
            true);
    }

    public static RefillEntry SeasonStart(Guid id, Guid seasonId, DateOnly date, int initialQuantityKg)
    {
        return new RefillEntry(
            id,
            seasonId,
            date,
            RefillEntryType.SeasonStart,
            0,
            0,
            initialQuantityKg,
            initialQuantityKg == 0);
    }

    public static RefillEntry SeasonStart(
        Guid id,
        Guid seasonId,
        DateOnly date,
        int initialQuantityKg,
        bool isHopperFull)
    {
        return new RefillEntry(
            id,
            seasonId,
            date,
            RefillEntryType.SeasonStart,
            0,
            0,
            initialQuantityKg,
            isHopperFull);
    }

    public static RefillEntry Regular(Guid id, Guid seasonId, DateOnly date, int bagCount, int bagWeightKg)
    {
        return new RefillEntry(id, seasonId, date, RefillEntryType.Regular, bagCount, bagWeightKg);
    }

    public static RefillEntry SeasonEnd(Guid id, Guid seasonId, DateOnly date, int bagCount, int bagWeightKg)
    {
        return new RefillEntry(id, seasonId, date, RefillEntryType.SeasonEnd, bagCount, bagWeightKg);
    }

    internal void ChangeSeasonStart(DateOnly date, int initialQuantityKg, bool isHopperFull)
    {
        if (Type != RefillEntryType.SeasonStart)
        {
            throw new InvalidOperationException("Only a SeasonStart entry can change the initial hopper state.");
        }

        if (date > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentOutOfRangeException(nameof(date), "Entry date cannot be in the future.");
        }

        if (initialQuantityKg < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialQuantityKg), "Initial quantity cannot be negative.");
        }

        if (isHopperFull && initialQuantityKg != 0)
        {
            throw new ArgumentException("A full hopper cannot have an initial quantity.");
        }

        Date = date;
        InitialQuantityKg = initialQuantityKg;
        IsHopperFull = isHopperFull;
    }

    internal void ChangeSeasonEnd(DateOnly date, int bagCount, int bagWeightKg)
    {
        if (Type != RefillEntryType.SeasonEnd)
        {
            throw new InvalidOperationException("Only a SeasonEnd entry can be edited as a season end.");
        }

        if (date > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentOutOfRangeException(nameof(date), "Entry date cannot be in the future.");
        }

        if (bagCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bagCount), "Bag count must be positive.");
        }

        if (bagWeightKg <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bagWeightKg), "Bag weight must be positive.");
        }

        var totalKg = checked(bagCount * bagWeightKg);
        Date = date;
        BagCount = bagCount;
        BagWeightKg = bagWeightKg;
        TotalKg = totalKg;
    }

    internal void ChangeRegular(DateOnly date, int bagCount, int bagWeightKg)
    {
        if (Type != RefillEntryType.Regular)
        {
            throw new InvalidOperationException("Only a Regular entry can be edited.");
        }

        if (date > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentOutOfRangeException(nameof(date), "Entry date cannot be in the future.");
        }

        if (bagCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bagCount), "Bag count must be positive.");
        }

        if (bagWeightKg <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bagWeightKg), "Bag weight must be positive.");
        }

        var totalKg = checked(bagCount * bagWeightKg);
        Date = date;
        BagCount = bagCount;
        BagWeightKg = bagWeightKg;
        TotalKg = totalKg;
    }

    internal void ChangeRegularToSeasonEnd()
    {
        if (Type != RefillEntryType.Regular)
        {
            throw new InvalidOperationException("Only a Regular entry can become SeasonEnd.");
        }

        Type = RefillEntryType.SeasonEnd;
    }

    internal void ChangeSeasonEndToRegular()
    {
        if (Type != RefillEntryType.SeasonEnd)
        {
            throw new InvalidOperationException("Only a SeasonEnd entry can become Regular.");
        }

        Type = RefillEntryType.Regular;
    }
}
