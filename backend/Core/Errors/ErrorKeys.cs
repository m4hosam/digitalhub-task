namespace Core.Errors;

public static class ErrorKeys
{
    public const string InvalidRequest = "invalid_request";
    public const string ValidationFailed = "validation_failed";
    public const string InvalidSortField = "invalid_sort_field";
    public const string VersionRequired = "version_required";
    public const string DuplicateId = "duplicate_id";
    public const string RecordNotFound = "record_not_found";
    public const string StaleVersion = "stale_version";
    public const string DuplicateRecord = "duplicate_record";
    public const string RelatedRecordConflict = "related_record_conflict";
    public const string AuthenticationRequired = "authentication_required";
    public const string InvalidCredentials = "invalid_credentials";
    public const string UsernameTaken = "username_taken";
    public const string HttpsRequired = "https_required";
    public const string InvalidCsrfToken = "invalid_csrf_token";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not_found";
    public const string MethodNotAllowed = "method_not_allowed";
    public const string NotAcceptable = "not_acceptable";
    public const string RequestTimeout = "request_timeout";
    public const string Conflict = "conflict";
    public const string RoomNotFound = "room_not_found";
    public const string BookingNotFound = "booking_not_found";
    public const string BookingCancellationForbidden = "booking_cancellation_forbidden";
    public const string BookingDateInvalid = "booking_date_invalid";
    public const string BookingEndBeforeStart = "booking_end_before_start";
    public const string BookingInPast = "booking_in_past";
    public const string BookingWorkingHours = "booking_working_hours";
    public const string BookingTooLong = "booking_too_long";
    public const string BookingOverlap = "booking_overlap";
    public const string PayloadTooLarge = "payload_too_large";
    public const string UnsupportedMediaType = "unsupported_media_type";
    public const string TooManyRequests = "too_many_requests";
    public const string InternalError = "internal_error";
    public const string ExternalServiceError = "external_service_error";
    public const string ServiceUnavailable = "service_unavailable";
    public const string GatewayTimeout = "gateway_timeout";
}
