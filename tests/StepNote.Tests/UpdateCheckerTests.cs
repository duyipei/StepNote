using System;
using Xunit;

namespace StepNote.Tests;

public sealed class UpdateCheckerTests
{
    [Theory]
    [InlineData("v1.10.0", 1, 10, 0)]
    [InlineData("1.9.0", 1, 9, 0)]
    [InlineData("V2.0.0-beta.1", 2, 0, 0)]
    [InlineData("v1.9.0+build.5", 1, 9, 0)]
    public void ParseTag_accepts_release_shapes(string tag, int major, int minor, int build)
    {
        Assert.Equal(new Version(major, minor, build), UpdateChecker.ParseTag(tag));
    }

    [Theory]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData("v1.x")]
    public void ParseTag_rejects_invalid_tags(string tag)
    {
        Assert.Throws<FormatException>(() => UpdateChecker.ParseTag(tag));
    }

    [Fact]
    public void IsNewer_compares_each_version_part()
    {
        Assert.True(UpdateChecker.IsNewer(new Version(1, 9, 0), new Version(1, 10, 0)));
        Assert.True(UpdateChecker.IsNewer(new Version(1, 9, 0), new Version(2, 0, 0)));
        Assert.False(UpdateChecker.IsNewer(new Version(1, 9, 0), new Version(1, 9, 0)));
        Assert.False(UpdateChecker.IsNewer(new Version(1, 10, 0), new Version(1, 9, 9)));
    }

    [Fact]
    public void AppInfo_exposes_a_semantic_display_version()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+$", AppInfo.DisplayVersion);
        Assert.Equal("shark6438/StepNote", AppInfo.Repository);
    }
}
