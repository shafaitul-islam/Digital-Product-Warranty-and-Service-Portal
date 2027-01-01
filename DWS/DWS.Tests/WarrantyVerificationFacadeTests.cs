// Purpose: Checks warranty verification rules without a live SQL Server.
using DWS.DataAccess.Context;
using DWS.Entities.Enums;
using DWS.Entities.Models;
using DWS.Facade.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DWS.Tests;

public sealed class WarrantyVerificationFacadeTests
{
    [Fact]
    public async Task VerifyAsync_ReturnsProductDetails_WhenWarrantyIsValid()
    {
        var today = DateTime.UtcNow.Date;
        await using var context = await CreateContextAsync(
            isActive: true,
            registrationStatus: RegistrationStatus.Approved,
            startDate: today.AddDays(-5),
            endDate: today.AddDays(30));

        var result = await new WarrantyVerificationFacade(context)
            .VerifyAsync(TestToken);

        Assert.NotNull(result);
        Assert.True(result.IsValid);
        Assert.Equal("Valid", result.Status);
        Assert.Equal("Test Brand", result.BrandName);
        Assert.Equal("Test Product", result.ProductName);
        Assert.Equal("MODEL-100", result.ModelNumber);
        Assert.Equal("SERIAL-100", result.SerialNumber);
        Assert.Equal(12, result.DurationInMonths);
    }

    [Fact]
    public async Task VerifyAsync_AcceptsUppercaseToken()
    {
        var today = DateTime.UtcNow.Date;
        await using var context = await CreateContextAsync(
            isActive: true,
            registrationStatus: RegistrationStatus.Approved,
            startDate: today.AddDays(-1),
            endDate: today.AddDays(30));

        var result = await new WarrantyVerificationFacade(context)
            .VerifyAsync(TestToken.ToUpperInvariant());

        Assert.NotNull(result);
        Assert.True(result.IsValid);
        Assert.Equal("Valid", result.Status);
    }

    [Fact]
    public async Task VerifyAsync_ReturnsDisabled_WhenWarrantyIsInactive()
    {
        var today = DateTime.UtcNow.Date;
        await using var context = await CreateContextAsync(
            isActive: false,
            registrationStatus: RegistrationStatus.Approved,
            startDate: today.AddDays(-1),
            endDate: today.AddDays(30));

        var result = await new WarrantyVerificationFacade(context)
            .VerifyAsync(TestToken);

        Assert.NotNull(result);
        Assert.False(result.IsValid);
        Assert.Equal("Disabled", result.Status);
    }

    [Fact]
    public async Task VerifyAsync_ReturnsRegistrationNotApproved_WhenRegistrationIsPending()
    {
        var today = DateTime.UtcNow.Date;
        await using var context = await CreateContextAsync(
            isActive: true,
            registrationStatus: RegistrationStatus.Pending,
            startDate: today.AddDays(-1),
            endDate: today.AddDays(30));

        var result = await new WarrantyVerificationFacade(context)
            .VerifyAsync(TestToken);

        Assert.NotNull(result);
        Assert.False(result.IsValid);
        Assert.Equal("Registration not approved", result.Status);
    }

    [Fact]
    public async Task VerifyAsync_ReturnsNotYetActive_WhenStartDateIsInFuture()
    {
        var today = DateTime.UtcNow.Date;
        await using var context = await CreateContextAsync(
            isActive: true,
            registrationStatus: RegistrationStatus.Approved,
            startDate: today.AddDays(1),
            endDate: today.AddDays(31));

        var result = await new WarrantyVerificationFacade(context)
            .VerifyAsync(TestToken);

        Assert.NotNull(result);
        Assert.False(result.IsValid);
        Assert.Equal("Not yet active", result.Status);
    }

    [Fact]
    public async Task VerifyAsync_ReturnsExpired_WhenEndDateIsInPast()
    {
        var today = DateTime.UtcNow.Date;
        await using var context = await CreateContextAsync(
            isActive: true,
            registrationStatus: RegistrationStatus.Approved,
            startDate: today.AddDays(-31),
            endDate: today.AddDays(-1));

        var result = await new WarrantyVerificationFacade(context)
            .VerifyAsync(TestToken);

        Assert.NotNull(result);
        Assert.False(result.IsValid);
        Assert.Equal("Expired", result.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-token")]
    [InlineData("0000000000000000000000000000000")]
    public async Task VerifyAsync_ReturnsNull_WhenTokenFormatIsInvalid(string token)
    {
        await using var context = await CreateContextAsync(
            isActive: true,
            registrationStatus: RegistrationStatus.Approved,
            startDate: DateTime.UtcNow.Date,
            endDate: DateTime.UtcNow.Date.AddDays(30));

        var result = await new WarrantyVerificationFacade(context)
            .VerifyAsync(token);

        Assert.Null(result);
    }

    [Fact]
    public async Task VerifyAsync_ReturnsNull_WhenTokenDoesNotExist()
    {
        await using var context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);

        var result = await new WarrantyVerificationFacade(context)
            .VerifyAsync(Guid.NewGuid().ToString("N"));

        Assert.Null(result);
    }

    private const string TestToken = "abcdefabcdefabcdefabcdefabcdefab";

    // Creates a small in-memory database for each test.
    private static async Task<ApplicationDbContext> CreateContextAsync(
        bool isActive,
        RegistrationStatus registrationStatus,
        DateTime startDate,
        DateTime endDate)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);

        var brand = new Brand
        {
            BrandId = 1,
            Name = "Test Brand"
        };

        var category = new Category
        {
            CategoryId = 1,
            Name = "Test Category"
        };

        var product = new Product
        {
            ProductId = 1,
            Name = "Test Product",
            ModelNumber = "MODEL-100",
            BrandId = brand.BrandId,
            CategoryId = category.CategoryId,
            Brand = brand,
            Category = category,
            Price = 100
        };

        var customer = new ApplicationUser
        {
            Id = 1,
            UserName = "customer@example.com",
            NormalizedUserName = "CUSTOMER@EXAMPLE.COM",
            Email = "customer@example.com",
            NormalizedEmail = "CUSTOMER@EXAMPLE.COM",
            FullName = "Test Customer"
        };

        var registration = new ProductRegistration
        {
            ProductRegistrationId = 1,
            ProductId = product.ProductId,
            Product = product,
            CustomerId = customer.Id,
            Customer = customer,
            SerialNumber = "SERIAL-100",
            PurchaseDate = DateTime.UtcNow.Date.AddDays(-10),
            Status = registrationStatus
        };

        var warranty = new Warranty
        {
            WarrantyId = 1,
            ProductRegistrationId = registration.ProductRegistrationId,
            ProductRegistration = registration,
            StartDate = startDate.Date,
            EndDate = endDate.Date,
            DurationInMonths = 12,
            QrCodeToken = TestToken,
            IsActive = isActive
        };

        context.Warranties.Add(warranty);
        await context.SaveChangesAsync();

        return context;
    }
}
