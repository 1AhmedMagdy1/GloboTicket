using FluentValidation;
using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Features.Authentication.CustomerRegister;
using GloboTicket.Infrastructure.Persistence;
using GloboTicket.Infrastructure.Persistence.Identity;
using GloboTicket.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Text;

namespace GloboTicket.Infrastructure.Tests.Email;

public class AuthServiceEmailFlowTests
{
    [Fact]
    public async Task RegisterCustomerAsync_CommitsUserAndOutboxMessageTogether()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var userRepository = new Mock<IUserRepository>();
        userRepository
            .Setup(repository => repository.ExistsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var handler = new CustomerRegisterHandler(
            testContext.AuthService,
            new InlineValidator<CustomerRegisterCommand>(),
            userRepository.Object,
            new UnitOfWork(testContext.DbContext));
        var command = RegistrationCommand();

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, await testContext.DbContext.Users.CountAsync());
        Assert.Equal(1, await testContext.DbContext.EmailOutboxMessages.CountAsync());
        Assert.Equal(1, testContext.Outbox.EnqueuedCount);
    }

    [Fact]
    public async Task RegisterCustomerAsync_WhenOutboxWriteFails_RollsBackTheIdentityInsert()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        testContext.Outbox.ThrowOnEnqueue = true;
        var userRepository = new Mock<IUserRepository>();
        userRepository
            .Setup(repository => repository.ExistsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var handler = new CustomerRegisterHandler(
            testContext.AuthService,
            new InlineValidator<CustomerRegisterCommand>(),
            userRepository.Object,
            new UnitOfWork(testContext.DbContext));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(RegistrationCommand(), CancellationToken.None));

        Assert.Equal(0, await testContext.DbContext.Users.CountAsync());
        Assert.Equal(0, await testContext.DbContext.EmailOutboxMessages.CountAsync());
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenSuccessful_RevokesActiveRefreshTokensAndInvalidatesReplay()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var user = await CreateUserAsync(testContext, "ada@example.com");
        testContext.DbContext.RefreshTokens.Add(new RefreshToken
        {
            UserID = user.Id,
            TokenHash = "active-hash",
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(2)
        });
        await testContext.DbContext.SaveChangesAsync();
        var token = EncodeToken(await testContext.UserManager.GeneratePasswordResetTokenAsync(user));

        var result = await testContext.AuthService.ResetPasswordAsync(user.Email!, token, "NewPassword1!", CancellationToken.None);
        await testContext.DbContext.SaveChangesAsync();
        var replay = await testContext.AuthService.ResetPasswordAsync(user.Email!, token, "AnotherPassword1!", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull((await testContext.DbContext.RefreshTokens.SingleAsync()).RevokedAt);
        Assert.True(await testContext.UserManager.CheckPasswordAsync(user, "NewPassword1!"));
        Assert.False(replay.IsSuccess);
        Assert.Equal("INVALID_OR_EXPIRED_TOKEN", replay.Error?.ErrorCode);
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenPasswordViolatesIdentityPolicy_ReturnsValidationFailure()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var user = await CreateUserAsync(testContext, "ada@example.com");
        var token = EncodeToken(await testContext.UserManager.GeneratePasswordResetTokenAsync(user));

        var result = await testContext.AuthService.ResetPasswordAsync(user.Email!, token, "short", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultType.Validation, result.Code);
        Assert.Equal("PASSWORD_POLICY", result.Error?.ErrorCode);
    }

    [Fact]
    public async Task ConfirmationToken_WhenReplayed_ReturnsGenericInvalidOrExpiredResult()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var user = await CreateUserAsync(testContext, "ada@example.com");
        var token = EncodeToken(await testContext.UserManager.GenerateEmailConfirmationTokenAsync(user));

        var first = await testContext.AuthService.ConfirmEmailAsync(user.Email!, token, CancellationToken.None);
        var replay = await testContext.AuthService.ConfirmEmailAsync(user.Email!, token, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.False(replay.IsSuccess);
        Assert.Equal("INVALID_OR_EXPIRED_TOKEN", replay.Error?.ErrorCode);
    }

    [Fact]
    public async Task ConfirmationToken_WhenMalformed_ReturnsGenericInvalidOrExpiredResult()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var user = await CreateUserAsync(testContext, "ada@example.com");

        var result = await testContext.AuthService.ConfirmEmailAsync(user.Email!, "not*a*base64url-token", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("INVALID_OR_EXPIRED_TOKEN", result.Error?.ErrorCode);
        Assert.Contains("invalid or has expired", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConfirmationToken_WhenExpired_ReturnsGenericInvalidOrExpiredResult()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync(TimeSpan.FromMilliseconds(1));
        var user = await CreateUserAsync(testContext, "ada@example.com");
        var token = EncodeToken(await testContext.UserManager.GenerateEmailConfirmationTokenAsync(user));
        await Task.Delay(50);

        var result = await testContext.AuthService.ConfirmEmailAsync(user.Email!, token, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("INVALID_OR_EXPIRED_TOKEN", result.Error?.ErrorCode);
    }

    [Fact]
    public async Task AnonymousEmailRequests_ForUnknownAccountReturnTheSameAcceptedResultWithoutQueueing()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();

        var resend = await testContext.AuthService.RequestEmailConfirmationAsync("missing@example.com", CancellationToken.None);
        var reset = await testContext.AuthService.RequestPasswordResetAsync("missing@example.com", CancellationToken.None);

        Assert.True(resend.IsSuccess);
        Assert.True(reset.IsSuccess);
        Assert.Equal(ResultType.Accepted, resend.Code);
        Assert.Equal(ResultType.Accepted, reset.Code);
        Assert.Equal(0, testContext.Outbox.EnqueuedCount);
    }

    [Fact]
    public async Task EmailRequests_ForEligibleAccountQueueMessagesAndRemainAccepted()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var user = await CreateUserAsync(testContext, "ada@example.com");

        var firstConfirmation = await testContext.AuthService.RequestEmailConfirmationAsync(user.Email!, CancellationToken.None);
        var secondConfirmation = await testContext.AuthService.RequestEmailConfirmationAsync(user.Email!, CancellationToken.None);
        var reset = await testContext.AuthService.RequestPasswordResetAsync(user.Email!, CancellationToken.None);

        Assert.Equal(ResultType.Accepted, firstConfirmation.Code);
        Assert.Equal(ResultType.Accepted, secondConfirmation.Code);
        Assert.Equal(ResultType.Accepted, reset.Code);
        Assert.Equal(3, testContext.Outbox.EnqueuedCount);
        await testContext.DbContext.SaveChangesAsync();
        Assert.Equal(3, await testContext.DbContext.EmailOutboxMessages.CountAsync());
    }

    [Fact]
    public async Task GetUserByEmailAsync_ReturnsEmailConfirmationStateForLoginChecks()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var user = await CreateUserAsync(testContext, "ada@example.com");
        user.EmailConfirmed = true;
        await testContext.DbContext.SaveChangesAsync();

        var result = await testContext.UserRepository.GetUserByEmailAsync(user.Email!, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Data!.IsEmailConfirmed);
    }

    private static CustomerRegisterCommand RegistrationCommand() => new()
    {
        FirstName = "Ada",
        LastName = "Lovelace",
        Email = "ada@example.com",
        Password = "ValidPass1!"
    };

    private static string EncodeToken(string token) =>
        WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    private static async Task<ApplicationUser> CreateUserAsync(EmailFlowTestContext testContext, string email)
    {
        var user = new ApplicationUser
        {
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = email,
            UserName = email,
            CreatedAt = DateTimeOffset.UtcNow
        };
        var result = await testContext.UserManager.CreateAsync(user, "ValidPass1!");
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Description)));
        return user;
    }
}
