using System.Collections.Frozen;
using System.Globalization;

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

            [nameof(Required)] = new(
                "This field is required.",
                "هذا الحقل مطلوب."),
            [nameof(Range)] = new(
                "Enter a value between {1} and {2}.",
                "أدخل قيمة بين {1} و{2}."),
            [nameof(MaxLength)] = new(
                "Enter no more than {1} characters.",
                "أدخل {1} حرفًا بحد أقصى."),
            [nameof(SortDirection)] = new(
                "Use asc for ascending or desc for descending.",
                "استخدم asc للفرز التصاعدي أو desc للفرز التنازلي."),
            [nameof(PageOffset)] = new(
                "The page offset is too large.",
                "إزاحة الصفحة تتجاوز الحد المسموح به."),
            [nameof(InvalidValue)] = new(
                "Enter a valid value.",
                "أدخل قيمة صالحة."),
            [nameof(RequestBodyRequired)] = new(
                "Provide a request body.",
                "أرسل محتوى الطلب."),
        }.ToFrozenDictionary(StringComparer.Ordinal);

    public static string Required => Get(nameof(Required))!;
    public static string Range => Get(nameof(Range))!;
    public static string MaxLength => Get(nameof(MaxLength))!;
    public static string SortDirection => Get(nameof(SortDirection))!;
    public static string PageOffset => Get(nameof(PageOffset))!;
    public static string InvalidValue => Get(nameof(InvalidValue))!;
    public static string RequestBodyRequired => Get(nameof(RequestBodyRequired))!;

    public static ErrorTranslation? Find(string messageKey) => Translations.GetValueOrDefault(messageKey);

    public static string? Get(string messageKey, CultureInfo? culture = null) =>
        Find(messageKey)?.ForCulture(culture ?? CultureInfo.CurrentUICulture);
}

public sealed record ErrorTranslation(string MessageEn, string MessageAr)
{
    public string ForCulture(CultureInfo culture) =>
        culture.TwoLetterISOLanguageName == "ar" ? MessageAr : MessageEn;
}
