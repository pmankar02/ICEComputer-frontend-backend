using ICEComputer.API.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;

namespace ICEComputer.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleConstants.SuperAdmin)]
public class UserManagementController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserManagementController(
        UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    // Create Admin/Staff or Faculty account
    [HttpPost("create-user")]
    public async Task<IActionResult> CreateUser(
        CreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) ||
            string.IsNullOrWhiteSpace(request.Mobile) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.Role))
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

        var allowedRoles = new[]
        {
            RoleConstants.AdminStaff,
            RoleConstants.Faculty
        };

        if (!allowedRoles.Contains(request.Role))
        {
            return BadRequest(new
            {
                message = "Only AdminStaff and Faculty accounts can be created."
            });
        }

        var existingUser = await _userManager
            .FindByNameAsync(request.Mobile);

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
            user, request.Role);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            return BadRequest(new
            {
                message = "Unable to assign role."
            });
        }

        return Ok(new
        {
            message = "User created successfully.",
            user = new
            {
                user.Id,
                user.FullName,
                mobile = user.PhoneNumber,
                role = request.Role
            }
        });
    }
    // Get all users
    [HttpGet("users")]
    public async Task<IActionResult> GetAllUsers()
    {
        var users = _userManager.Users.ToList();

        var result = new List<object>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);

            result.Add(new
            {
                user.Id,
                user.FullName,
                mobile = user.PhoneNumber,
                user.IsActive,
                user.CreatedAt,
                roles
            });
        }

        return Ok(result);
    }
    // Get user by ID
    [HttpGet("users/{id}")]
    public async Task<IActionResult> GetUserById(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
        {
            return NotFound(new
            {
                message = "User not found."
            });
        }

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new
        {
            user.Id,
            user.FullName,
            mobile = user.PhoneNumber,
            user.IsActive,
            user.CreatedAt,
            roles
        });
    }// Update user
    [HttpPut("users/{id}")]
    public async Task<IActionResult> UpdateUser(
        string id,
        UpdateUserRequest request)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
        {
            return NotFound(new
            {
                message = "User not found."
            });
        }

        if (string.IsNullOrWhiteSpace(request.FullName) ||
            string.IsNullOrWhiteSpace(request.Mobile))
        {
            return BadRequest(new
            {
                message = "Full name and mobile are required."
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

        var existingUser = await _userManager.FindByNameAsync(
            request.Mobile);

        if (existingUser != null && existingUser.Id != user.Id)
        {
            return BadRequest(new
            {
                message = "Mobile number is already registered."
            });
        }

        user.FullName = request.FullName.Trim();
        user.UserName = request.Mobile;
        user.PhoneNumber = request.Mobile;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(e => e.Description)
            });
        }

        return Ok(new
        {
            message = "User updated successfully.",
            user = new
            {
                user.Id,
                user.FullName,
                mobile = user.PhoneNumber,
                user.IsActive
            }
        });
    }
    // Reset user password
    [HttpPut("users/{id}/reset-password")]
    public async Task<IActionResult> ResetPassword(
        string id,
        ResetPasswordRequest request)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
        {
            return NotFound(new
            {
                message = "User not found."
            });
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return BadRequest(new
            {
                message = "New password is required."
            });
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);

        var result = await _userManager.ResetPasswordAsync(
            user,
            token,
            request.NewPassword
        );

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(e => e.Description)
            });
        }

        return Ok(new
        {
            message = "Password reset successfully."
        });
    }


    // Activate / Deactivate user
    [HttpPut("users/{id}/status")]
    public async Task<IActionResult> UpdateUserStatus(
        string id,
        UpdateUserStatusRequest request)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
        {
            return NotFound(new
            {
                message = "User not found."
            });
        }

        user.IsActive = request.IsActive;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(e => e.Description)
            });
        }

        return Ok(new
        {
            message = request.IsActive
                ? "User activated successfully."
                : "User deactivated successfully.",
            userId = user.Id,
            user.IsActive
        });
    }

}

public class CreateUserRequest
{
    public string FullName { get; set; } = string.Empty;

    public string Mobile { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;
}

public class UpdateUserRequest
{
    public string FullName { get; set; } = string.Empty;

    public string Mobile { get; set; } = string.Empty;
}

public class UpdateUserStatusRequest
{
    public bool IsActive { get; set; }
}
public class ResetPasswordRequest
{
    public string NewPassword { get; set; } = string.Empty;
}