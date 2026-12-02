using System.Threading.Tasks;
using ICEComputer.API.DTOs;

namespace ICEComputer.API.Services;

public interface IReportService
{
    Task<StudentReportResponseDto> GetStudentReportAsync(ReportFilterDto filter);
    Task<AdmissionReportResponseDto> GetAdmissionReportAsync(ReportFilterDto filter);
    Task<FeesReportResponseDto> GetFeesReportAsync(ReportFilterDto filter, string? studentUserId = null);
    Task<AttendanceReportResponseDto> GetAttendanceReportAsync(ReportFilterDto filter, string? studentUserId = null);
    Task<CourseReportResponseDto> GetCourseReportAsync(ReportFilterDto filter);
    Task<GovtUpdatesReportResponseDto> GetGovernmentUpdatesReportAsync(ReportFilterDto filter);
}
