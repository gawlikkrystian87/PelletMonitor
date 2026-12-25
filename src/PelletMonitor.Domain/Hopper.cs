namespace PelletMonitor.Domain;

public sealed class Hopper
{
    public Hopper(Guid id, int capacityKg, string name = "Main hopper")
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Hopper id cannot be empty.", nameof(id));
        }

        if (capacityKg <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacityKg), "Hopper capacity must be positive.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Hopper name cannot be empty.", nameof(name));
        }

        Id = id;
        CapacityKg = capacityKg;
        Name = name.Trim();
    }

    public Guid Id { get; }

    public int CapacityKg { get; private set; }

    public string Name { get; }

    public void ChangeCapacity(int capacityKg)
    {
        if (capacityKg <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacityKg), "Hopper capacity must be positive.");
        }

        CapacityKg = capacityKg;
    }
}
