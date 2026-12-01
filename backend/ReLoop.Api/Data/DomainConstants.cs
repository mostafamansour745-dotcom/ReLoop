namespace ReLoop.Api.Data;

/// <summary>
/// Shared domain constants for validation limits and scheduling defaults.
/// </summary>
public static class DomainConstants
{
    public const int NameMaxLength = 200;
    public const int SourceMaxLength = 100;
    public const int UrlMaxLength = 500;

    public const int InitialReviewOffsetDays = 7;
    public const int MinHelpIntervalDays = 7;
    public const int FirstFailureIntervalDays = 3;
    public const int RepeatedFailureIntervalDays = 7;
    public static readonly int[] ProgressionIntervalDays = [14, 30, 60, 90];
    public static readonly int[] SnoozeOptionDays = [7, 14, 30];
}
