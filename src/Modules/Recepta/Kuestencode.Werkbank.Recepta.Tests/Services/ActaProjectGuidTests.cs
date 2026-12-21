using FluentAssertions;
using Kuestencode.Werkbank.Recepta.Services;
using Xunit;

namespace Kuestencode.Werkbank.Recepta.Tests.Services;

public class ActaProjectGuidTests
{
    [Fact]
    public void From_LiefertDasMitActaVereinbarteFormat()
    {
        // Gespeicherte Zuteilungen und Acta (StundensatzService) verlassen sich auf genau dieses Format.
        ActaProjectGuid.From(1).Should().Be(Guid.Parse("00000001-7aac-0000-0000-000000000000"));
    }

    [Fact]
    public void From_VerschiedeneIds_LiefernVerschiedeneGuids()
    {
        ActaProjectGuid.From(1).Should().NotBe(ActaProjectGuid.From(2));
    }
}
