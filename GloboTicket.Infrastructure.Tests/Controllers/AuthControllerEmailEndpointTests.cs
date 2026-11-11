using GloboTicket.API.Controllers;
using GloboTicket.Application.Common;
using GloboTicket.Application.Features.Authentication.ForgotPassword;
using GloboTicket.Application.Features.Authentication.ResendConfirmation;
using MediatR;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace GloboTicket.Infrastructure.Tests.Controllers;

public class AuthControllerEmailEndpointTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ResendConfirmation_AlwaysReturnsAccepted(bool commandSucceeds)
    {
        var result = commandSucceeds
            ? Result<bool>.Success(true, ResultType.Accepted)
            : Result<bool>.Failure(false, ResultType.InternalServerError, "Internal failure");
        var sender = new Mock<ISender>();
        sender.Setup(service => service.Send(It.IsAny<ResendConfirmationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        var controller = new AuthController(sender.Object);

        var response = await controller.ResendConfirmation(new ResendConfirmationCommand { Email = "ada@example.com" }, CancellationToken.None);

        Assert.IsType<AcceptedResult>(response);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ForgotPassword_AlwaysReturnsAccepted(bool commandSucceeds)
    {
        var result = commandSucceeds
            ? Result<bool>.Success(true, ResultType.Accepted)
            : Result<bool>.Failure(false, ResultType.InternalServerError, "Internal failure");
        var sender = new Mock<ISender>();
        sender.Setup(service => service.Send(It.IsAny<ForgotPasswordCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        var controller = new AuthController(sender.Object);

        var response = await controller.ForgotPassword(new ForgotPasswordCommand { Email = "ada@example.com" }, CancellationToken.None);

        Assert.IsType<AcceptedResult>(response);
    }

    [Theory]
    [InlineData("ConfirmEmail", "confirm-email")]
    [InlineData("ResendConfirmation", "resend-confirmation")]
    [InlineData("ForgotPassword", "forgot-password")]
    [InlineData("ResetPassword", "reset-password")]
    public void EmailEndpoints_ArePostAndRateLimited(string methodName, string route)
    {
        var method = typeof(AuthController).GetMethod(methodName)!;
        var httpPost = method.GetCustomAttributes(typeof(HttpPostAttribute), inherit: true)
            .Cast<HttpPostAttribute>()
            .Single();

        Assert.Equal(route, httpPost.Template);
        Assert.NotNull(method.GetCustomAttributes(typeof(EnableRateLimitingAttribute), inherit: true).SingleOrDefault());
    }
}
