using Grpc.Core;
using Labs626.UrPlug.Words;

namespace Labs626.UrPlug.Tests;

public class OutcomeTextTests
{
    [Theory]
    [InlineData("installed", "Installed. Start it from RoRoRo's Plugins window.")]
    [InlineData("declined", "Not installed. You closed RoRoRo's consent sheet.")]
    [InlineData("already-installed", "Already installed. Updates come through RoRoRo's Plugins window.")]
    [InlineData("needs-newer-rororo", "Needs a newer RoRoRo. Update RoRoRo, then try again.")]
    public void Each_table_row(string outcome, string expected)
        => Assert.Equal(expected, OutcomeText.For(outcome, "ignored"));

    [Fact]
    public void Failed_with_detail() =>
        Assert.Equal("Not installed. RoRoRo said: disk full", OutcomeText.For("failed", "disk full"));

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Failed_with_no_detail(string? detail) =>
        Assert.Equal("Not installed. RoRoRo did not say why.", OutcomeText.For("failed", detail));

    [Fact]
    public void Unknown_outcome() =>
        Assert.Equal("Not installed. RoRoRo answered \"teleported\".", OutcomeText.For("teleported", ""));

    [Theory]
    [InlineData(StatusCode.PermissionDenied)]
    [InlineData(StatusCode.FailedPrecondition)]
    public void Rpc_refused_is_R4_6(StatusCode code) =>
        Assert.Equal("RoRoRo has not let Ur Plug ask for installs. Turn it on in RoRoRo's Plugins window.", OutcomeText.ForRpc(code));

    [Theory]
    [InlineData(StatusCode.Unavailable)]
    [InlineData(StatusCode.Cancelled)]
    [InlineData(StatusCode.Internal)]
    [InlineData(StatusCode.Unknown)]
    [InlineData(StatusCode.DeadlineExceeded)]
    public void Rpc_dropped_is_R4_7(StatusCode code) =>
        Assert.Equal("Lost RoRoRo before it answered. Check RoRoRo's Plugins window.", OutcomeText.ForRpc(code));

    [Fact]
    public void Rpc_other_codes() =>
        Assert.Equal("Not installed. RoRoRo answered with an error (NotFound).", OutcomeText.ForRpc(StatusCode.NotFound));

    [Theory]
    [InlineData("installed", true)]
    [InlineData("already-installed", false)]
    [InlineData("failed", false)]
    [InlineData(null, false)]
    public void Only_installed_is_success(string? outcome, bool expected) =>
        Assert.Equal(expected, OutcomeText.IsSuccess(outcome));
}
