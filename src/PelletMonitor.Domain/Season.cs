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

    public string Name { get; }

    public DateOnly StartDate { get; }

    public DateOnly? EndDate { get; private set; }

    public IReadOnlyCollection<RefillEntry> Entries => _entries.AsReadOnly();

    public bool IsActive => EndDate is null;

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
}
