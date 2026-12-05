using System.Xml.Linq;

namespace Kuestencode.Faktura.Services.Pdf;

/// <summary>
/// Factur-X/ZUGFeRD-Kennung für das XMP-Paket eines PDF/A-3-Dokuments.
/// Empfänger erkennen eine E-Rechnung an diesen Einträgen, nicht am bloßen Dateianhang.
/// </summary>
public static class FacturXMetadata
{
    public const string XRechnungFileName = "xrechnung.xml";
    public const string XRechnungConformanceLevel = "XRECHNUNG";

    private static readonly XNamespace Rdf = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
    private static readonly XNamespace Fx = "urn:factur-x:pdfa:CrossIndustryDocument:invoice:1p0#";
    private static readonly XNamespace PdfaExtension = "http://www.aiim.org/pdfa/ns/extension/";
    private static readonly XNamespace PdfaSchema = "http://www.aiim.org/pdfa/ns/schema#";
    private static readonly XNamespace PdfaProperty = "http://www.aiim.org/pdfa/ns/property#";

    /// <summary>
    /// Liefert die rdf:Description-Blöcke, die in das XMP-Paket des PDF/A-3-Dokuments gehören.
    /// </summary>
    public static string Describe(string fileName, string conformanceLevel) =>
        // PDF/A erlaubt nur XMP-Schemata, die entweder vordefiniert oder per Extension-Schema beschrieben sind
        string.Concat(
            ExtensionSchemaDescription().ToString(SaveOptions.DisableFormatting),
            FacturXDescription(fileName, conformanceLevel).ToString(SaveOptions.DisableFormatting));

    private static XElement FacturXDescription(string fileName, string conformanceLevel) =>
        new(Rdf + "Description",
            new XAttribute(XNamespace.Xmlns + "rdf", Rdf),
            new XAttribute(Rdf + "about", ""),
            new XAttribute(XNamespace.Xmlns + "fx", Fx),
            new XElement(Fx + "DocumentType", "INVOICE"),
            new XElement(Fx + "DocumentFileName", fileName),
            new XElement(Fx + "Version", "1.0"),
            new XElement(Fx + "ConformanceLevel", conformanceLevel));

    private static XElement ExtensionSchemaDescription() =>
        new(Rdf + "Description",
            new XAttribute(XNamespace.Xmlns + "rdf", Rdf),
            new XAttribute(Rdf + "about", ""),
            new XAttribute(XNamespace.Xmlns + "pdfaExtension", PdfaExtension),
            new XAttribute(XNamespace.Xmlns + "pdfaSchema", PdfaSchema),
            new XAttribute(XNamespace.Xmlns + "pdfaProperty", PdfaProperty),
            new XElement(PdfaExtension + "schemas",
                new XElement(Rdf + "Bag",
                    new XElement(Rdf + "li",
                        new XAttribute(Rdf + "parseType", "Resource"),
                        new XElement(PdfaSchema + "schema", "Factur-X PDFA Extension Schema"),
                        new XElement(PdfaSchema + "namespaceURI", Fx.NamespaceName),
                        new XElement(PdfaSchema + "prefix", "fx"),
                        new XElement(PdfaSchema + "property",
                            new XElement(Rdf + "Seq",
                                Property("DocumentFileName", "The name of the embedded XML document"),
                                Property("DocumentType", "The type of the hybrid document in capital letters, e.g. INVOICE or ORDER"),
                                Property("Version", "The actual version of the standard applying to the embedded XML document"),
                                Property("ConformanceLevel", "The conformance level of the embedded XML document")))))));

    private static XElement Property(string name, string description) =>
        new(Rdf + "li",
            new XAttribute(Rdf + "parseType", "Resource"),
            new XElement(PdfaProperty + "name", name),
            new XElement(PdfaProperty + "valueType", "Text"),
            new XElement(PdfaProperty + "category", "external"),
            new XElement(PdfaProperty + "description", description));
}
