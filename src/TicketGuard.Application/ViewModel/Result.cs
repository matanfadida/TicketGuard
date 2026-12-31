using System;
using System.Collections.Generic;
using System.Text;

namespace TicketGuard.Application.ViewModel
{
    public enum ErrorType { NotFound, Conflict, Validation, BadRequest, InternalServer }

    public record Error(ErrorType Type, string Message);

    public record Result<T>(T? Value, Error? Error)
    {
        public bool IsSuccess => Error is null;
        public static Result<T> Ok(T value) => new(value, null);
        public static Result<T> Fail(ErrorType type, string message) => new(default, new Error(type, message));
    }
}
