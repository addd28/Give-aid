using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using GiveAid.Api.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Middleware;

public sealed class ApiExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, message) = exception switch
        {
            ApiProblemException problem => (problem.Status, problem.Message),
            BadHttpRequestException { StatusCode: 413 } => (413, "Tệp hoặc nội dung tải lên quá lớn."),
            BadHttpRequestException => (400, "Nội dung yêu cầu chưa hợp lệ."),
            DbUpdateConcurrencyException => (409, "Dữ liệu đã thay đổi. Vui lòng tải lại trước khi lưu."),
            Microsoft.Data.SqlClient.SqlException { Number: 1205 or 1222 } =>
                (409, "Yêu cầu đang được xử lý đồng thời. Kiểm tra lịch sử trước khi thử lại."),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
                (409, "Email hoặc slug đã tồn tại. Vui lòng dùng giá trị khác."),
            _ => (500, "Không thể xử lý yêu cầu. Vui lòng thử lại sau.")
        };
        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = message,
                Instance = httpContext.Request.Path
            }
        });
    }
}
