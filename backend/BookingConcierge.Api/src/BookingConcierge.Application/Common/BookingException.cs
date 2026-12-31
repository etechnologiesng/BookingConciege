namespace BookingConcierge.Application.Common;

public sealed class BookingException : Exception
{
    public BookingException(string message, string code, int status = 400) : base(message)
    {
        Code = code;
        Status = status;
    }

    private BookingException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Code = "validation_failed";
        Status = 400;
        Errors = errors;
    }

    public string Code { get; }
    public int Status { get; }
    public IReadOnlyDictionary<string, string[]>? Errors { get; }

    public static BookingException Validation(IReadOnlyDictionary<string, string[]> errors) => new(errors);
}
