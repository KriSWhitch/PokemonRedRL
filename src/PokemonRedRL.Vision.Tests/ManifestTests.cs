using PokemonRedRL.ControlPanel.Models;
using PokemonRedRL.ControlPanel.Services;
using System.Security.Cryptography;
using System.Text.Json;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public class ManifestTests
{
    [Fact]
    public void InputSnapshotWritesCapturedBytesAfterSourceChanges()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var source = Path.Combine(directory, "input");
            byte[] selected = [1, 2, 3, 4];
            File.WriteAllBytes(source, selected);
            var snapshot = ManagedInputSnapshot.Capture(source, 4);
            File.WriteAllBytes(source, [9, 8, 7, 6]);
            using var output = new MemoryStream();

            snapshot.WriteTo(output);

            Assert.Equal(selected, output.ToArray());
            Assert.Equal(Convert.ToHexString(SHA256.HashData(selected)), snapshot.Sha256);
            Assert.Equal(4, snapshot.Length);
            Assert.Equal(new byte[] { 9, 8, 7, 6 }, File.ReadAllBytes(source));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public void InputSnapshotRejectsOversizeAndMissingSource()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var source = Path.Combine(directory, "input");
            File.WriteAllBytes(source, [1, 2, 3]);
            Assert.Throws<InvalidDataException>(() => ManagedInputSnapshot.Capture(source, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => ManagedInputSnapshot.Capture(source, -1));
            Assert.Throws<FileNotFoundException>(() => ManagedInputSnapshot.Capture(Path.Combine(directory, "missing"), 3));
            Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(source));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public void InputSnapshotRejectsAnExistingWindowsWriter()
    {
        if (!OperatingSystem.IsWindows()) return;
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var source = Path.Combine(directory, "input");
            File.WriteAllBytes(source, [1, 2, 3]);
            using var writer = new FileStream(source, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
            Assert.Throws<IOException>(() => ManagedInputSnapshot.Capture(source, 3));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public void ManagedStartupProfileRoundTripsWithoutStartingAnything()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "profile.json");
            var profile = new ManagedStartupProfile
            {
                Enabled = true,
                RomPath = @"C:\inputs\game.gb",
                StatePath = @"C:\inputs\exact.ss4",
                BatterySavePath = @"C:\inputs\battery.sav",
                ScriptPaths = [@"C:\scripts\bridge.lua", @"C:\scripts\support.lua"],
                SlotCount = 2,
                BasePort = 12345,
                RuntimeRoot = @"C:\runs"
            };

            ManagedStartupProfileStore.SaveNew(path, profile);
            var restored = ManagedStartupProfileStore.Load(path);

            Assert.True(restored.Enabled);
            Assert.Equal(profile.RomPath, restored.RomPath);
            Assert.Equal(profile.StatePath, restored.StatePath);
            Assert.Equal(profile.BatterySavePath, restored.BatterySavePath);
            Assert.Equal(profile.ScriptPaths, restored.ScriptPaths);
            Assert.Equal(2, restored.SlotCount);
            Assert.Equal(12345, restored.BasePort);
            Assert.Equal(profile.RuntimeRoot, restored.RuntimeRoot);
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public void InvalidEnabledProfileDoesNotReplaceSavedProfile()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "profile.json");
            ManagedStartupProfileStore.SaveNew(path, new ManagedStartupProfile());
            var before = File.ReadAllBytes(path);
            var invalid = new ManagedStartupProfile { Enabled = true, SlotCount = 2, BasePort = 65535 };

            Assert.Throws<InvalidDataException>(() => ManagedStartupProfileStore.SaveNew(path, invalid));
            Assert.Equal(before, File.ReadAllBytes(path));
            Assert.False(ManagedStartupProfileStore.Load(path).Enabled);
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"Version\":1,\"Enabled\":false,\"Unexpected\":true}")]
    public void MalformedProfilesNeverLoad(string json)
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "profile.json");
            File.WriteAllText(path, json);
            Assert.Throws<JsonException>(() => ManagedStartupProfileStore.Load(path));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Theory]
    [InlineData("{\"Version\":2,\"Enabled\":false}")]
    [InlineData("{\"Version\":1,\"Enabled\":true,\"RomPath\":\"x\",\"ScriptPaths\":null}")]
    [InlineData("{\"Version\":1,\"Enabled\":false,\"Enabled\":true}")]
    [InlineData("null")]
    public void UnsupportedOrInvalidProfilesNeverLoad(string json)
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "profile.json");
            File.WriteAllText(path, json);
            Assert.Throws<InvalidDataException>(() => ManagedStartupProfileStore.Load(path));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Theory]
    [InlineData(0, 12345)]
    [InlineData(51, 12345)]
    [InlineData(2, 65535)]
    [InlineData(1, 0)]
    public void InvalidPortRangesCannotBeSaved(int slots, int port)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var profile = new ManagedStartupProfile
        {
            Enabled = true,
            RomPath = "game.gb",
            RuntimeRoot = "runs",
            ScriptPaths = ["bridge.lua"],
            SlotCount = slots,
            BasePort = port
        };
        Assert.Throws<InvalidDataException>(() => ManagedStartupProfileStore.SaveNew(path, profile));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void DuplicateScriptsAndOversizedProfilesAreRejected()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "profile.json");
            var profile = new ManagedStartupProfile { ScriptPaths = ["bridge.lua", "BRIDGE.lua"] };
            Assert.Throws<InvalidDataException>(() => ManagedStartupProfileStore.SaveNew(path, profile));
            Assert.False(File.Exists(path));

            File.WriteAllText(path, new string('x', 65537));
            Assert.Throws<InvalidDataException>(() => ManagedStartupProfileStore.Load(path));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public void ProfileSaveNeverReplacesExistingFiles()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "existing-file");
            byte[] original = [0, 1, 2, 3];
            File.WriteAllBytes(path, original);

            Assert.Throws<IOException>(() => ManagedStartupProfileStore.SaveNew(path, new ManagedStartupProfile()));
            Assert.Equal(original, File.ReadAllBytes(path));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public void AttachedIdentityPersistsAndAtomicSaveLeavesNoTemporaryFiles()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var service = new RunManifestService();
            var manifest = service.CreateRun(directory, "fixture.gb", 2, 12345,
                LaunchMode.ManualAttach, SpeedProfile.Normal);
            var path = Path.Combine(manifest.RunDirectory, "manifest.json");
            manifest.Agents[1].EmulatorProcessId = 102;
            manifest.Agents[1].WindowHandle = 222;
            service.Save(manifest);
            var loaded = service.Load(path);
            Assert.Equal(222, loaded.Agents[1].WindowHandle);
            var binding = FrameBinding.Load(path, 1, "127.0.0.1", 12346, new FrameRegion(0, 0, 160, 144));
            Assert.Equal(102, binding.ProcessId);
            Assert.Empty(Directory.GetFiles(manifest.RunDirectory, "*.tmp"));
        }
        finally { Directory.Delete(directory, true); }
    }
}