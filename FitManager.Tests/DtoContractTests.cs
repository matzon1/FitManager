using System.Text.Json;
using FitManager.API.DTOs;
using Xunit;

namespace FitManager.Tests;

public class DtoContractTests
{
    [Fact]
    public void MembershipStatus_UsesTheJsonNamesTheFrontendReads()
    {
        // JsonSerializerDefaults.Web = camelCase, the same as ASP.NET Core
        var json = JsonSerializer.Serialize(
            new MemberMembershipStatusDto("Active", null, 2, "Monthly"),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"lastPlanId\":2", json);
        Assert.Contains("\"lastPlanName\":\"Monthly\"", json);
    }
}