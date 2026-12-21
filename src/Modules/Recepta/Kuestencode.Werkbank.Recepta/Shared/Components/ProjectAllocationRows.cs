using Kuestencode.Werkbank.Recepta.Domain.Dtos;

namespace Kuestencode.Werkbank.Recepta.Shared.Components;

public class ProjectAllocationRow
{
    public Guid? ProjectId { get; set; }
    public decimal AllocatedNet { get; set; }
    public decimal AllocatedGross { get; set; }
}

/// <summary>
/// Bearbeitungsstand der Projekt-Zuteilungen eines Belegs im Formular.
/// Netto/Brutto einer Zeile werden im Verhältnis der Belegbeträge umgerechnet.
/// </summary>
public class ProjectAllocationRows
{
    public List<ProjectAllocationRow> Items { get; } = new();

    public decimal Total => Items.Sum(r => r.AllocatedGross);

    public static ProjectAllocationRows From(IEnumerable<DocumentAllocationDto> allocations)
    {
        var rows = new ProjectAllocationRows();
        rows.Items.AddRange(allocations.Select(a => new ProjectAllocationRow
        {
            ProjectId = a.ProjectId,
            AllocatedNet = a.AllocatedNet,
            AllocatedGross = a.AllocatedGross
        }));
        return rows;
    }

    public bool IsOverAllocated(decimal amountGross) =>
        Math.Round(Math.Abs(Total), 2) > Math.Round(Math.Abs(amountGross), 2);

    public decimal Unallocated(decimal amountGross) => amountGross - Total;

    public bool HasUnallocatedRemainder(decimal amountGross) =>
        Items.Count > 0 && !IsOverAllocated(amountGross) && Math.Abs(Unallocated(amountGross)) > 0.005m;

    /// <summary>
    /// Neue Zeile mit dem noch nicht zugeteilten Rest; bei bereits überzogenem Beleg mit 0.
    /// </summary>
    public void Add(decimal amountNet, decimal amountGross)
    {
        var remaining = Math.Round(Unallocated(amountGross), 2);
        if (Math.Sign(remaining) != Math.Sign(amountGross)) remaining = 0;
        Items.Add(new ProjectAllocationRow
        {
            AllocatedGross = remaining,
            AllocatedNet = GrossToNet(remaining, amountNet, amountGross)
        });
    }

    public void Remove(ProjectAllocationRow row) => Items.Remove(row);

    public static void SetGross(ProjectAllocationRow row, decimal gross, decimal amountNet, decimal amountGross)
    {
        row.AllocatedGross = gross;
        row.AllocatedNet = GrossToNet(gross, amountNet, amountGross);
    }

    public static void SetNet(ProjectAllocationRow row, decimal net, decimal amountNet, decimal amountGross)
    {
        row.AllocatedNet = net;
        row.AllocatedGross = amountNet != 0 ? Math.Round(net * amountGross / amountNet, 2) : net;
    }

    /// <summary>
    /// Zeilen ohne gewähltes Projekt werden nicht gespeichert.
    /// </summary>
    public List<SetAllocationDto> ToDtos() => Items
        .Where(r => r.ProjectId.HasValue)
        .Select(r => new SetAllocationDto { ProjectId = r.ProjectId!.Value, AllocatedGross = r.AllocatedGross })
        .ToList();

    private static decimal GrossToNet(decimal gross, decimal amountNet, decimal amountGross) =>
        amountGross != 0 ? Math.Round(gross * amountNet / amountGross, 2) : gross;
}
