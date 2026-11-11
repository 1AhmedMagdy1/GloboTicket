using FluentValidation;
using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Contracts.Services;
using GloboTicket.Application.Features.Authentication.CustomerRegister;
using Moq;

namespace GloboTicket.Infrastructure.Tests.Authentication;

public class CustomerRegisterHandlerTests
{
    [Fact]
    public void FailureResult_PreservesItsError()
    {
        var error = new ErrorResult("INVALID", "Invalid input");

        var result = Result<bool>.Failure(false, ResultType.Validation, "Invalid input", error);

        Assert.Same(error, result.Error);
    }

    [Fact]
    public async Task Handle_WhenRegistrationAndConfirmationEmailAreQueued_CommitsTheirTransaction()
    {
        var command = new CustomerRegisterCommand
        {
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = "ada@example.com",
            Password = "ValidPass1!"
        };
        var authService = new Mock<IAuthService>();
        authService
            .Setup(service => service.RegisterCustomerAsync(command, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true, ResultType.Created));
        var userRepository = new Mock<IUserRepository>();
        userRepository
            .Setup(repository => repository.ExistsByEmailAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var unitOfWork = new Mock<IUnitOfWork>();
        var validator = new InlineValidator<CustomerRegisterCommand>();
        var handler = new CustomerRegisterHandler(authService.Object, validator, userRepository.Object, unitOfWork.Object);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        unitOfWork.Verify(work => work.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(work => work.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(work => work.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenRegistrationFails_RollsBackItsTransaction()
    {
        var command = new CustomerRegisterCommand
        {
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = "ada@example.com",
            Password = "ValidPass1!"
        };
        var authService = new Mock<IAuthService>();
        authService
            .Setup(service => service.RegisterCustomerAsync(command, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Failure(false, ResultType.Validation, "Registration failed"));
        var userRepository = new Mock<IUserRepository>();
        userRepository
            .Setup(repository => repository.ExistsByEmailAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var unitOfWork = new Mock<IUnitOfWork>();
        var handler = new CustomerRegisterHandler(
            authService.Object,
            new InlineValidator<CustomerRegisterCommand>(),
            userRepository.Object,
            unitOfWork.Object);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        unitOfWork.Verify(work => work.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(work => work.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(work => work.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
