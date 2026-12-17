using Api.Contracts;
using Domain;

namespace Api.Security;

public interface ITokenService
{
    AuthResponse CreateToken(AppUser user);
}