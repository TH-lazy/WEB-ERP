using System;
using System.Collections.Generic;
using CrmService.Services;
using Xunit;

namespace ERP.UnitTests;

public class PiiComplianceAndRetentionTests
{
    [Fact]
    public void BuildPiiExportPackage_ShouldIncludeAllPersonalFieldsAndMachineReadableMetadata()
    {
        var customerId = Guid.NewGuid();
        var record = new CustomerPiiRecord(
            customerId,
            "Nguyen Van An",
            "0901234567",
            "an.nguyen@example.vn",
            "079095001234",
            new List<string> { "123 Le Loi, Q1, TP.HCM" },
            TotalHistoricalOrders: 5,
            TotalHistoricalSpendVnd: 25_000_000m);

        var export = PiiComplianceEngine.BuildExportPackage(record);

        Assert.Equal("ND13_GDPR_DSAR_V1", export.SchemaVersion);
        Assert.Equal(customerId, export.CustomerId);
        Assert.Equal("Nguyen Van An", export.PersonalData["fullName"]);
        Assert.Equal("0901234567", export.PersonalData["phone"]);
        Assert.Equal("an.nguyen@example.vn", export.PersonalData["email"]);
        Assert.Equal("079095001234", export.PersonalData["identityNumber"]);
        Assert.Equal(25_000_000m, export.FinancialSummary.TotalHistoricalSpendVnd);
    }

    [Fact]
    public void AnonymizePii_ShouldScrubAllPersonalIdentifiers_WhilePreservingFinancialTotals()
    {
        var customerId = Guid.NewGuid();
        var record = new CustomerPiiRecord(
            customerId,
            "Tran Thi Bich",
            "0988777666",
            "bich.tran@example.vn",
            "001098009999",
            new List<string> { "456 Hai Ba Trung, Ha Noi" },
            TotalHistoricalOrders: 12,
            TotalHistoricalSpendVnd: 88_500_000m);

        var scrubbed = PiiComplianceEngine.Anonymize(record);

        Assert.DoesNotContain("Tran Thi Bich", scrubbed.FullName);
        Assert.StartsWith("ANONYMIZED-", scrubbed.FullName);
        Assert.Null(scrubbed.Email);
        Assert.Null(scrubbed.Phone);
        Assert.Null(scrubbed.IdentityNumber);
        Assert.Empty(scrubbed.Addresses);
        // Financial & tax accounting totals MUST remain intact!
        Assert.Equal(12, scrubbed.TotalHistoricalOrders);
        Assert.Equal(88_500_000m, scrubbed.TotalHistoricalSpendVnd);
        Assert.NotEmpty(scrubbed.ErasureProofSha256);
    }
}
