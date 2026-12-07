using KASHOP.BLL.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace KAShop.PL.Extensions
{
    public static class ResultExtensions
    {
        public static IActionResult ToErrorResponse<T>(this Result<T> result) 
        { 
            var body = new { errors = result.Errors };
            if (result.ErrorType == ErrorType.Validation)
            {
                return new ObjectResult(body) {StatusCode = 400};
            } 
            else if (result.ErrorType == ErrorType.UnAuthorized)
            {
                return new UnauthorizedObjectResult(body); // 401
            }
            else if (result.ErrorType == ErrorType.Forbidden)
            {
                return new ObjectResult(body) { StatusCode = 403 };
            }
            else if (result.ErrorType == ErrorType.NotFound)
            {
                return new NotFoundObjectResult(body); // 404
            }
            else if (result.ErrorType == ErrorType.Conflict)
            {
                return new ConflictObjectResult(body); // 409
            }
            
            return new BadRequestObjectResult(body);
        }
    }
}
