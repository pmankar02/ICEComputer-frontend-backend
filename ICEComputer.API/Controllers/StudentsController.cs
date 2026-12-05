using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ICEComputer.API.Data;
using ICEComputer.API.Identity;
using ICEComputer.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff},{RoleConstants.Faculty}")]
public class StudentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public StudentsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Generates a cryptographically random temporary password meeting Identity complexity rules
    private static string GenerateTemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string all = upper + lower + digits;

        var chars = new char[10];
        chars[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        chars[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        chars[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        chars[3] = digits[RandomNumberGenerator.GetInt32(digits.Length)];

        for (int i = 4; i < chars.Length; i++)
        {
            chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];
        }

        // Fisher-Yates shuffle
        for (int i = chars.Length - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars);
    }

    // GET: api/students
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Student>>> GetStudents()
    {
        return await _context.Students
            .AsNoTracking()
            .OrderByDescending(s => s.Id)
            .ToListAsync();
    }

    // GET: api/students/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Student>> GetStudent(int id)
    {
        var student = await _context.Students.FindAsync(id);

        if (student == null)
            return NotFound();

        return student;
    }

    // POST: api/students
    // Admits a student and automatically creates their Student Identity login account inside a DB transaction
    [HttpPost]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<IActionResult> CreateStudent([FromBody] StudentAdmissionRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var normalizedMobile = request.Mobile.Trim();
        if (normalizedMobile.Length != 10 || !normalizedMobile.All(char.IsDigit))
        {
            return BadRequest(new { message = "Please enter a valid 10-digit mobile number." });
        }

        var mobileExistsInStudents = await _context.Students
            .AnyAsync(s => s.Mobile == normalizedMobile);

        var existingUser = await _userManager.FindByNameAsync(normalizedMobile);

        if (mobileExistsInStudents || existingUser != null)
        {
            return Conflict(new
            {
                message = "This mobile number is already registered."
            });
        }

        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync<IActionResult>(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var tempPassword = GenerateTemporaryPassword();

                var appUser = new ApplicationUser
                {
                    UserName = normalizedMobile,
                    PhoneNumber = normalizedMobile,
                    Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
                    FullName = request.Name.Trim(),
                    IsActive = request.IsActive,
                    MustChangePassword = true,
                    CreatedAt = DateTime.UtcNow
                };

                var createUserResult = await _userManager.CreateAsync(appUser, tempPassword);
                if (!createUserResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new
                    {
                        message = string.Join(" ", createUserResult.Errors.Select(e => e.Description))
                    });
                }

                var roleResult = await _userManager.AddToRoleAsync(appUser, RoleConstants.Student);
                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return StatusCode(500, new
                    {
                        message = "Unable to assign Student role to login account."
                    });
                }

                var student = new Student
                {
                    Name = request.Name.Trim(),
                    Mobile = normalizedMobile,
                    Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
                    Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
                    Gender = string.IsNullOrWhiteSpace(request.Gender) ? "Male" : request.Gender.Trim(),
                    Course = request.Course.Trim(),
                    AdmissionDate = request.AdmissionDate == default ? DateTime.UtcNow : request.AdmissionDate,
                    IsActive = request.IsActive,
                    ApplicationUserId = appUser.Id
                };

                _context.Students.Add(student);
                await _context.SaveChangesAsync();

                if (request.CourseFees > 0)
                {
                    var studentFee = new StudentFee
                    {
                        StudentId = student.Id,
                        TotalFees = request.CourseFees,
                        PaidFees = 0,
                        CreatedDate = DateTime.UtcNow
                    };

                    _context.StudentFees.Add(studentFee);
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();

                return CreatedAtAction(
                    nameof(GetStudent),
                    new { id = student.Id },
                    new
                    {
                        student.Id,
                        student.Name,
                        student.Mobile,
                        student.Email,
                        student.Address,
                        student.Gender,
                        student.Course,
                        student.AdmissionDate,
                        student.IsActive,
                        student.PhotoUrl,
                        student.ApplicationUserId,
                        loginAccount = new
                        {
                            username = appUser.UserName,
                            temporaryPassword = tempPassword,
                            mustChangePassword = true
                        }
                    }
                );
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new
                {
                    message = "Unable to save student and login account. Please try again."
                });
            }
        });
    }

    // PUT: api/students/1
    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<IActionResult> UpdateStudent(
        int id,
        [FromBody] StudentAdmissionRequest updatedStudent)
    {
        if (updatedStudent.Id != 0 && id != updatedStudent.Id)
            return BadRequest("Student ID mismatch.");

        var student = await _context.Students.FindAsync(id);
        if (student == null)
            return NotFound();

        var normalizedMobile = updatedStudent.Mobile.Trim();
        if (normalizedMobile.Length != 10 || !normalizedMobile.All(char.IsDigit))
            return BadRequest(new { message = "Please enter a valid 10-digit mobile number." });

        var duplicateMobile = await _context.Students
            .AnyAsync(s => s.Id != id && s.Mobile == normalizedMobile);

        if (duplicateMobile)
            return Conflict(new { message = "This mobile number is already assigned to another student." });

        student.Name = updatedStudent.Name.Trim();
        student.Mobile = normalizedMobile;
        student.Email = string.IsNullOrWhiteSpace(updatedStudent.Email) ? null : updatedStudent.Email.Trim();
        student.Address = string.IsNullOrWhiteSpace(updatedStudent.Address) ? null : updatedStudent.Address.Trim();
        student.Gender = string.IsNullOrWhiteSpace(updatedStudent.Gender) ? "Male" : updatedStudent.Gender.Trim();
        student.Course = updatedStudent.Course.Trim();
        student.AdmissionDate = updatedStudent.AdmissionDate;
        student.IsActive = updatedStudent.IsActive;

        if (!string.IsNullOrWhiteSpace(student.ApplicationUserId))
        {
            var appUser = await _userManager.FindByIdAsync(student.ApplicationUserId);
            if (appUser != null)
            {
                appUser.FullName = student.Name;
                appUser.UserName = student.Mobile;
                appUser.PhoneNumber = student.Mobile;
                appUser.Email = student.Email;
                appUser.IsActive = student.IsActive;
                await _userManager.UpdateAsync(appUser);
            }
        }

        await _context.SaveChangesAsync();
        return NoContent();
    }

    // POST: api/students/1/photo
    [HttpPost("{id:int}/photo")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<IActionResult> UploadPhoto(
        int id,
        IFormFile photo,
        [FromServices] IWebHostEnvironment environment)
    {
        if (photo == null || photo.Length == 0)
            return BadRequest("Please select a photo.");

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
            return BadRequest("Only JPG, PNG and WEBP images are allowed.");

        if (photo.Length > 5 * 1024 * 1024)
            return BadRequest("Photo size must be 5 MB or less.");

        var student = await _context.Students.FindAsync(id);
        if (student == null)
            return NotFound("Student not found.");

        var webRoot = environment.WebRootPath
            ?? Path.Combine(environment.ContentRootPath, "wwwroot");

        var uploadsFolder = Path.Combine(webRoot, "student-photos");
        Directory.CreateDirectory(uploadsFolder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(uploadsFolder, fileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await photo.CopyToAsync(stream);
        }

        student.PhotoUrl = $"/student-photos/{fileName}";
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Photo uploaded successfully.",
            photoUrl = student.PhotoUrl
        });
    }

    // DELETE: api/students/1
    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<IActionResult> DeleteStudent(int id)
    {
        var student = await _context.Students.FindAsync(id);
        if (student == null)
            return NotFound();

        if (!string.IsNullOrWhiteSpace(student.ApplicationUserId))
        {
            var appUser = await _userManager.FindByIdAsync(student.ApplicationUserId);
            if (appUser != null)
            {
                await _userManager.DeleteAsync(appUser);
            }
        }

        _context.Students.Remove(student);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}

public class StudentAdmissionRequest
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(10)]
    public string Mobile { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [MaxLength(10)]
    public string Gender { get; set; } = "Male";

    [Required]
    [MaxLength(100)]
    public string Course { get; set; } = string.Empty;

    public DateTime AdmissionDate { get; set; } = DateTime.UtcNow;

    public decimal CourseFees { get; set; } = 0;

    public bool IsActive { get; set; } = true;
}
