using System;
using System.Collections.Generic;

namespace ICEComputer.API.DTOs;

public class ReportFilterDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Course { get; set; }
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Category { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public class PagedReportResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 1;
}

public class CourseCountDto
{
    public string CourseName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int ActiveCount { get; set; }
    public int InactiveCount { get; set; }
}

// A. Student Reports
public class StudentReportSummaryDto
{
    public int TotalStudents { get; set; }
    public int ActiveStudents { get; set; }
    public int InactiveStudents { get; set; }
    public int DistinctCourses { get; set; }
    public List<CourseCountDto> CourseBreakdown { get; set; } = new();
}

public class StudentReportRowDto
{
    public int StudentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public DateTime AdmissionDate { get; set; }
    public bool IsActive { get; set; }
}

public class StudentReportResponseDto
{
    public StudentReportSummaryDto Summary { get; set; } = new();
    public PagedReportResult<StudentReportRowDto> Data { get; set; } = new();
}

// B. Admission Reports
public class AdmissionPeriodStatDto
{
    public string Period { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class AdmissionReportSummaryDto
{
    public int TotalAdmissions { get; set; }
    public int TodayAdmissions { get; set; }
    public int ThisMonthAdmissions { get; set; }
    public List<CourseCountDto> CourseWiseAdmissions { get; set; } = new();
    public List<AdmissionPeriodStatDto> MonthlyTrend { get; set; } = new();
}

public class AdmissionReportRowDto
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public DateTime AdmissionDate { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class AdmissionReportResponseDto
{
    public AdmissionReportSummaryDto Summary { get; set; } = new();
    public PagedReportResult<AdmissionReportRowDto> Data { get; set; } = new();
}

// C. Fees Reports
public class CourseFeeSummaryDto
{
    public string CourseName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public decimal TotalFees { get; set; }
    public decimal PaidFees { get; set; }
    public decimal PendingFees { get; set; }
}

public class FeesReportSummaryDto
{
    public decimal TotalFees { get; set; }
    public decimal TotalPaidFees { get; set; }
    public decimal PendingFees { get; set; }
    public int PartialPaymentCount { get; set; }
    public List<CourseFeeSummaryDto> CourseWiseFees { get; set; } = new();
}

public class StudentFeeReportRowDto
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public decimal TotalFees { get; set; }
    public decimal PaidFees { get; set; }
    public decimal RemainingFees { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
}

public class FeePaymentReportRowDto
{
    public int PaymentId { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public decimal AmountPaid { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMode { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class FeesReportResponseDto
{
    public FeesReportSummaryDto Summary { get; set; } = new();
    public PagedReportResult<StudentFeeReportRowDto> StudentFees { get; set; } = new();
    public PagedReportResult<FeePaymentReportRowDto> Payments { get; set; } = new();
}

// D. Attendance Reports
public class CourseAttendanceSummaryDto
{
    public string CourseName { get; set; } = string.Empty;
    public int TotalMarked { get; set; }
    public int PresentCount { get; set; }
    public int AbsentCount { get; set; }
    public int LateCount { get; set; }
    public double AttendancePercentage { get; set; }
}

public class AttendanceReportSummaryDto
{
    public int TotalRecords { get; set; }
    public int TodayMarked { get; set; }
    public int PresentCount { get; set; }
    public int AbsentCount { get; set; }
    public int LateCount { get; set; }
    public double AttendancePercentage { get; set; }
    public List<CourseAttendanceSummaryDto> CourseWiseAttendance { get; set; } = new();
}

public class AttendanceReportRowDto
{
    public int AttendanceId { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public DateTime AttendanceDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

public class AttendanceReportResponseDto
{
    public AttendanceReportSummaryDto Summary { get; set; } = new();
    public PagedReportResult<AttendanceReportRowDto> Data { get; set; } = new();
}

// E. Course Reports
public class CourseReportSummaryDto
{
    public int TotalCourses { get; set; }
    public int ActiveCourses { get; set; }
    public int InactiveCourses { get; set; }
    public decimal TotalFeeStructureSum { get; set; }
}

public class CourseReportRowDto
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public decimal CourseFees { get; set; }
    public string Status { get; set; } = string.Empty;
    public int EnrolledStudents { get; set; }
    public decimal TotalBilledFees { get; set; }
    public decimal TotalCollectedFees { get; set; }
    public decimal TotalPendingFees { get; set; }
}

public class CourseReportResponseDto
{
    public CourseReportSummaryDto Summary { get; set; } = new();
    public PagedReportResult<CourseReportRowDto> Data { get; set; } = new();
}

// F. Government Updates Reports
public class CategoryUpdateCountDto
{
    public string Category { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class GovtUpdatesReportSummaryDto
{
    public int TotalUpdates { get; set; }
    public int PublishedUpdates { get; set; }
    public int DraftUpdates { get; set; }
    public int ImportantUpdates { get; set; }
    public List<CategoryUpdateCountDto> CategoryBreakdown { get; set; } = new();
}

public class GovtUpdateReportRowDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool IsImportant { get; set; }
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? ApplicationLastDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
}

public class GovtUpdatesReportResponseDto
{
    public GovtUpdatesReportSummaryDto Summary { get; set; } = new();
    public PagedReportResult<GovtUpdateReportRowDto> Data { get; set; } = new();
}
