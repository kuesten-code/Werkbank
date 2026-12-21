using Kuestencode.Werkbank.Recepta.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kuestencode.Werkbank.Recepta.Data.Repositories;

/// <summary>
/// Repository-Implementierung für Projekt-Zuteilungen zu Belegen.
/// </summary>
public class DocumentAllocationRepository : IDocumentAllocationRepository
{
    private readonly ReceptaDbContext _context;

    public DocumentAllocationRepository(ReceptaDbContext context)
    {
        _context = context;
    }

    public async Task<List<DocumentProjectAllocation>> GetByDocumentIdAsync(Guid documentId)
    {
        return await _context.DocumentProjectAllocations
            .Where(a => a.DocumentId == documentId)
            .ToListAsync();
    }

    public async Task<List<(Document Document, DocumentProjectAllocation Allocation)>> GetByProjectIdAsync(Guid projectId)
    {
        var results = await _context.DocumentProjectAllocations
            .Include(a => a.Document)
                .ThenInclude(d => d.Supplier)
            .Where(a => a.ProjectId == projectId)
            .OrderByDescending(a => a.Document.InvoiceDate)
            .ThenByDescending(a => a.Document.CreatedAt)
            .ToListAsync();

        return results.Select(a => (a.Document, a)).ToList();
    }

    public async Task SetAllocationsAsync(Guid documentId, IEnumerable<DocumentProjectAllocation> allocations)
    {
        var existing = await _context.DocumentProjectAllocations
            .Where(a => a.DocumentId == documentId)
            .ToListAsync();
        var requested = allocations.ToList();

        // Unveränderte Zuteilungen bleiben stehen, sonst schriebe jedes Speichern eines Belegs
        // Löschen+Anlegen ins Audit-Log, ohne dass sich etwas geändert hat.
        var unchanged = existing.Where(e => requested.Any(r => IsSameAllocation(e, r))).ToList();

        _context.DocumentProjectAllocations.RemoveRange(existing.Except(unchanged));
        await _context.DocumentProjectAllocations.AddRangeAsync(
            requested.Where(r => !unchanged.Any(e => IsSameAllocation(e, r))));

        await _context.SaveChangesAsync();
    }

    private static bool IsSameAllocation(DocumentProjectAllocation a, DocumentProjectAllocation b) =>
        a.ProjectId == b.ProjectId
        && a.AllocatedNet == b.AllocatedNet
        && a.AllocatedTax == b.AllocatedTax
        && a.AllocatedGross == b.AllocatedGross;
}
