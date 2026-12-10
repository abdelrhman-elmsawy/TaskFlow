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
    [InlineData("\t\t")]
    public void UpdateClientRequest_RejectsWhitespaceOnlyNameAndCompany(string whitespace)
    {
        var nameRequest = new UpdateClientRequest(whitespace, "Example Ltd", "client@example.com", null, null, null);
        Assert.Contains(Validate(nameRequest), x => x.MemberNames.Contains(nameof(nameRequest.Name)));

        var companyRequest = new UpdateClientRequest("Client One", whitespace, "client@example.com", null, null, null);
        Assert.Contains(Validate(companyRequest), x => x.MemberNames.Contains(nameof(companyRequest.Company)));
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("\t")]
    public void ContactCreateAndUpdate_RejectWhitespaceOnlyName(string whitespace)
    {
        var create = new CreateClientContactRequest(whitespace, "contact@example.com", null, null);
        var update = new UpdateClientContactRequest(whitespace, "contact@example.com", null, null);
        Assert.Contains(Validate(create), x => x.MemberNames.Contains(nameof(create.Name)));
        Assert.Contains(Validate(update), x => x.MemberNames.Contains(nameof(update.Name)));
    }

    [Fact]
    public void ValidClientAndContactNamesRemainAccepted()
    {
        var createClient = new CreateClientRequest("Mary Jane", "Example Ltd", "client@example.com", null, null, null);
        var updateClient = new UpdateClientRequest("Mary Jane", "Example Ltd", "client@example.com", null, null, null);
        var createContact = new CreateClientContactRequest("Mary Jane", "contact@example.com", null, null);
        var updateContact = new UpdateClientContactRequest("Mary Jane", "contact@example.com", null, null);
        Assert.Empty(Validate(createClient));
        Assert.Empty(Validate(updateClient));
        Assert.Empty(Validate(createContact));
        Assert.Empty(Validate(updateContact));
    }

    private static IReadOnlyList<ValidationResult> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results;
    }
}
