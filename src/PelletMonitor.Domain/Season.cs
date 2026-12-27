namespace PelletMonitor.Domain;

public sealed class Season
{
    private readonly List<RefillEntry> _entries = new();

    public Season(Guid id, Guid hopperId, string name, DateOnly startDate, DateOnly? endDate = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Season id cannot be empty.", nameof(id));
        }

        if (hopperId == Guid.Empty)
        {
            throw new ArgumentException("Hopper id cannot be empty.", nameof(hopperId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Season name cannot be empty.", nameof(name));
        }

        if (startDate > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentOutOfRangeException(nameof(startDate), "Season start cannot be in the future.");
        }

        if (endDate.HasValue)
        {
            if (endDate.Value <= startDate)
            {
                throw new ArgumentException("Season end must be later than season start.", nameof(endDate));
            }

            if (endDate.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            {
                throw new ArgumentOutOfRangeException(nameof(endDate), "Season end cannot be in the future.");
            }
        }

        Id = id;
        HopperId = hopperId;
        Name = name.Trim();
        StartDate = startDate;
        EndDate = endDate;
    }

    public Guid Id { get; }

    public Guid HopperId { get; }

    public string Name { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly? EndDate { get; private set; }

    public IReadOnlyCollection<RefillEntry> Entries => _entries.AsReadOnly();

    public bool IsActive => EndDate is null;

    public SeasonConsumption CalculateConsumption(DateOnly asOfDate)
    {
        if (asOfDate > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentOutOfRangeException(nameof(asOfDate), "Calculation date cannot be in the future.");
        }

        var startEntry = _entries.SingleOrDefault(entry => entry.Type == RefillEntryType.SeasonStart)
            ?? throw new InvalidOperationException("The season has no SeasonStart entry.");
        var calculationEndDate = EndDate ?? (asOfDate < StartDate ? StartDate : asOfDate);
        var periods = new List<ConsumptionPeriod>();
        var previousDate = startEntry.Date;
        foreach (var entry in _entries
                     .Where(entry =>
                         (entry.Type is RefillEntryType.Regular or RefillEntryType.SeasonEnd) &&
                         entry.Date <= calculationEndDate)
                     .OrderBy(entry => entry.Date))
        {
            if (entry.Date <= previousDate)
            {
                throw new InvalidOperationException("Consumption entries must follow SeasonStart chronologically.");
            }

            periods.Add(new ConsumptionPeriod(previousDate, entry.Date, entry.TotalKg));
            previousDate = entry.Date;
        }

        var totalConsumptionKg = periods.Sum(period => period.ConsumptionKg);
        var elapsedDays = calculationEndDate.DayNumber - startEntry.Date.DayNumber;
        var averageDailyConsumptionKg = elapsedDays > 0
            ? totalConsumptionKg / elapsedDays
            : (decimal?)null;

        return new SeasonConsumption(periods, totalConsumptionKg, averageDailyConsumptionKg);
    }

    public decimal CalculateConsumptionInRange(
        DateOnly startDate,
        DateOnly endDate,
        DateOnly asOfDate)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("The range end must not precede its start.", nameof(endDate));
        }

        if (asOfDate > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentOutOfRangeException(nameof(asOfDate), "Calculation date cannot be in the future.");
        }

        var effectiveEndDate = endDate < asOfDate ? endDate : asOfDate;
        if (startDate > effectiveEndDate)
        {
            return 0;
        }

        return CalculateConsumption(asOfDate).Periods.Sum(
            period => period.CalculateConsumptionInRange(startDate, effectiveEndDate));
    }

    public void AddEntry(RefillEntry entry)
    {
        if (entry.SeasonId != Id)
        {
            throw new InvalidOperationException("The refill entry belongs to a different season.");
        }

        if (_entries.Any(existing => existing.Date == entry.Date))
        {
            throw new InvalidOperationException("Only one refill entry is allowed per date.");
        }

        if (entry.Type == RefillEntryType.SeasonStart)
        {
            if (_entries.Any(existing => existing.Type == RefillEntryType.SeasonStart))
            {
                throw new InvalidOperationException("A season can contain only one SeasonStart entry.");
            }

            if (entry.Date != StartDate)
            {
                throw new InvalidOperationException("SeasonStart date must match the season start date.");
            }

            if (_entries.Count != 0)
            {
                throw new InvalidOperationException("SeasonStart must be the first entry in the season.");
            }
        }
        else if (entry.Type == RefillEntryType.Regular)
        {
            if (!_entries.Any(existing => existing.Type == RefillEntryType.SeasonStart))
            {
                throw new InvalidOperationException("A Regular entry must follow SeasonStart.");
            }

            if (entry.Date <= StartDate)
            {
                throw new InvalidOperationException("A Regular entry must be later than SeasonStart.");
            }

            if (EndDate.HasValue && entry.Date >= EndDate.Value)
            {
                throw new InvalidOperationException("A Regular entry must precede SeasonEnd.");
            }
        }
        else
        {
            if (!IsActive)
            {
                throw new InvalidOperationException("The season is already closed.");
            }

            if (!_entries.Any(existing => existing.Type == RefillEntryType.SeasonStart))
            {
                throw new InvalidOperationException("A SeasonEnd entry must follow SeasonStart.");
            }

            if (entry.Date <= StartDate)
            {
                throw new InvalidOperationException("SeasonEnd must be later than SeasonStart.");
            }

            var lastEntry = _entries
                .Where(existing => existing.Type != RefillEntryType.SeasonStart)
                .MaxBy(existing => existing.Date);

            if (lastEntry is not null && entry.Date <= lastEntry.Date)
            {
                throw new InvalidOperationException("SeasonEnd must be later than the last Regular entry.");
            }

            EndDate = entry.Date;
        }

        _entries.Add(entry);
        _entries.Sort((left, right) => left.Date.CompareTo(right.Date));
    }

    public void ChangeStart(DateOnly date, int initialQuantityKg, bool isHopperFull)
    {
        ValidateDate(date, nameof(date));
        var startEntry = _entries.SingleOrDefault(entry => entry.Type == RefillEntryType.SeasonStart)
            ?? throw new InvalidOperationException("The season has no SeasonStart entry.");

        var firstRegularDate = _entries
            .Where(entry => entry.Type == RefillEntryType.Regular)
            .Select(entry => (DateOnly?)entry.Date)
            .Min();
        if (firstRegularDate.HasValue && date >= firstRegularDate.Value)
        {
            throw new InvalidOperationException("SeasonStart must be earlier than the first Regular entry.");
        }

        if (EndDate.HasValue && date >= EndDate.Value)
        {
            throw new InvalidOperationException("SeasonStart must be earlier than SeasonEnd.");
        }

        startEntry.ChangeSeasonStart(date, initialQuantityKg, isHopperFull);
        StartDate = date;
        Name = CreateName(date);
        _entries.Sort((left, right) => left.Date.CompareTo(right.Date));
    }

    public void ChangeEndDate(DateOnly date)
    {
        var endEntry = _entries.SingleOrDefault(entry => entry.Type == RefillEntryType.SeasonEnd)
            ?? throw new InvalidOperationException("The season has no SeasonEnd entry.");
        ChangeEndDate(date, endEntry.BagCount, endEntry.BagWeightKg);
    }

    public void ChangeEndDate(DateOnly date, int bagCount, int bagWeightKg)
    {
        ValidateDate(date, nameof(date));
        var endEntry = _entries.SingleOrDefault(entry => entry.Type == RefillEntryType.SeasonEnd)
            ?? throw new InvalidOperationException("The season has no SeasonEnd entry.");

        if (date <= StartDate)
        {
            throw new InvalidOperationException("SeasonEnd must be later than SeasonStart.");
        }

        var lastRegularDate = _entries
            .Where(entry => entry.Type == RefillEntryType.Regular)
            .Select(entry => (DateOnly?)entry.Date)
            .Max();
        if (lastRegularDate.HasValue && date <= lastRegularDate.Value)
        {
            throw new InvalidOperationException("SeasonEnd must be later than the last Regular entry.");
        }

        if (_entries.Any(existing => existing.Id != endEntry.Id && existing.Date == date))
        {
            throw new InvalidOperationException("Only one refill entry is allowed per date.");
        }

        endEntry.ChangeSeasonEnd(date, bagCount, bagWeightKg);
        EndDate = date;
        _entries.Sort((left, right) => left.Date.CompareTo(right.Date));
    }

    public RefillEntry ChangeSeasonEndToRegular(DateOnly date, int bagCount, int bagWeightKg)
    {
        var endEntry = _entries.SingleOrDefault(entry => entry.Type == RefillEntryType.SeasonEnd)
            ?? throw new InvalidOperationException("The season has no SeasonEnd entry.");

        if (_entries.Any(entry => entry.Id != endEntry.Id && entry.Date > date))
        {
            throw new InvalidOperationException("SeasonEnd cannot become Regular while later entries exist.");
        }

        ChangeEndDate(date, bagCount, bagWeightKg);
        endEntry.ChangeSeasonEndToRegular();
        EndDate = null;
        return endEntry;
    }

    public RefillEntry CloseWithLastRegularEntry()
    {
        if (!IsActive)
        {
            throw new InvalidOperationException("The season is already closed.");
        }

        var lastRegularEntry = _entries
            .Where(entry => entry.Type == RefillEntryType.Regular)
            .MaxBy(entry => entry.Date)
            ?? throw new InvalidOperationException("A season needs a refill before it can be closed.");

        lastRegularEntry.ChangeRegularToSeasonEnd();
        EndDate = lastRegularEntry.Date;
        return lastRegularEntry;
    }

    public void ChangeRegularEntry(Guid entryId, DateOnly date, int bagCount, int bagWeightKg)
    {
        var entry = _entries.SingleOrDefault(existing => existing.Id == entryId)
            ?? throw new InvalidOperationException("The selected entry does not belong to this season.");
        if (entry.Type != RefillEntryType.Regular)
        {
            throw new InvalidOperationException("Only a Regular entry can be edited.");
        }

        if (_entries.Any(existing => existing.Id != entryId && existing.Date == date))
        {
            throw new InvalidOperationException("Only one refill entry is allowed per date.");
        }

        if (date <= StartDate)
        {
            throw new InvalidOperationException("A Regular entry must be later than SeasonStart.");
        }

        if (EndDate.HasValue && date >= EndDate.Value)
        {
            throw new InvalidOperationException("A Regular entry must precede SeasonEnd.");
        }

        entry.ChangeRegular(date, bagCount, bagWeightKg);
        _entries.Sort((left, right) => left.Date.CompareTo(right.Date));
    }

    public void RemoveRegularEntry(Guid entryId)
    {
        var entry = _entries.SingleOrDefault(existing => existing.Id == entryId)
            ?? throw new InvalidOperationException("The selected entry does not belong to this season.");
        if (entry.Type != RefillEntryType.Regular)
        {
            throw new InvalidOperationException("Only a Regular entry can be removed.");
        }

        _entries.Remove(entry);
    }

    public void ChangeInitialState(int initialQuantityKg, bool isHopperFull)
    {
        var startEntry = _entries.SingleOrDefault(entry => entry.Type == RefillEntryType.SeasonStart)
            ?? throw new InvalidOperationException("The season has no SeasonStart entry.");
        startEntry.ChangeSeasonStart(StartDate, initialQuantityKg, isHopperFull);
    }

    public static string CreateName(DateOnly startDate)
    {
        return string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{startDate.Year:0000}/{startDate.Year + 1:0000}");
    }

    private static void ValidateDate(DateOnly date, string parameterName)
    {
        if (date > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentOutOfRangeException(parameterName, "Season date cannot be in the future.");
        }
    }
}
