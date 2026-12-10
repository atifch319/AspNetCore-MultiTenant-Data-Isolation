using FluentAssertions;
using MultiTenant.Application.Tenancy;
using MultiTenant.Domain.Enums;
using MultiTenant.Domain.Interfaces;

namespace MultiTenant.UnitTests.Tenancy;

public sealed class InvalidTenantSelectionTests
{
    [Fact]
    public void Fail_closed_when_context_cleared_after_invalid_selection()
    {
        var context = new TenantContext();
        context.Set(Guid.NewGuid(), Guid.NewGuid(), TenantRole.Member);
        // Simulated rejection path: clear trusted context; do not leave a partial tenant id.
        context.Clear();

        context.IsResolved.Should().BeFalse();
        context.TenantId.Should().BeNull();
    }

    [Fact]
    public void Resolution_result_marks_failure_without_unrestricted_fallback()
    {
        var failed = new TenantResolutionResult(false, null, Guid.NewGuid(), "No tenant selection was provided.");
        failed.Succeeded.Should().BeFalse();
        failed.TenantId.Should().BeNull();
        failed.FailureReason.Should().NotBeNullOrWhiteSpace();
    }
}
