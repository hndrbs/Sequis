namespace Sequis.Application.Exceptions;

public sealed class DuplicateUserNameException()
    : Exception("An account with that user name already exists.");

public sealed class InvalidCredentialsException()
    : Exception("The user name or password is incorrect.");

public sealed class InvalidRefreshTokenException()
    : Exception("The refresh token is invalid or expired.");
