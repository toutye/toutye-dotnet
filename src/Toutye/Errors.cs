using System;

namespace Toutye
{
    /// <summary>
    /// An error from the Toutye API or from reaching it. <see cref="Exception.Message"/> is the API's
    /// <c>error.message</c> exactly; build on <see cref="Code"/>.
    /// </summary>
    public class ToutyeException : Exception
    {
        /// <summary>Creates the error.</summary>
        public ToutyeException(int status, string code, string message, string? field = null, string? requestId = null, Exception? innerException = null)
            : base(message, innerException)
        {
            Status = status;
            Code = code;
            Field = field;
            RequestId = requestId;
        }

        /// <summary>The HTTP status; 0 when no answer came (connection) or for local errors.</summary>
        public int Status { get; }

        /// <summary>The machine-readable error code, like <c>not_found</c>.</summary>
        public string Code { get; }

        /// <summary>The request field the error is about, when the API names one.</summary>
        public string? Field { get; }

        /// <summary>The <c>X-Request-Id</c> answer header, when present.</summary>
        public string? RequestId { get; }
    }

    /// <summary>The request was refused as invalid (HTTP 400 or 422).</summary>
    public class ValidationException : ToutyeException
    {
        /// <summary>Creates the error.</summary>
        public ValidationException(int status, string code, string message, string? field = null, string? requestId = null)
            : base(status, code, message, field, requestId) { }
    }

    /// <summary>The API key is missing, wrong or revoked (HTTP 401).</summary>
    public class AuthenticationException : ToutyeException
    {
        /// <summary>Creates the error.</summary>
        public AuthenticationException(int status, string code, string message, string? field = null, string? requestId = null)
            : base(status, code, message, field, requestId) { }
    }

    /// <summary>The key may not do this (HTTP 403).</summary>
    public class PermissionException : ToutyeException
    {
        /// <summary>Creates the error.</summary>
        public PermissionException(int status, string code, string message, string? field = null, string? requestId = null)
            : base(status, code, message, field, requestId) { }
    }

    /// <summary>The thing asked for does not exist (HTTP 404).</summary>
    public class NotFoundException : ToutyeException
    {
        /// <summary>Creates the error.</summary>
        public NotFoundException(int status, string code, string message, string? field = null, string? requestId = null)
            : base(status, code, message, field, requestId) { }
    }

    /// <summary>The request conflicts with the current state (HTTP 409).</summary>
    public class ConflictException : ToutyeException
    {
        /// <summary>Creates the error.</summary>
        public ConflictException(int status, string code, string message, string? field = null, string? requestId = null)
            : base(status, code, message, field, requestId) { }
    }

    /// <summary>Too many requests (HTTP 429).</summary>
    public class RateLimitException : ToutyeException
    {
        /// <summary>Creates the error.</summary>
        public RateLimitException(int status, string code, string message, string? field = null, string? requestId = null, TimeSpan? retryAfter = null)
            : base(status, code, message, field, requestId)
        {
            RetryAfter = retryAfter;
        }

        /// <summary>How long to wait, from the <c>Retry-After</c> header, when present.</summary>
        public TimeSpan? RetryAfter { get; }
    }

    /// <summary>Toutye failed to answer the request (HTTP 5xx).</summary>
    public class ServerException : ToutyeException
    {
        /// <summary>Creates the error.</summary>
        public ServerException(int status, string code, string message, string? field = null, string? requestId = null)
            : base(status, code, message, field, requestId) { }
    }

    /// <summary>No answer came: the network failed or the request timed out. Code <c>connection_error</c>, status 0.</summary>
    public class ConnectionException : ToutyeException
    {
        /// <summary>Creates the error.</summary>
        public ConnectionException(string message, Exception? innerException = null)
            : base(0, "connection_error", message, null, null, innerException) { }
    }

    /// <summary>A webhook delivery failed signature checks. Code <c>invalid_signature</c>, status 0.</summary>
    public class SignatureException : ToutyeException
    {
        /// <summary>Creates the error.</summary>
        public SignatureException(string message)
            : base(0, "invalid_signature", message) { }
    }
}
