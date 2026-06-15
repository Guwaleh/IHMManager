using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Api.DAL;

namespace Api.Filters
{
    // Verifies the calling user is a system admin AND a member of the company
    // identified by the "id" route parameter
    public class RequireCompanyAdminAttribute : ActionFilterAttribute
    {
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<VesselDbContext>();

            var zitadelId = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(zitadelId))
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            // The company ID is expected as the "id" route parameter (e.g. /delete/{id})
            if (!context.ActionArguments.TryGetValue("id", out var idObj) || idObj is not int companyId)
            {
                context.Result = new BadRequestObjectResult("Company ID is required.");
                return;
            }

            var isAuthorized = await db.Users.AnyAsync(u =>
                u.ZitadelId == zitadelId &&
                u.IsAdmin == true &&
                u.CompanyUsers.Any(cu => cu.CompanyId == companyId));

            if (!isAuthorized)
            {
                context.Result = new ObjectResult("You do not have administrative access to this company.")
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
                return;
            }

            await next();
        }
    }
}