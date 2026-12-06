using System;
using System.Collections.Generic;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using IdentityService.Models;
using IdentityService.Services;
using OrderService.Services;
using Xunit;

namespace ERP.UnitTests
{
    /// <summary>
    /// Unit tests cho ERP ELITE V10.0 (ERP-SPEC-004 / IMP-BIZ-001):
    /// - Deferred Reserve chỉ áp dụng cho kênh WEB (giữ nguyên 100% POS / POS_FORMULA).
    /// - Máy trạng thái PENDING_CONFIRMATION -> CONFIRMED / CANCELLED -> SHIPPED -> COMPLETED.
    /// - Customer Self-Service Zero-IDOR & chỉ cho hủy khi PENDING_CONFIRMATION.
    /// - Validation đăng ký tài khoản khách hàng & HTTP 409 ConflictException.
    /// </summary>
    public class V10StorefrontOrderWorkflowTests
    {
        [Theory]
        [InlineData("WEB", "SALE", true)]
        [InlineData("web", "TRADE_IN", true)]
        [InlineData("WEB", "BUYBACK", false)]
        [InlineData("POS", "SALE", false)]
        [InlineData("POS_FORMULA", "SALE", false)]
        [InlineData("POS_FORMULA", "TRADE_IN", false)]
        public void V10_01_IsDeferredReserveChannel_OnlyAppliesToWebNonBuyback(string channel, string txnType, bool expected)
        {
            Assert.Equal(expected, OrderDomainRules.IsDeferredReserveChannel(channel, txnType));
        }

        [Theory]
        [InlineData("PENDING_CONFIRMATION", "CONFIRMED", true)]
        [InlineData("PENDING_CONFIRMATION", "CANCELLED", true)]
        [InlineData("PENDING_CONFIRMATION", "SHIPPED", false)]
        [InlineData("PENDING_CONFIRMATION", "COMPLETED", false)]
        [InlineData("CONFIRMED", "SHIPPED", true)]
        [InlineData("CONFIRMED", "COMPLETED", true)]
        [InlineData("SHIPPED", "COMPLETED", true)]
        public void V10_02_OrderStateMachine_EnforcesPendingConfirmationTransitions(string from, string to, bool expected)
        {
            Assert.Equal(expected, OrderDomainRules.CanTransitionOrder(from, to));
        }

        [Theory]
        [InlineData("PENDING_CONFIRMATION", true)]
        [InlineData("pending_confirmation", true)]
        [InlineData("RESERVED", false)]
        [InlineData("CONFIRMED", false)]
        [InlineData("SHIPPED", false)]
        [InlineData("COMPLETED", false)]
        [InlineData("CANCELLED", false)]
        public void V10_03_CanCustomerCancelOrder_OnlyAllowedWhilePendingConfirmation(string status, bool expected)
        {
            Assert.Equal(expected, OrderDomainRules.CanCustomerCancelOrder(status));
        }

        [Theory]
        [InlineData("PENDING_CONFIRMATION", false)]
        [InlineData("PENDING_RESERVE", false)]
        [InlineData("RESERVED", true)]
        [InlineData("CONFIRMED", true)]
        public void V10_04_RequiresInventoryReleaseOnCancel_SkipsReleaseForDeferredWebOrder(string status, bool expectedRelease)
        {
            Assert.Equal(expectedRelease, OrderDomainRules.RequiresInventoryReleaseOnCancel(status));
        }

        [Fact]
        public void V10_05_IsOrderOwnedByCustomer_EnforcesZeroIdorFailClosed()
        {
            var orgA = Guid.Parse("60000000-0000-0000-0000-000000000002");
            var orgB = Guid.Parse("60000000-0000-0000-0000-000000000008");
            var detail = new
            {
                order = (IDictionary<string, object>)new Dictionary<string, object>
                {
                    ["OrganizationId"] = orgA,
                    ["CustomerRef"] = "0909123456"
                }
            };

            Assert.True(OrderAppService.IsOrderOwnedByCustomer(detail, orgA, "0909123456"));
            Assert.True(OrderAppService.IsOrderOwnedByCustomer(detail, orgA, "  0909123456  "));
            Assert.False(OrderAppService.IsOrderOwnedByCustomer(detail, orgA, "0988777666")); // Khác khách
            Assert.False(OrderAppService.IsOrderOwnedByCustomer(detail, orgB, "0909123456")); // Khác cửa hàng
            Assert.False(OrderAppService.IsOrderOwnedByCustomer(detail, Guid.Empty, "0909123456"));
            Assert.False(OrderAppService.IsOrderOwnedByCustomer(null, orgA, "0909123456"));
        }

        [Fact]
        public void V10_06_ValidateCustomerRegistrationInput_NormalizesPhoneAndDefaultsUsername()
        {
            var req = new RegisterCustomerRequest
            {
                FullName = "  Nguyễn Minh Quân  ",
                Phone = "0909-123 456",
                Username = "",
                Email = " quan@example.com ",
                Password = "Password123"
            };

            var (fullName, phone, username, email) = AuthService.ValidateCustomerRegistrationInput(req);

            Assert.Equal("Nguyễn Minh Quân", fullName);
            Assert.Equal("0909123456", phone);
            Assert.Equal("0909123456", username);
            Assert.Equal("quan@example.com", email);
        }

        [Theory]
        [InlineData("A", "0909123456", "Password123", null)]          // Tên quá ngắn
        [InlineData("Nguyễn An", "090912", "Password123", null)]      // SĐT < 10 số
        [InlineData("Nguyễn An", "0909123456", "short1", null)]       // Mật khẩu < 8 ký tự
        [InlineData("Nguyễn An", "0909123456", "onlyletters", null)]  // Mật khẩu thiếu số
        [InlineData("Nguyễn An", "0909123456", "12345678", null)]     // Mật khẩu thiếu chữ
        [InlineData("Nguyễn An", "0909123456", "Password123", "bad-email")] // Email sai định dạng
        public void V10_07_ValidateCustomerRegistrationInput_RejectsInvalidInputs(
            string fullName,
            string phone,
            string password,
            string? email)
        {
            var req = new RegisterCustomerRequest
            {
                FullName = fullName,
                Phone = phone,
                Password = password,
                Email = email
            };

            Assert.Throws<BusinessException>(() => AuthService.ValidateCustomerRegistrationInput(req));
        }

        [Fact]
        public void V10_08_ConflictException_ReturnsHttp409Conflict()
        {
            var ex = new ConflictException("Số điện thoại này đã được đăng ký.");
            Assert.Equal(409, ex.StatusCode);
            Assert.Equal(ErrorCodes.Conflict, ex.ErrorCode);
        }

        [Theory]
        [InlineData("PENDING_CONFIRMATION", false)] // DEF-V10-001: Chặn thu tiền đơn chưa xác nhận / chưa giữ kho
        [InlineData("pending_confirmation", false)]
        [InlineData("PENDING_RESERVE", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        [InlineData("RESERVED", true)]
        [InlineData("CONFIRMED", true)]
        [InlineData("PARTIAL_SHIPPED", true)]
        [InlineData("SHIPPED", true)]
        [InlineData("COMPLETED", true)]
        [InlineData("CANCELLED", true)]             // Giữ nhánh late webhook -> PAID_OUT_OF_STOCK
        public void V10_09_CanRecordPaymentForOrderStatus_BlocksPendingConfirmation(string? status, bool expectedAllowed)
        {
            Assert.Equal(expectedAllowed, OrderDomainRules.CanRecordPaymentForOrderStatus(status));
        }
    }
}
