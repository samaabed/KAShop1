using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.BLL.Common
{
    public enum ErrorType
    {
        None, 
        Validation, // 400
        UnAuthorized, // 401
        Forbidden, // 403
        NotFound, // 404
        Conflict // 409
    }

    public class Result<T>
    {
        public bool IsSuccess { get; }
        public T? Data { get; }
        public List<string>? Errors { get; }
        public ErrorType ErrorType { get; }

        private Result(bool isSuccess, T? data, List<string>? errors, ErrorType errorType)
        {
            IsSuccess = isSuccess;
            Data = data;
            Errors = errors;
            ErrorType = errorType;
        }

        public static Result<T> Success(T data) => new Result<T>(true, data, [], ErrorType.None);
        public static Result<T> Validation(List<string> errors) => new Result<T>(false, default, errors, ErrorType.Validation);
        public static Result<T> UnAuthorized(List<string> errors) => new Result<T>(false, default, errors, ErrorType.UnAuthorized);
        public static Result<T> Forbidden(List<string> errors) => new Result<T>(false, default, errors, ErrorType.Forbidden);
        public static Result<T> NotFound(List<string> errors) => new Result<T>(false, default, errors, ErrorType.NotFound);
        public static Result<T> Conflict(List<string> errors) => new Result<T>(false, default, errors, ErrorType.Conflict);

    }
}
