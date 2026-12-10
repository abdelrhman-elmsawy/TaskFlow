using System.ComponentModel.DataAnnotations;
using TaskFlow.Api.Modules.Clients.DTOs;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientRequestValidationTests
{
    [Theory]
    [InlineData("   ")]
    [InlineData("\t\t")]
    public void CreateClientRequest_RejectsWhitespaceOnlyNameAndCompany(string whitespace)
    {
        var request = new CreateClientRequest(whitespace, "Example Ltd", "client@example.com", null, null, null);
        Assert.Contains(Validate(request), x => x.MemberNames.Contains(nameof(request.Name)));

        var companyRequest = new CreateClientRequest("Client One", whitespace, "client@example.com", null, null, null);
        Assert.Contains(Validate(companyRequest), x => x.MemberNames.Contains(nameof(companyRequest.Company)));
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("\t")]
    public void ContactRequest_RejectsWhitespaceOnlyName(string whitespace)
    {
        var request = new CreateClientContactRequest(whitespace, "contact@example.com", null, null);
        Assert.Contains(Validate(request), x => x.MemberNames.Contains(nameof(request.Name)));
    }

    [Fact]
    public void ValidClientAndContactNamesRemainAccepted()
    {
        var client = new CreateClientRequest("Mary Jane", "Example Ltd", "client@example.com", null, null, null);
        var contact = new CreateClientContactRequest("Mary Jane", "contact@example.com", null, null);
        Assert.Empty(Validate(client));
        Assert.Empty(Validate(contact));
    }

    private static IReadOnlyList<ValidationResult> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results;
    }
}
