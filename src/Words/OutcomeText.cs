using Grpc.Core;

namespace Labs626.UrPlug.Words;

/// <summary>The card text for each answer RoRoRo can give (PRD R4.3, R4.6, R4.7).</summary>
public static class OutcomeText
{
    public const string NotAllowed = "RoRoRo has not let Ur Plug ask for installs. Turn it on in RoRoRo's Plugins window.";
    public const string LostHost = "Lost RoRoRo before it answered. Check RoRoRo's Plugins window.";

    public static bool IsSuccess(string? outcome) => outcome == "installed";

    public static string For(string? outcome, string? detail)
        => outcome switch
        {
            "installed" => "Installed. Start it from RoRoRo's Plugins window.",
            "declined" => "Not installed. You closed RoRoRo's consent sheet.",
            "already-installed" => "Already installed. Updates come through RoRoRo's Plugins window.",
            "needs-newer-rororo" => "Needs a newer RoRoRo. Update RoRoRo, then try again.",
            "failed" => string.IsNullOrWhiteSpace(detail)
                ? "Not installed. RoRoRo did not say why."
                : "Not installed. RoRoRo said: " + detail,
            _ => "Not installed. RoRoRo answered \"" + outcome + "\".",
        };

    public static string ForRpc(StatusCode code)
        => code switch
        {
            StatusCode.PermissionDenied or StatusCode.FailedPrecondition => NotAllowed,
            StatusCode.Unavailable or StatusCode.Cancelled or StatusCode.Internal
                or StatusCode.Unknown or StatusCode.DeadlineExceeded => LostHost,
            _ => "Not installed. RoRoRo answered with an error (" + code + ").",
        };
}
