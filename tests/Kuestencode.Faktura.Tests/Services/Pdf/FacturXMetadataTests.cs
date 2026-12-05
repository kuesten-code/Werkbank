using System.Xml.Linq;
using FluentAssertions;
using Kuestencode.Faktura.Services.Pdf;
using Xunit;

namespace Kuestencode.Faktura.Tests.Services.Pdf;

public class FacturXMetadataTests
{
    private static readonly XNamespace Rdf = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
    private static readonly XNamespace Fx = "urn:factur-x:pdfa:CrossIndustryDocument:invoice:1p0#";
    private static readonly XNamespace PdfaSchema = "http://www.aiim.org/pdfa/ns/schema#";
    private static readonly XNamespace PdfaProperty = "http://www.aiim.org/pdfa/ns/property#";

    private static XDocument Apply() =>
        XDocument.Parse(
            $"<rdf:RDF xmlns:rdf=\"{Rdf.NamespaceName}\">{FacturXMetadata.Describe("xrechnung.xml", "XRECHNUNG")}</rdf:RDF>");

    [Fact]
    public void Describe_SchreibtFacturXKennung()
    {
        var xmp = Apply();

        xmp.Descendants(Fx + "DocumentType").Single().Value.Should().Be("INVOICE");
        xmp.Descendants(Fx + "DocumentFileName").Single().Value.Should().Be("xrechnung.xml");
        xmp.Descendants(Fx + "Version").Single().Value.Should().Be("1.0");
        xmp.Descendants(Fx + "ConformanceLevel").Single().Value.Should().Be("XRECHNUNG");
    }

    [Fact]
    public void Describe_BeschreibtFxSchemaAlsPdfAExtension()
    {
        var xmp = Apply();

        xmp.Descendants(PdfaSchema + "namespaceURI").Single().Value.Should().Be(Fx.NamespaceName);
        xmp.Descendants(PdfaSchema + "prefix").Single().Value.Should().Be("fx");
        xmp.Descendants(PdfaProperty + "name").Select(e => e.Value)
            .Should().BeEquivalentTo("DocumentFileName", "DocumentType", "Version", "ConformanceLevel");
    }

    [Fact]
    public void Describe_LiefertZweiEigenstaendigeRdfDescriptions()
    {
        Apply().Root!.Elements(Rdf + "Description").Should().HaveCount(2)
            .And.OnlyContain(d => d.Attribute(Rdf + "about")!.Value == "");
    }
}
