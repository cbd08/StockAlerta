using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using StockAlerta.API.Authentication;
using StockAlerta.Application.Interfaces;

namespace StockAlerta.API.Controllers;

public sealed record LoginRequest(
    [Required(ErrorMessage = "Ingresa el correo."), EmailAddress(ErrorMessage = "Correo inválido."), MaxLength(254)] string Email,
    [Required(ErrorMessage = "Ingresa la contraseña."), MaxLength(256)] string Password);

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(IStockStore store, AccountPasswords passwords, JwtTokens tokens, TimeProvider clock)
    : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest input, CancellationToken ct)
    {
        var user = await store.FindUserAsync(input.Email.Trim().ToLowerInvariant(), ct);
        if (!passwords.Verify(user, input.Password) || user is null)
            return Problem(statusCode: 401, title: "Correo o contraseña incorrectos.");

        return Ok(tokens.Issue(user, clock.GetUtcNow()));
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<SessionUser> Me() =>
        Ok(new SessionUser(Guid.Parse(User.FindFirstValue("sub")!),
            User.FindFirstValue("email")!, User.FindFirstValue("role")!));
}
