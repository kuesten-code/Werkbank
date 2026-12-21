using FluentAssertions;
using Kuestencode.Werkbank.Recepta.Domain.Dtos;
using Kuestencode.Werkbank.Recepta.Shared.Components;
using Xunit;

namespace Kuestencode.Werkbank.Recepta.Tests.Shared;

public class ProjectAllocationRowsTests
{
    private const decimal Net = 100m;
    private const decimal Gross = 119m;

    [Fact]
    public void Add_LeererBeleg_SchlaegtGesamtbetragVor()
    {
        var rows = new ProjectAllocationRows();

        rows.Add(Net, Gross);

        rows.Items.Should().ContainSingle();
        rows.Items[0].AllocatedGross.Should().Be(119m);
        rows.Items[0].AllocatedNet.Should().Be(100m);
        rows.Items[0].ProjectId.Should().BeNull();
    }

    [Fact]
    public void Add_TeilweiseZugeteilt_SchlaegtRestVor()
    {
        var rows = new ProjectAllocationRows();
        rows.Add(Net, Gross);
        ProjectAllocationRows.SetGross(rows.Items[0], 59.50m, Net, Gross);

        rows.Add(Net, Gross);

        rows.Items[1].AllocatedGross.Should().Be(59.50m);
        rows.Items[1].AllocatedNet.Should().Be(50m);
    }

    [Fact]
    public void Add_BereitsUeberzogen_SchlaegtNullVor()
    {
        var rows = new ProjectAllocationRows();
        rows.Add(Net, Gross);
        ProjectAllocationRows.SetGross(rows.Items[0], 200m, Net, Gross);

        rows.Add(Net, Gross);

        rows.Items[1].AllocatedGross.Should().Be(0m);
        rows.Items[1].AllocatedNet.Should().Be(0m);
    }

    [Fact]
    public void Add_Gutschrift_SchlaegtNegativenRestVor()
    {
        var rows = new ProjectAllocationRows();

        rows.Add(-100m, -119m);

        rows.Items[0].AllocatedGross.Should().Be(-119m);
        rows.Items[0].AllocatedNet.Should().Be(-100m);
    }

    [Fact]
    public void SetNet_RechnetBruttoImVerhaeltnisDesBelegs()
    {
        var row = new ProjectAllocationRow();

        ProjectAllocationRows.SetNet(row, 50m, Net, Gross);

        row.AllocatedNet.Should().Be(50m);
        row.AllocatedGross.Should().Be(59.50m);
    }

    [Fact]
    public void SetGross_UndSetNet_BelegOhneBetraege_UebernehmenWertUnveraendert()
    {
        var row = new ProjectAllocationRow();

        ProjectAllocationRows.SetGross(row, 10m, 0m, 0m);
        row.AllocatedNet.Should().Be(10m);

        ProjectAllocationRows.SetNet(row, 7m, 0m, 0m);
        row.AllocatedGross.Should().Be(7m);
    }

    [Fact]
    public void IsOverAllocated_ErkenntUeberzuteilungAuchBeiGutschrift()
    {
        var rows = new ProjectAllocationRows();
        rows.Items.Add(new ProjectAllocationRow { AllocatedGross = -120m });

        rows.IsOverAllocated(-119m).Should().BeTrue();
        rows.IsOverAllocated(-120m).Should().BeFalse();
    }

    [Fact]
    public void HasUnallocatedRemainder_NurBeiVorhandenenZeilenMitRest()
    {
        var rows = new ProjectAllocationRows();
        rows.HasUnallocatedRemainder(Gross).Should().BeFalse("ohne Zeilen gibt es nichts zu ergänzen");

        rows.Items.Add(new ProjectAllocationRow { AllocatedGross = 100m });
        rows.HasUnallocatedRemainder(Gross).Should().BeTrue();
        rows.Unallocated(Gross).Should().Be(19m);

        rows.Items[0].AllocatedGross = 119m;
        rows.HasUnallocatedRemainder(Gross).Should().BeFalse();

        rows.Items[0].AllocatedGross = 130m;
        rows.HasUnallocatedRemainder(Gross).Should().BeFalse("Überzuteilung wird separat als Fehler gemeldet");
    }

    [Fact]
    public void Remove_EntferntNurDieGewaehlteZeile()
    {
        var rows = new ProjectAllocationRows();
        rows.Add(Net, Gross);
        rows.Add(Net, Gross);
        var first = rows.Items[0];

        rows.Remove(first);

        rows.Items.Should().ContainSingle().And.NotContain(first);
    }

    [Fact]
    public void ToDtos_UeberspringtZeilenOhneProjekt()
    {
        var projectId = Guid.NewGuid();
        var rows = new ProjectAllocationRows();
        rows.Items.Add(new ProjectAllocationRow { ProjectId = projectId, AllocatedGross = 80m });
        rows.Items.Add(new ProjectAllocationRow { ProjectId = null, AllocatedGross = 39m });

        var dtos = rows.ToDtos();

        dtos.Should().ContainSingle();
        dtos[0].ProjectId.Should().Be(projectId);
        dtos[0].AllocatedGross.Should().Be(80m);
    }

    [Fact]
    public void From_UebernimmtProjektUndBetraege()
    {
        var projectA = Guid.NewGuid();
        var projectB = Guid.NewGuid();

        var rows = ProjectAllocationRows.From(new[]
        {
            new DocumentAllocationDto { ProjectId = projectA, AllocatedNet = 50m, AllocatedGross = 59.50m },
            new DocumentAllocationDto { ProjectId = projectB, AllocatedNet = 50m, AllocatedGross = 59.50m }
        });

        rows.Items.Select(r => r.ProjectId).Should().Equal(projectA, projectB);
        rows.Total.Should().Be(119m);
    }
}
