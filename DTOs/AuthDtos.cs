using System.ComponentModel.DataAnnotations;

namespace HealthCheckApi.DTOs;

// 1. Incoming request for POST /api/auth/register
public record RegisterDto(
    [Required, MaxLength(100)] string FullName,
    [Required, EmailAddress, MaxLength(255)] string Email,
    [Required, MinLength(8)] string Password
);

// 2. Incoming request for POST /api/auth/login
public record LoginDto(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

// 3. Outgoing response (safe fields only—no PasswordHash!)
public record UserResponseDto(
    int Id,
    string FullName,
    string Email,
    string Role,
    DateTime CreatedAt
);

// 4. Outgoing response after login/register
public record AuthResponseDto(
    string Token,
    UserResponseDto User
);