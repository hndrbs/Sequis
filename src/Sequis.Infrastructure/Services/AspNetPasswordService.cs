using Microsoft.AspNetCore.Identity;
using Sequis.Application.Interfaces;
using Sequis.Domain;

namespace Sequis.Infrastructure.Services;

public sealed class AspNetPasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _passwordHasher = new();

    public string Hash(User user, string password) =>
        _passwordHasher.HashPassword(user, password);

    public bool Verify(User user, string password) =>
        _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password)
        is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
}
