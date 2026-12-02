using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Validation;
using Xunit;

namespace ERP.UnitTests
{
    public class MasterDataValidationTests
    {
        [Theory]
        [InlineData("ncc-pc-01", "NCC-PC-01")]
        [InlineData("  std_cat_02 ", "STD_CAT_02")]
        [InlineData("WH-JEW-RMA", "WH-JEW-RMA")]
        public void M01_ValidateCode_AcceptsAndNormalizesValidCodes(string input, string expected)
        {
            var actual = MasterDataValidator.ValidateCode(input, "Mã danh mục");
            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("NCC CÓ DẤU")]
        [InlineData("NCC 001")]
        [InlineData("A")]
        [InlineData("-BADSTART")]
        public void M02_ValidateCode_RejectsSpacesAccentsAndInvalidFormat(string invalid)
        {
            Assert.Throws<BusinessException>(() => MasterDataValidator.ValidateCode(invalid, "Mã danh mục"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("0301445566")]
        [InlineData("0301445566-001")]
        public void M03_ValidateOptionalTaxCode_AcceptsValidVietnameseMst(string? mst)
        {
            var ex = Record.Exception(() => MasterDataValidator.ValidateOptionalTaxCode(mst));
            Assert.Null(ex);
        }

        [Theory]
        [InlineData("12345")]
        [InlineData("030144556A")]
        [InlineData("0301445566-01")]
        public void M04_ValidateOptionalTaxCode_RejectsInvalidVietnameseMst(string invalidMst)
        {
            Assert.Throws<BusinessException>(() => MasterDataValidator.ValidateOptionalTaxCode(invalidMst));
        }

        [Fact]
        public void M05_ValidateSupplierMetrics_AndVatAndProductMetrics_EnforcesBounds()
        {
            Assert.Null(Record.Exception(() => MasterDataValidator.ValidateSupplierMetrics(30, 500_000_000m, 4.9m, 2, 10_000_000m)));
            Assert.Throws<BusinessException>(() => MasterDataValidator.ValidateSupplierMetrics(30, 0m, 5.5m, 2, 0m));
            Assert.Throws<BusinessException>(() => MasterDataValidator.ValidateSupplierMetrics(30, -1m, 4.5m, 2, 0m));
            Assert.Throws<BusinessException>(() => MasterDataValidator.ValidateSupplierMetrics(30, 0m, 4.5m, -1, 0m));
            Assert.Throws<BusinessException>(() => MasterDataValidator.ValidateVatRate(120m));
            Assert.Throws<BusinessException>(() => MasterDataValidator.ValidateProductMetrics(-1, 5m, 1000m));
            Assert.Throws<BusinessException>(() => MasterDataValidator.ValidateProductMetrics(12, -2m, 1000m));
        }
    }
}
