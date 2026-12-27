using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Integrations;
using OrderService.Integrations;
using Xunit;

namespace ERP.UnitTests;

public class EInvoiceNd123SigningTests
{
    private static X509Certificate2 CreateEphemeralTestCert()
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=ERP-ELITE-TEST-SIGNER, O=ERP ELITE, C=VN", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        return new X509Certificate2(cert.Export(X509ContentType.Pfx, "test"), "test", X509KeyStorageFlags.Exportable);
    }

    [Fact]
    public void XmlDsigEInvoiceSigner_SignsNd123Xml_AndVerifiesSignatureValid()
    {
        using var cert = CreateEphemeralTestCert();
        var input = new EInvoiceXmlInput(
            InvoiceSeries: "1C26TAA",
            InvoiceNumber: "00000123",
            IssuedDate: new DateTime(2026, 12, 15),
            SellerTaxCode: "0316868001",
            SellerName: "Công ty TNHH ERP ELITE",
            SellerAddress: "Quận 1, TP.HCM",
            BuyerTaxCode: "0101234567",
            BuyerName: "Khách hàng Doanh nghiệp A",
            BuyerAddress: "Hà Nội",
            PaymentMethod: "TM/CK",
            TotalBeforeTax: 1_000_000m,
            TotalTax: 100_000m,
            GrandTotal: 1_100_000m,
            Lines: new[]
            {
                new EInvoiceXmlLine(1, "SKU-01", "Laptop Pro", "Cái", 1m, 1_000_000m, 10m, 1_000_000m)
            });

        var unsignedXml = VietnamEInvoiceXmlBuilder.BuildNd123Xml(input);
        var signed = XmlDsigEInvoiceSigner.SignNd123Xml(unsignedXml, cert);

        Assert.Contains("<DSCKS>", signed.SignedXml);
        Assert.Contains("Signature", signed.SignedXml);
        Assert.False(string.IsNullOrWhiteSpace(signed.SignedXmlSha256));
        Assert.True(XmlDsigEInvoiceSigner.VerifySignedXml(signed.SignedXml, cert));

        // Tampering with amount must invalidate XMLDSig verification
        var tampered = signed.SignedXml.Replace("1100000", "9999999");
        Assert.False(XmlDsigEInvoiceSigner.VerifySignedXml(tampered, cert));
    }

    [Fact]
    public void EInvoiceLifecycle_RejectsCancellingAlreadyCancelledInvoice()
    {
        Assert.Equal("ISSUED", EInvoiceLifecyclePolicy.ValidateTransition("DRAFT", "ISSUE"));
        Assert.Equal("ADJUSTED", EInvoiceLifecyclePolicy.ValidateTransition("ISSUED", "ADJUST"));
        Assert.Equal("REPLACED", EInvoiceLifecyclePolicy.ValidateTransition("ISSUED", "REPLACE"));
        Assert.Equal("CANCELLED", EInvoiceLifecyclePolicy.ValidateTransition("ISSUED", "CANCEL"));

        Assert.Throws<ConflictException>(() => EInvoiceLifecyclePolicy.ValidateTransition("CANCELLED", "CANCEL"));
        Assert.Throws<ConflictException>(() => EInvoiceLifecyclePolicy.ValidateTransition("CANCELLED", "ADJUST"));
    }
}
