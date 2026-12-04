using ICEComputer.API.DTOs;
using ICEComputer.API.Identity;
using ICEComputer.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ICEComputer.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly IPasswordResetService _passwordResetService;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IConfiguration configuration,
        IPasswordResetService passwordResetService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _configuration = configuration;
        _passwordResetService = passwordResetService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Mobile) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                message = "Mobile number and password are required."
            });
        }

        var user = await _userManager.FindByNameAsync(request.Mobile);

        if (user == null || !user.IsActive)
        {
            return Unauthorized(new
            {
                message = "Invalid mobile number or password."
            });
        }

        var passwordValid = await _userManager.CheckPasswordAsync(
            user, request.Password);

        if (!passwordValid)
        {
            return Unauthorized(new
            {
                message = "Invalid mobile number or password."
            });
        }

        var roles = await _userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.MobilePhone, user.PhoneNumber ?? ""),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                _configuration["Jwt:Key"]!));

        var credentials = new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials
        );

        return Ok(new
        {
            message = "Login successful.",
            token = new JwtSecurityTokenHandler().WriteToken(token),
            expiresAt = token.ValidTo,
            user = new
            {
                user.Id,
                user.FullName,
                mobile = user.PhoneNumber,
                roles,
                mustChangePassword = user.MustChangePassword
            }
        });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordCustomRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CurrentPassword) ||
            string.IsNullOrWhiteSpace(request.NewPassword) ||
            string.IsNullOrWhiteSpace(request.ConfirmNewPassword))
        {
            return BadRequest(new
            {
                message = "Current password, new password, and confirmation are required."
            });
        }

        if (request.NewPassword != request.ConfirmNewPassword)
        {
            return BadRequest(new
            {
                message = "New password and confirmation do not match."
            });
        }

        if (request.CurrentPassword == request.NewPassword)
        {
            return BadRequest(new
            {
                message = "New password must be different from your temporary password."
            });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { message = "Invalid user session." });
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null || !user.IsActive)
        {
            return Unauthorized(new { message = "User account not found or inactive." });
        }

        var result = await _userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = string.Join(" ", result.Errors.Select(e => e.Description))
            });
        }

        if (user.MustChangePassword)
        {
            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);
        }

        return Ok(new
        {
            message = "Password changed successfully."
        });
    }

    [HttpPost("forgot-password/send-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> SendForgotPasswordOtp(
        [FromBody] SendPasswordResetOtpRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _passwordResetService.SendOtpAsync(
            request.Mobile,
            cancellationToken);

        return StatusCode(
            result.StatusCode,
            result.Payload ?? new { message = result.Message });
    }

    [HttpPost("forgot-password/verify-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyForgotPasswordOtp(
        [FromBody] VerifyPasswordResetOtpRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _passwordResetService.VerifyOtpAsync(
            request.Mobile,
            request.Otp,
            cancellationToken);

        return StatusCode(
            result.StatusCode,
            result.Payload ?? new { message = result.Message });
    }

    [HttpPost("forgot-password/reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPasswordWithOtp(
        [FromBody] ResetPasswordWithOtpRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _passwordResetService.ResetPasswordAsync(
            request.Mobile,
            request.ResetToken,
            request.NewPassword,
            request.ConfirmPassword,
            cancellationToken);

        return StatusCode(
            result.StatusCode,
            result.Payload ?? new { message = result.Message });
    }
    [HttpPost("register")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) ||
            string.IsNullOrWhiteSpace(request.Mobile) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                message = "All fields are required."
            });
        }

        if (request.Mobile.Length != 10 ||
            !request.Mobile.All(char.IsDigit))
        {
            return BadRequest(new
            {
                message = "Enter a valid 10-digit mobile number."
            });
        }

        if (request.Password != request.ConfirmPassword)
        {
            return BadRequest(new
            {
                message = "Passwords do not match."
            });
        }

        var existingUser = await _userManager.FindByNameAsync(
            request.Mobile);

        if (existingUser != null)
        {
            return BadRequest(new
            {
                message = "Mobile number is already registered."
            });
        }

        var user = new ApplicationUser
        {
            UserName = request.Mobile,
            PhoneNumber = request.Mobile,
            FullName = request.FullName.Trim(),
            IsActive = true
        };

        var result = await _userManager.CreateAsync(
            user, request.Password);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(e => e.Description)
            });
        }

        var roleResult = await _userManager.AddToRoleAsync(
            user, RoleConstants.Student);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            return BadRequest(new
            {
                message = "Unable to assign Student role."
            });
        }

        return Ok(new
        {
            message = "Registration successful.",
            user = new
            {
                user.Id,
                user.FullName,
                mobile = user.PhoneNumber,
                role = RoleConstants.Student
            }
        });
    }

}

public class LoginRequest
{
    public string Mobile { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}

public class RegisterRequest
{
    public string FullName { get; set; } = string.Empty;

    public string Mobile { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ChangePasswordCustomRequest
{
    public string CurrentPassword { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;

    public string ConfirmNewPassword { get; set; } = string.Empty;
}

