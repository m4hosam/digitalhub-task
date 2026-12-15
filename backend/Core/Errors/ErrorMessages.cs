using System.Collections.Frozen;
using System.Text.Json.Serialization;

namespace Core.Errors;

public static class ErrorMessages
{
    private static readonly FrozenDictionary<string, ErrorTranslation> Translations =
        new Dictionary<string, ErrorTranslation>
        {
            [ErrorKeys.InvalidRequest] = new(
                "The request is invalid.",
                "الطلب غير صالح."),
            [ErrorKeys.ValidationFailed] = new(
                "One or more values are invalid.",
                "قيمة واحدة أو أكثر غير صالحة."),
            [ErrorKeys.InvalidSortField] = new(
                "The requested sort field is not supported.",
                "حقل الفرز المطلوب غير مدعوم."),
            [ErrorKeys.VersionRequired] = new(
                "Supply the current record version.",
                "أرسل الإصدار الحالي للسجل."),
            [ErrorKeys.DuplicateId] = new(
                "Each record may appear only once in an update.",
                "يمكن إدراج كل سجل مرة واحدة فقط في طلب التحديث."),
            [ErrorKeys.RecordNotFound] = new(
                "The requested record was not found.",
                "لم يتم العثور على السجل المطلوب."),
            [ErrorKeys.StaleVersion] = new(
                "The record changed. Reload it and try again.",
                "تغيّر السجل. أعد تحميله وحاول مرة أخرى."),
            [ErrorKeys.DuplicateRecord] = new(
                "A record with the same unique values already exists.",
                "يوجد بالفعل سجل بالقيم الفريدة نفسها."),
            [ErrorKeys.RelatedRecordConflict] = new(
                "The operation conflicts with a related record.",
                "تتعارض العملية مع سجل مرتبط."),
            [ErrorKeys.AuthenticationRequired] = new(
                "Sign in to continue.",
                "سجّل الدخول للمتابعة."),
            [ErrorKeys.InvalidCredentials] = new(
                "The username or password is incorrect.",
                "اسم المستخدم أو كلمة المرور غير صحيحة."),
            [ErrorKeys.UsernameTaken] = new(
                "That username is already in use.",
                "اسم المستخدم هذا مستخدم بالفعل."),
            [ErrorKeys.HttpsRequired] = new(
                "Send this request over HTTPS.",
                "أرسل هذا الطلب عبر اتصال HTTPS."),
            [ErrorKeys.InvalidCsrfToken] = new(
                "Request a new CSRF token and try again.",
                "اطلب رمز حماية جديدًا من تزوير الطلبات وحاول مرة أخرى."),
            [ErrorKeys.Forbidden] = new(
                "You do not have permission to perform this action.",
                "ليس لديك إذن لتنفيذ هذا الإجراء."),
            [ErrorKeys.NotFound] = new(
                "The requested resource was not found.",
                "لم يتم العثور على المورد المطلوب."),
            [ErrorKeys.MethodNotAllowed] = new(
                "This HTTP method is not allowed for the requested endpoint.",
                "طريقة HTTP هذه غير مسموح بها لنقطة الوصول المطلوبة."),
            [ErrorKeys.NotAcceptable] = new(
                "The requested response format is not available.",
                "تنسيق الاستجابة المطلوب غير متاح."),
            [ErrorKeys.RequestTimeout] = new(
                "The request timed out. Try again.",
                "انتهت مهلة الطلب. حاول مرة أخرى."),
            [ErrorKeys.Conflict] = new(
                "The request conflicts with the current state of the resource.",
                "يتعارض الطلب مع الحالة الحالية للمورد."),
            [ErrorKeys.RoomNotFound] = new(
                "The requested room was not found.",
                "لم يتم العثور على الغرفة المطلوبة."),
            [ErrorKeys.BookingNotFound] = new(
                "The requested booking was not found.",
                "لم يتم العثور على الحجز المطلوب."),
            [ErrorKeys.BookingCancellationForbidden] = new(
                "Only the person who created this booking can cancel it.",
                "يمكن لمن أنشأ هذا الحجز فقط إلغاؤه."),
            [ErrorKeys.BookingDateInvalid] = new(
                "Enter a valid date in yyyy-MM-dd format.",
                "أدخل تاريخًا صالحًا بالصيغة yyyy-MM-dd."),
            [ErrorKeys.BookingEndBeforeStart] = new(
                "The end time must be after the start time.",
                "يجب أن يكون وقت الانتهاء بعد وقت البدء."),
            [ErrorKeys.BookingInPast] = new(
                "The start time cannot be in the past.",
                "لا يمكن أن يكون وقت البدء في الماضي."),
            [ErrorKeys.BookingWorkingHours] = new(
                "Bookings must start and end on the same day between 08:00 and 20:00 Cairo time.",
                "يجب أن يبدأ الحجز وينتهي في اليوم نفسه بين الساعة 08:00 والساعة 20:00 بتوقيت القاهرة."),
            [ErrorKeys.BookingTooLong] = new(
                "A booking can last up to four hours.",
                "الحد الأقصى لمدة الحجز أربع ساعات."),
            [ErrorKeys.BookingOverlap] = new(
                "This room already has a booking that overlaps the requested time.",
                "يوجد حجز لهذه الغرفة يتداخل مع الوقت المطلوب."),
            [ErrorKeys.PayloadTooLarge] = new(
                "The request body is too large.",
                "حجم محتوى الطلب أكبر من الحد المسموح به."),
            [ErrorKeys.UnsupportedMediaType] = new(
                "The request content type is not supported.",
                "نوع محتوى الطلب غير مدعوم."),
            [ErrorKeys.TooManyRequests] = new(
                "Too many requests. Try again later.",
                "تم إرسال عدد كبير من الطلبات. حاول مرة أخرى لاحقًا."),
            [ErrorKeys.InternalError] = new(
                "An unexpected error occurred.",
                "حدث خطأ غير متوقع."),
            [ErrorKeys.ExternalServiceError] = new(
                "An upstream service could not complete the request.",
                "لم تتمكن خدمة خارجية من إكمال الطلب."),
            [ErrorKeys.ServiceUnavailable] = new(
                "The service is temporarily unavailable.",
                "الخدمة غير متاحة مؤقتًا."),
            [ErrorKeys.GatewayTimeout] = new(
                "An upstream service did not respond in time.",
                "لم تستجب خدمة خارجية خلال المهلة المحددة."),

            [nameof(ValidationMessages.Required)] = new(
                "This field is required.",
                "هذا الحقل مطلوب."),
            [nameof(ValidationMessages.Range)] = new(
                "Enter a value between {1} and {2}.",
                "أدخل قيمة بين {1} و{2}."),
            [nameof(ValidationMessages.MaxLength)] = new(
                "Enter no more than {1} characters.",
                "أدخل {1} حرفًا بحد أقصى."),
            [nameof(ValidationMessages.Length)] = new(
                "Enter between {2} and {1} characters.",
                "أدخل من {2} إلى {1} حرفًا."),
            [nameof(ValidationMessages.UsernameFormat)] = new(
                "Use 3–32 letters, digits, dots, underscores, or hyphens, starting with a letter or digit.",
                "استخدم من 3 إلى 32 حرفًا لاتينيًا أو رقمًا أو نقطة أو شرطة سفلية أو شرطة، وابدأ بحرف أو رقم."),
            [nameof(ValidationMessages.SortDirection)] = new(
                "Use asc for ascending or desc for descending.",
                "استخدم asc للفرز التصاعدي أو desc للفرز التنازلي."),
            [nameof(ValidationMessages.PageOffset)] = new(
                "The page offset is too large.",
                "إزاحة الصفحة تتجاوز الحد المسموح به."),
            [nameof(ValidationMessages.InvalidValue)] = new(
                "Enter a valid value.",
                "أدخل قيمة صالحة."),
            [nameof(ValidationMessages.BookingTimestamp)] = new(
                "Enter an ISO 8601 timestamp with Z or a numeric UTC offset.",
                "أدخل تاريخًا ووقتًا بصيغة ISO 8601 مع Z أو إزاحة رقمية عن التوقيت العالمي المنسق."),
            [nameof(ValidationMessages.RequestBodyRequired)] = new(
                "Provide a request body.",
                "أرسل محتوى الطلب."),
        }.ToFrozenDictionary(StringComparer.Ordinal);

    public static ErrorTranslation? Find(string messageKey) => Translations.GetValueOrDefault(messageKey);
}

public sealed record ErrorTranslation(
    [property: JsonPropertyName("messageEn")] string MessageEn,
    [property: JsonPropertyName("messageAr")] string MessageAr);
