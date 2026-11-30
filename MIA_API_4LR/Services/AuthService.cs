using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Auth;
using MIA_API_4LR.Models;
using MIA_API_4LR.Repositories;

namespace MIA_API_4LR.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;

    public AuthService(IUserRepository userRepository, ITokenService tokenService)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
    }

    public async Task<Result<AuthResponseDto>> RegisterAsync(RegisterDto dto)
    {
        var email = NormalizeEmail(dto.Email);

        if (await _userRepository.GetByEmailAsync(email) is not null)
        {
            return Result<AuthResponseDto>.Failure(
                ErrorType.Conflict, "Користувач з таким email уже зареєстрований.");
        }

        var user = new User
        {
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = UserRole.User
        };

        var tokens = _tokenService.CreateTokens(user);
        user.RefreshToken = tokens.RefreshToken;
        user.RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt;

        await _userRepository.CreateAsync(user);

        return Result<AuthResponseDto>.Success(tokens);
    }

    public async Task<Result<AuthResponseDto>> LoginAsync(LoginDto dto)
    {
        var user = await _userRepository.GetByEmailAsync(NormalizeEmail(dto.Email));

        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            return Result<AuthResponseDto>.Failure(
                ErrorType.Unauthorized, "Невірний email або пароль.");
        }

        var tokens = _tokenService.CreateTokens(user);
        user.RefreshToken = tokens.RefreshToken;
        user.RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt;

        await _userRepository.UpdateAsync(user);

        return Result<AuthResponseDto>.Success(tokens);
    }

    public async Task<Result<AuthResponseDto>> RefreshAsync(RefreshTokenRequestDto dto)
    {
        var user = await _userRepository.GetByRefreshTokenAsync(dto.RefreshToken);

        if (user is null)
        {
            return Result<AuthResponseDto>.Failure(
                ErrorType.Unauthorized, "Недійсний refresh token.");
        }

        if (user.RefreshTokenExpiresAt is null || user.RefreshTokenExpiresAt < DateTime.UtcNow)
        {
            return Result<AuthResponseDto>.Failure(
                ErrorType.Unauthorized, "Термін дії refresh token минув. Увійдіть повторно.");
        }

        var tokens = _tokenService.CreateTokens(user);
        user.RefreshToken = tokens.RefreshToken;
        user.RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt;

        await _userRepository.UpdateAsync(user);

        return Result<AuthResponseDto>.Success(tokens);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
