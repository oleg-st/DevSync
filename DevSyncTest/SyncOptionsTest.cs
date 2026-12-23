using DevSync;
using DevSyncLib;
using DevSyncTest.Command;
using System;
using System.IO;
using Xunit;

namespace DevSyncTest;

public class SyncOptionsTest : IDisposable
{
    private readonly string _directory;

    public SyncOptionsTest()
    {
        _directory = Path.Combine(Path.GetTempPath(), "devsync-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }
    }

    [Fact]
    public void ReadsClassicRealsyncFile()
    {
        WriteRealsync("""
            local = /tmp/project
            host = storage.example
            user = alice
            remote = /var/www/project
            exclude = .git
            """);

        var options = SyncOptions.CreateFromRealsyncDirectory(_directory, LoggerHelper.DummyLogger);

        Assert.Equal(Path.GetFullPath("/tmp/project"), options.SourcePath);
        Assert.Equal("storage.example", options.Host);
        Assert.Equal("alice", options.UserName);
        Assert.Equal("/var/www/project", options.DestinationPath);
        Assert.Equal([".git"], options.ExcludeList);
    }

    [Fact]
    public void ReadsDevSyncVariablesFromDotEnv()
    {
        WriteRealsync("""
            exclude = .git
            exclude = .env
            """);
        File.WriteAllText(Path.Combine(_directory, ".env"), """
            VITE_DEV_PORT=5173
            DEVSYNC_LOCAL=/tmp/from-env
            DEVSYNC_HOST=storage.sedmsk
            DEVSYNC_USER=aleksandr.bragin
            DEVSYNC_REMOTE=/var/www/bragin83-short-tasks
            """);

        var options = SyncOptions.CreateFromRealsyncDirectory(_directory, LoggerHelper.DummyLogger);

        Assert.Equal(Path.GetFullPath("/tmp/from-env"), options.SourcePath);
        Assert.Equal("storage.sedmsk", options.Host);
        Assert.Equal("aleksandr.bragin", options.UserName);
        Assert.Equal("/var/www/bragin83-short-tasks", options.DestinationPath);
        Assert.Equal([".git", ".env"], options.ExcludeList);
    }

    [Fact]
    public void EnvOverridesRealsyncConnectionSettings()
    {
        WriteRealsync("""
            local = /tmp/from-realsync
            host = old.host
            user = old.user
            remote = /var/www/old
            exclude = tmp
            """);
        File.WriteAllText(Path.Combine(_directory, ".env"), """
            DEVSYNC_LOCAL=/tmp/from-env
            DEVSYNC_HOST=storage.sedmsk
            DEVSYNC_USER=aleksandr.bragin
            DEVSYNC_REMOTE=/var/www/bragin83-short-tasks
            """);

        var options = SyncOptions.CreateFromRealsyncDirectory(_directory, LoggerHelper.DummyLogger);

        Assert.Equal(Path.GetFullPath("/tmp/from-env"), options.SourcePath);
        Assert.Equal("storage.sedmsk", options.Host);
        Assert.Equal("aleksandr.bragin", options.UserName);
        Assert.Equal("/var/www/bragin83-short-tasks", options.DestinationPath);
        Assert.Equal(["tmp"], options.ExcludeList);
    }

    [Fact]
    public void ThrowsWhenConnectionSettingsAreMissing()
    {
        WriteRealsync("exclude = .git");

        var exception = Assert.Throws<SyncException>(() =>
            SyncOptions.CreateFromRealsyncDirectory(_directory, LoggerHelper.DummyLogger));

        Assert.Contains("DEVSYNC_HOST", exception.Message);
    }

    private void WriteRealsync(string content)
    {
        File.WriteAllText(Path.Combine(_directory, ".realsync"), content);
    }
}
