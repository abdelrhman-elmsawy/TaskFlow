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

    [Fact]
    public void ClientRequests_RejectValuesBeyondDeclaredMaximumLengths()
    {
        var request = new CreateClientRequest(
            new string('n', 161), new string('c', 181), "client@example.com",
            new string('p', 41), new string('j', 121), new string('x', 4001));

        var errors = Validate(request);
        Assert.Contains(errors, x => x.MemberNames.Contains(nameof(request.Name)));
        Assert.Contains(errors, x => x.MemberNames.Contains(nameof(request.Company)));
        Assert.Contains(errors, x => x.MemberNames.Contains(nameof(request.Phone)));
        Assert.Contains(errors, x => x.MemberNames.Contains(nameof(request.JobTitle)));
        Assert.Contains(errors, x => x.MemberNames.Contains(nameof(request.Notes)));
    }

    [Fact]
    public void ContactRequests_RejectValuesBeyondDeclaredMaximumLengths()
    {
        var request = new CreateClientContactRequest(
            new string('n', 161), "contact@example.com",
            new string('p', 41), new string('j', 121));

        var errors = Validate(request);
        Assert.Contains(errors, x => x.MemberNames.Contains(nameof(request.Name)));
        Assert.Contains(errors, x => x.MemberNames.Contains(nameof(request.Phone)));
        Assert.Contains(errors, x => x.MemberNames.Contains(nameof(request.JobTitle)));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("client@")]
    public void ClientAndContactRequests_RejectMalformedEmailAddresses(string email)
    {
        var client = new CreateClientRequest("Client One", "Example Ltd", email, null, null, null);
        var contact = new CreateClientContactRequest("Contact One", email, null, null);

        Assert.Contains(Validate(client), x => x.MemberNames.Contains(nameof(client.Email)));
        Assert.Contains(Validate(contact), x => x.MemberNames.Contains(nameof(contact.Email)));
    }

    [Theory]
    [InlineData("Corporate")]
    [InlineData("partner")]
    [InlineData("")]
    public void ClientRequests_RejectUnsupportedRelationshipValues(string relationship)
    {
        var create = new CreateClientRequest("Client One", "Example Ltd", "client@example.com", null, null, null, relationship);
        var update = new UpdateClientRequest("Client One", "Example Ltd", "client@example.com", null, null, null, relationship);

        Assert.Contains(Validate(create), x => x.MemberNames.Contains(nameof(create.Relationship)));
        Assert.Contains(Validate(update), x => x.MemberNames.Contains(nameof(update.Relationship)));
    }

    private static IReadOnlyList<ValidationResult> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results;
    }
}
