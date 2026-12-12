using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Nahda.Infrastructure.Persistence;
using Xunit;

namespace Nahda.Tests;

public sealed class PersistenceModelTests
{
    private static NahdaDbContext CreateContext() => new(
        new DbContextOptionsBuilder<NahdaDbContext>()
            .UseSqlServer("Server=(local);Database=nahda-model-tests;Trusted_Connection=True;TrustServerCertificate=True")
            .Options);

    [Fact]
    public void Model_contains_all_phase_zero_business_entities()
    {
        using var context = CreateContext();
        var expected = new[]
        {
            "UserProfile", "GuardianProfile", "City", "IdentityDocument", "ProfileReview",
            "CovenantVersion", "CovenantAcceptance", "SubscriptionPlan", "Subscription",
            "PaymentSettings", "PaymentSubmission", "PaymentReview", "ContactRequest",
            "Notification", "AuditLog", "AdminAction", "Report", "RefreshToken", "PlatformSetting"
        };

        var actual = context.Model.GetEntityTypes()
            .Select(entity => entity.ClrType.Name)
            .ToHashSet(StringComparer.Ordinal);

        expected.All(actual.Contains).Should().BeTrue();
    }

    [Fact]
    public void Critical_uniqueness_and_money_precision_are_configured()
    {
        using var context = CreateContext();
        var user = context.Model.FindEntityType(typeof(Nahda.Infrastructure.Identity.ApplicationUser))!;
        var phoneIndex = user.GetIndexes().Single(index => index.Properties.Any(property => property.Name == "NormalizedPhoneNumber"));
        phoneIndex.IsUnique.Should().BeTrue();

        var payment = context.Model.FindEntityType(typeof(Nahda.Domain.Entities.PaymentSubmission))!;
        payment.FindProperty(nameof(Nahda.Domain.Entities.PaymentSubmission.AmountLYD))!
            .GetPrecision().Should().Be(18);
        payment.FindProperty(nameof(Nahda.Domain.Entities.PaymentSubmission.AmountLYD))!
            .GetScale().Should().Be(2);

        var currentIdentityIndex = context.Model.FindEntityType(typeof(Nahda.Domain.Entities.IdentityDocument))!
            .GetIndexes().Single(index => index.GetFilter() == "[IsCurrent] = 1");
        currentIdentityIndex.IsUnique.Should().BeTrue();
    }
}
