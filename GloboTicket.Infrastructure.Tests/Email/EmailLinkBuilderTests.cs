using System.Reflection;
using System.Text;
using GloboTicket.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.WebUtilities;

namespace GloboTicket.Infrastructure.Tests.Email;

public class EmailLinkBuilderTests
{
    [Theory]
    [InlineData("confirm-email", "BuildConfirmationLink")]
    [InlineData("reset-password", "BuildPasswordResetLink")]
    public void BuildEmailLink_EncodesTokenAsBase64Url(string route, string methodName)
    {
        var assembly = typeof(UserRepository).Assembly;
        var optionsType = assembly.GetType("GloboTicket.Infrastructure.Email.EmailClientOptions");
        var builderType = assembly.GetType("GloboTicket.Infrastructure.Email.EmailLinkBuilder");
        Assert.NotNull(optionsType);
        Assert.NotNull(builderType);

        var options = Activator.CreateInstance(optionsType)!;
        optionsType.GetProperty("BaseUrl")!.SetValue(options, "https://client.example");
        var builder = Activator.CreateInstance(builderType, options)!;
        var buildMethod = builderType.GetMethod(methodName, [typeof(string), typeof(string)])!;
        var link = (string)buildMethod.Invoke(builder, ["ada+test@example.com", "a+/b==&c"] )!;

        var uri = new Uri(link);
        var query = QueryHelpers.ParseQuery(uri.Query);
        Assert.Equal($"https://client.example/{route}", uri.GetLeftPart(UriPartial.Path));
        Assert.Equal("ada+test@example.com", query["email"]);
        var encodedToken = query["token"].ToString();
        Assert.DoesNotContain("+", encodedToken);
        Assert.DoesNotContain("/", encodedToken);
        Assert.DoesNotContain("=", encodedToken);
        Assert.Equal("a+/b==&c", Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encodedToken)));
    }
}
