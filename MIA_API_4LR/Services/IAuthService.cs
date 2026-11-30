using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Auth;

namespace MIA_API_4LR.Services;

public interface IAuthService
{
    Task<Result<AuthResponseDto>> RegisterAsync(RegisterDto dto);

    Task<Result<AuthResponseDto>> LoginAsync(LoginDto dto);

    Task<Result<AuthResponseDto>> RefreshAsync(RefreshTokenRequestDto dto);
}
