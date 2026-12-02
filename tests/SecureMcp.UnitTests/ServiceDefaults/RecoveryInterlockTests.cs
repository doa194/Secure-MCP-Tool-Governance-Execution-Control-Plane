// The recovery interlock must fail closed: only an explicit, well-formed "normal" state with an epoch
// allows protected progression. A missing or malformed file (e.g. after a restore) blocks it.
using Microsoft.Extensions.Time.Testing;
using SecureMcp.ServiceDefaults.Hosting;

namespace SecureMcp.UnitTests.ServiceDefaults;

public sealed class RecoveryInterlockTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("interlock-").FullName;
    private string FilePath => Path.Combine(_directory, "state.json");

    [Theory]
    [InlineData("""{"mode":"normal","epoch":"epoch-1"}""", true)]
    [InlineData("""{"mode":"recovery","epoch":"epoch-2"}""", false)]
    [InlineData("""{"mode":"normal"}""", false)]
    [InlineData("""{"mode":"normal","epoch":""}""", false)]
    [InlineData("not json", false)]
    public void Only_a_wellformed_normal_state_allows_progression(string content, bool allowed)
    {
        File.WriteAllText(FilePath, content);

        var state = new RecoveryInterlock(FilePath, new FakeTimeProvider()).Current();

        Assert.Equal(allowed, state.AllowsProtectedProgression);
    }

    [Fact]
    public void Missing_file_blocks_progression()
    {
        var state = new RecoveryInterlock(FilePath, new FakeTimeProvider()).Current();

        Assert.False(state.AllowsProtectedProgression);
        Assert.Equal("INTERLOCK_MISSING", state.Reason);
    }

    [Fact]
    public void A_switch_to_recovery_mode_is_observed_after_the_short_cache_window()
    {
        var time = new FakeTimeProvider();
        File.WriteAllText(FilePath, """{"mode":"normal","epoch":"epoch-1"}""");
        var interlock = new RecoveryInterlock(FilePath, time);
        Assert.True(interlock.Current().AllowsProtectedProgression);

        File.WriteAllText(FilePath, """{"mode":"recovery","epoch":"epoch-2"}""");
        time.Advance(TimeSpan.FromSeconds(3));

        Assert.False(interlock.Current().AllowsProtectedProgression);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
