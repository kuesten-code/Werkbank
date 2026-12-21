using System.Globalization;
using FluentAssertions;
using Kuestencode.Werkbank.Recepta.Data;
using Kuestencode.Werkbank.Recepta.Data.Repositories;
using Kuestencode.Werkbank.Recepta.Domain.Entities;
using Kuestencode.Werkbank.Recepta.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Kuestencode.Werkbank.Recepta.Tests.Data;

/// <summary>
/// Prüft, dass SetAllocationsAsync nur echte Änderungen schreibt und jede Änderung der
/// Projektzuordnung im Audit-Log des Belegs landet (GoBD, auch nach dem Buchen).
/// </summary>
public class DocumentAllocationRepositoryTests
{
    private readonly ReceptaDbContext _context;
    private readonly DocumentAllocationRepository _repository;
    private readonly Document _document;

    public DocumentAllocationRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ReceptaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new ReceptaDbContext(options);
        _repository = new DocumentAllocationRepository(_context);

        _document = new Document
        {
            Id = Guid.NewGuid(),
            DocumentNumber = "ER-2026-0001",
            InvoiceNumber = "RE-1",
            SupplierId = Guid.NewGuid(),
            Status = DocumentStatus.Booked,
            AmountGross = 119m
        };
        _context.Documents.Add(_document);
        _context.SaveChanges();
    }

    private DocumentProjectAllocation Allocation(Guid projectId, decimal gross) => new()
    {
        Id = Guid.NewGuid(),
        DocumentId = _document.Id,
        ProjectId = projectId,
        AllocatedGross = gross,
        AllocatedNet = Math.Round(gross / 1.19m, 2),
        AllocatedTax = gross - Math.Round(gross / 1.19m, 2)
    };

    private Task<List<AuditLogEntry>> AllocationAuditEntriesAsync() => _context.AuditLogEntries
        .Where(e => e.EntityName == nameof(Document)
                    && e.EntityId == _document.Id.ToString()
                    && (e.FieldName == "ProjectId" || e.FieldName == "AllocatedGross" || e.FieldName == "AllocatedNet"))
        .ToListAsync();

    [Fact]
    public async Task SetAllocations_NeueZuteilung_ProtokolliertProjektUndBetragUnterDemBeleg()
    {
        var projectId = Guid.NewGuid();

        await _repository.SetAllocationsAsync(_document.Id, new[] { Allocation(projectId, 119m) });

        var entries = await AllocationAuditEntriesAsync();
        entries.Should().OnlyContain(e => e.Action == "Created");
        entries.Should().ContainSingle(e => e.FieldName == "ProjectId" && e.NewValue == projectId.ToString());
        entries.Should().ContainSingle(e => e.FieldName == "AllocatedGross" && e.NewValue == 119m.ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task SetAllocations_Unveraendert_SchreibtNichtsInsAuditLog()
    {
        var projectId = Guid.NewGuid();
        await _repository.SetAllocationsAsync(_document.Id, new[] { Allocation(projectId, 119m) });
        var countBefore = await _context.AuditLogEntries.CountAsync();
        var idBefore = (await _context.DocumentProjectAllocations.SingleAsync()).Id;

        await _repository.SetAllocationsAsync(_document.Id, new[] { Allocation(projectId, 119m) });

        (await _context.AuditLogEntries.CountAsync()).Should().Be(countBefore);
        (await _context.DocumentProjectAllocations.SingleAsync()).Id.Should().Be(idBefore);
    }

    [Fact]
    public async Task SetAllocations_ProjektGewechselt_ProtokolliertAltesUndNeuesProjekt()
    {
        var oldProject = Guid.NewGuid();
        var newProject = Guid.NewGuid();
        await _repository.SetAllocationsAsync(_document.Id, new[] { Allocation(oldProject, 119m) });

        await _repository.SetAllocationsAsync(_document.Id, new[] { Allocation(newProject, 119m) });

        var entries = await AllocationAuditEntriesAsync();
        entries.Should().ContainSingle(e => e.Action == "Deleted" && e.FieldName == "ProjectId" && e.OldValue == oldProject.ToString());
        entries.Should().ContainSingle(e => e.Action == "Created" && e.FieldName == "ProjectId" && e.NewValue == newProject.ToString());
        (await _context.DocumentProjectAllocations.SingleAsync()).ProjectId.Should().Be(newProject);
    }

    [Fact]
    public async Task SetAllocations_BetragGeaendert_ErsetztNurDieGeaenderteZuteilung()
    {
        var keptProject = Guid.NewGuid();
        var changedProject = Guid.NewGuid();
        await _repository.SetAllocationsAsync(_document.Id, new[] { Allocation(keptProject, 59.50m), Allocation(changedProject, 59.50m) });
        var keptId = (await _context.DocumentProjectAllocations.SingleAsync(a => a.ProjectId == keptProject)).Id;

        await _repository.SetAllocationsAsync(_document.Id, new[] { Allocation(keptProject, 59.50m), Allocation(changedProject, 30m) });

        var allocations = await _context.DocumentProjectAllocations.ToListAsync();
        allocations.Should().HaveCount(2);
        allocations.Single(a => a.ProjectId == keptProject).Id.Should().Be(keptId);
        allocations.Single(a => a.ProjectId == changedProject).AllocatedGross.Should().Be(30m);

        var deleted = (await AllocationAuditEntriesAsync()).Where(e => e.Action == "Deleted").ToList();
        deleted.Should().ContainSingle(e => e.FieldName == "ProjectId" && e.OldValue == changedProject.ToString());
    }

    [Fact]
    public async Task SetAllocations_LeereListe_EntferntAlleZuteilungenProtokolliert()
    {
        var projectId = Guid.NewGuid();
        await _repository.SetAllocationsAsync(_document.Id, new[] { Allocation(projectId, 119m) });

        await _repository.SetAllocationsAsync(_document.Id, Array.Empty<DocumentProjectAllocation>());

        (await _context.DocumentProjectAllocations.AnyAsync()).Should().BeFalse();
        (await AllocationAuditEntriesAsync()).Should().ContainSingle(e => e.Action == "Deleted" && e.FieldName == "ProjectId");
    }
}
