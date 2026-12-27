using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;
using ERP.BuildingBlocks.Exceptions;

namespace OrderService.Integrations;

public sealed record SignedEInvoiceDocument(string SignedXml, string SignedXmlSha256, string CertificateSubject);

/// <summary>
/// V18.0 (GAP-P05): W3C XMLDSig Signer chuẩn Nghị định 123/2020/NĐ-CP & Thông tư 78/2021/TT-BTC.
/// Nhúng thẻ chữ ký số <DSCKS><NBan><Signature .../></NBan></DSCKS> và xác thực toàn vẹn dữ liệu hóa đơn.
/// </summary>
public static class XmlDsigEInvoiceSigner
{
    public static SignedEInvoiceDocument SignNd123Xml(string unsignedXml, X509Certificate2 signingCert)
    {
        if (string.IsNullOrWhiteSpace(unsignedXml))
            throw new BusinessException("Nội dung XML hóa đơn điện tử không được để trống.");
        ArgumentNullException.ThrowIfNull(signingCert);

        using var rsaKey = signingCert.GetRSAPrivateKey()
            ?? throw new BusinessException("Chứng thư số X.509 không chứa khóa bí mật RSA hợp lệ để ký XMLDSig.");

        var xmlDoc = new XmlDocument { PreserveWhitespace = true };
        xmlDoc.LoadXml(unsignedXml);

        var dlhDon = xmlDoc.SelectSingleNode("//DLHDon") as XmlElement
            ?? throw new BusinessException("XML không đúng chuẩn NĐ 123 (thiếu thẻ <DLHDon>).");

        var refId = dlhDon.GetAttribute("Id");
        var signedXml = new SignedXml(xmlDoc)
        {
            SigningKey = rsaKey
        };

        var reference = new Reference(string.IsNullOrWhiteSpace(refId) ? "" : $"#{refId}");
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        reference.AddTransform(new XmlDsigC14NTransform());
        signedXml.AddReference(reference);

        var keyInfo = new KeyInfo();
        keyInfo.AddClause(new KeyInfoX509Data(signingCert));
        signedXml.KeyInfo = keyInfo;

        signedXml.ComputeSignature();
        var signatureElem = signedXml.GetXml();

        var dscks = xmlDoc.CreateElement("DSCKS");
        var nban = xmlDoc.CreateElement("NBan");
        nban.AppendChild(xmlDoc.ImportNode(signatureElem, true));
        dscks.AppendChild(nban);
        xmlDoc.DocumentElement?.AppendChild(dscks);

        var resultXml = xmlDoc.OuterXml;
        var hashHex = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(resultXml))).ToLowerInvariant();
        return new SignedEInvoiceDocument(resultXml, hashHex, signingCert.Subject);
    }

    public static bool VerifySignedXml(string signedXmlContent, X509Certificate2? expectedCert = null)
    {
        if (string.IsNullOrWhiteSpace(signedXmlContent)) return false;
        try
        {
            var xmlDoc = new XmlDocument { PreserveWhitespace = true };
            xmlDoc.LoadXml(signedXmlContent);

            var sigNodes = xmlDoc.GetElementsByTagName("Signature", SignedXml.XmlDsigNamespaceUrl);
            if (sigNodes.Count == 0 || sigNodes[0] is not XmlElement sigElement)
                return false;

            var signedXml = new SignedXml(xmlDoc);
            signedXml.LoadXml(sigElement);

            if (expectedCert != null)
            {
                return signedXml.CheckSignature(expectedCert, verifySignatureOnly: true);
            }
            return signedXml.CheckSignature();
        }
        catch
        {
            return false;
        }
    }
}

public static class EInvoiceLifecyclePolicy
{
    public static string ValidateTransition(string currentStatus, string action)
    {
        var cur = (currentStatus ?? string.Empty).Trim().ToUpperInvariant();
        var act = (action ?? string.Empty).Trim().ToUpperInvariant();

        if (cur == "CANCELLED")
            throw new ConflictException("Hóa đơn điện tử đã ở trạng thái CANCELLED — không thể thực hiện thêm thao tác.");

        return (cur, act) switch
        {
            ("DRAFT", "ISSUE") => "ISSUED",
            ("ISSUED", "ADJUST") => "ADJUSTED",
            ("ISSUED", "REPLACE") => "REPLACED",
            ("ISSUED", "CANCEL") => "CANCELLED",
            ("ADJUSTED", "ADJUST") => "ADJUSTED",
            ("ADJUSTED", "CANCEL") => "CANCELLED",
            _ => throw new ConflictException($"Chuyển trạng thái hóa đơn không hợp lệ: {cur} -> {act}.")
        };
    }
}
