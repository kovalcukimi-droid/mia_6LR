using MIA_API_4LR.DTOs.Auth;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.Services;

public interface ITokenService
{

    AuthResponseDto CreateTokens(User user);
}
