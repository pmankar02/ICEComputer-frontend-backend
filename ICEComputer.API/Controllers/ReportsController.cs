using System.Security.Claims;
using System.Threading.Tasks;
using ICEComputer.API.DTOs;
using ICEComputer.API.Identity;
using ICEComputer.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ICEComputer.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    private bool IsStudentOnly() =>
        User.IsInRole(RoleConstants.Student) &&
        !User.IsInRole(RoleConstants.SuperAdmin) &&
        !User.IsInRole(RoleConstants.AdminStaff) &&
        !User.IsInRole(RoleConstants.Faculty);

    private string? GetLoggedInUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier);

    // GET: api/Reports/students
    [HttpGet("students")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<ActionResult<StudentReportResponseDto>> GetStudentReport([FromQuery] ReportFilterDto filter)
    {
        var result = await _reportService.GetStudentReportAsync(filter);
        return Ok(result);
    }

    // GET: api/Reports/admissions
    [HttpGet("admissions")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff}")]
    public async Task<ActionResult<AdmissionReportResponseDto>> GetAdmissionReport([FromQuery] ReportFilterDto filter)
    {
        var result = await _reportService.GetAdmissionReportAsync(filter);
        return Ok(result);
    }

    // GET: api/Reports/fees
    [HttpGet("fees")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff},{RoleConstants.Student}")]
    public async Task<ActionResult<FeesReportResponseDto>> GetFeesReport([FromQuery] ReportFilterDto filter)
    {
        var studentUserId = IsStudentOnly() ? GetLoggedInUserId() : null;
        var result = await _reportService.GetFeesReportAsync(filter, studentUserId);
        return Ok(result);
    }

    // GET: api/Reports/attendance
    [HttpGet("attendance")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.AdminStaff},{RoleConstants.Faculty},{RoleConstants.Student}")]
    public async Task<ActionResult<AttendanceReportResponseDto>> GetAttendanceReport([FromQuery] ReportFilterDto filter)
    {
        var studentUserId = IsStudentOnly() ? GetLoggedInUserId() : null;
        var result = await _reportService.GetAttendanceReportAsync(filter, studentUserId);
        return Ok(result);
    }

    // GET: api/Reports/courses
    [HttpGet("courses")]
    [Authorize(Roles = $"{RoleConstants.SuperAdmin},{RoleConstants.Faculty}")]
    public async Task<ActionResult<CourseReportResponseDto>> GetCourseReport([FromQuery] ReportFilterDto filter)
    {
        var result = await _reportService.GetCourseReportAsync(filter);
        return Ok(result);
    }

    // GET: api/Reports/government-updates
    [HttpGet("government-updates")]
    [Authorize(Roles = RoleConstants.SuperAdmin)]
    public async Task<ActionResult<GovtUpdatesReportResponseDto>> GetGovernmentUpdatesReport([FromQuery] ReportFilterDto filter)
    {
        var result = await _reportService.GetGovernmentUpdatesReportAsync(filter);
        return Ok(result);
    }
}
