using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PokemonRedRL.ControlPanel.Models;
using PokemonRedRL.ControlPanel.Services;

namespace PokemonRedRL.ControlPanel.ViewModels;

/// <summary>
/// Windowless managed emulators: the saved startup profile, owned host sessions and their previews.
/// Agents are only started by an explicit command, never by application startup.
/// </summary>
public sealed class ManagedStartupViewModel : ViewModelBase, IDisposable
{
    private readonly IAgentProcessManager _agents;
    private readonly ObservableCollection<AgentTileViewModel> _tiles;
    private readonly Action _tilesReset;
    private readonly Func<bool> _manualRunActive;
    private readonly string _profilePath;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _previewTimer;
    private readonly Dictionary<int, ManagedEmulatorSession> _sessions = [];
    private readonly Dictionary<ManagedEmulatorSession, FrameFreshness> _freshness = [];
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    private CancellationTokenSource? _starting;
    private bool _stopping;
    private bool _capturing;
    private readonly HashSet<int> _liveAgents = [];
    private bool _disposed;

    public ManagedStartupViewModel(IAgentProcessManager agents, ObservableCollection<AgentTileViewModel> tiles,
        Action tilesReset, Func<bool> manualRunActive, string? profilePath = null)
    {
        _agents = agents;
        _tiles = tiles;
        _tilesReset = tilesReset;
        _manualRunActive = manualRunActive;
        _profilePath = profilePath ?? ManagedStartupProfileStore.DefaultPath;
        _previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _previewTimer.Tick += async (_, _) => await RefreshPreviewsAsync();
        _agents.AgentExited += OnAgentExited;

        SaveCommand = new RelayCommand(_ => SaveProfile());
        StartEmulatorsCommand = new RelayCommand(async _ => await StartEmulatorsAsync(), _ => !IsActive && !_manualRunActive());
        StopEmulatorsCommand = new RelayCommand(async _ => await StopEmulatorsAsync(), _ => IsActive && !_stopping);
        StartAgentsCommand = new RelayCommand(_ => StartAgents(), _ => AllReady && _liveAgents.Count == 0);
        StopAgentsCommand = new RelayCommand(_ => StopAgents(), _ => _liveAgents.Count > 0);
    }

    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }
    private bool _enabled;
    public string RomPath { get => _romPath; set => SetField(ref _romPath, value); }
    private string _romPath = string.Empty;
    public string StatePath { get => _statePath; set => SetField(ref _statePath, value); }
    private string _statePath = string.Empty;
    public string BatterySavePath { get => _batterySavePath; set => SetField(ref _batterySavePath, value); }
    private string _batterySavePath = string.Empty;
    public string ScriptPaths { get => _scriptPaths; set => SetField(ref _scriptPaths, value); }
    private string _scriptPaths = string.Empty;
    public int SlotCount { get => _slotCount; set => SetField(ref _slotCount, Math.Clamp(value, 1, 50)); }
    private int _slotCount = 1;
    public int BasePort { get => _basePort; set => SetField(ref _basePort, value); }
    private int _basePort = 12345;
    public string RuntimeRoot { get => _runtimeRoot; set => SetField(ref _runtimeRoot, value); }
    private string _runtimeRoot = Path.Combine(
        Path.GetDirectoryName(ManagedStartupProfileStore.DefaultPath)!, "managed-runs");
    public string HostDirectory { get => _hostDirectory; set => SetField(ref _hostDirectory, value); }
    private string _hostDirectory = string.Empty;

    public string Status { get => _status; private set => SetField(ref _status, value); }
    private string _status = "Managed emulators are stopped.";

    /// <summary>True while hosts are starting, running or still shutting down.</summary>
    public bool IsActive => _starting is not null || _stopping || _sessions.Count > 0;

    private bool AllReady => _starting is null && _sessions.Count > 0 && _sessions.Count == _tiles.Count &&
                             _sessions.Values.All(session => session.IsAlive);

    public RelayCommand SaveCommand { get; }
    public RelayCommand StartEmulatorsCommand { get; }
    public RelayCommand StopEmulatorsCommand { get; }
    public RelayCommand StartAgentsCommand { get; }
    public RelayCommand StopAgentsCommand { get; }

    /// <summary>Loads the saved profile and, only when it is enabled, starts its emulators.</summary>
    public async Task InitializeAsync()
    {
        if (!File.Exists(_profilePath)) return;
        ManagedStartupProfile profile;
        try
        {
            profile = ManagedStartupProfileStore.Load(_profilePath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException
                                          or System.Text.Json.JsonException)
        {
            Status = $"Saved profile not loaded: {error.Message}";
            return;
        }
        Enabled = profile.Enabled;
        RomPath = profile.RomPath;
        StatePath = profile.StatePath ?? string.Empty;
        BatterySavePath = profile.BatterySavePath ?? string.Empty;
        ScriptPaths = string.Join(Environment.NewLine, profile.ScriptPaths);
        SlotCount = profile.SlotCount;
        BasePort = profile.BasePort;
        RuntimeRoot = profile.RuntimeRoot;
        HostDirectory = profile.HostDirectory ?? string.Empty;
        if (profile.Enabled) await StartAsync(profile);
    }

    private ManagedStartupProfile BuildProfile(bool enabled)
    {
        static string? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().Trim('"');
        return new ManagedStartupProfile
        {
            Enabled = enabled,
            RomPath = Optional(RomPath) ?? string.Empty,
            StatePath = Optional(StatePath),
            BatterySavePath = Optional(BatterySavePath),
            ScriptPaths = ScriptPaths.Split('\n').Select(Optional).OfType<string>().ToList(),
            SlotCount = SlotCount,
            BasePort = BasePort,
            RuntimeRoot = Optional(RuntimeRoot) ?? string.Empty,
            HostDirectory = Optional(HostDirectory)
        };
    }

    private void SaveProfile()
    {
        try
        {
            ManagedStartupProfileStore.Save(_profilePath, BuildProfile(Enabled));
            Status = Enabled
                ? "Profile saved. Its emulators start when the control panel opens."
                : "Profile saved. Automatic startup is disabled.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Status = $"Profile not saved: {error.Message}";
        }
    }

    private Task StartEmulatorsAsync() => StartAsync(BuildProfile(enabled: true));

    private async Task StartAsync(ManagedStartupProfile profile)
    {
        if (IsActive || _manualRunActive()) return;
        var starting = _starting = new CancellationTokenSource();
        Status = "Starting managed emulators...";
        ResetTiles(profile);
        CommandManager.InvalidateRequerySuggested();
        var progress = new Progress<(int Index, string Status)>(update =>
        {
            if (_starting != starting) return;
            var tile = _tiles.FirstOrDefault(item => item.Index == update.Index);
            if (tile is not null) tile.ManagedStatus = update.Status;
        });
        try
        {
            var token = starting.Token;
            var results = await Task.Run(() => ManagedSessionLauncher.StartAsync(profile, progress, token));
            if (_disposed || token.IsCancellationRequested)
            {
                foreach (var result in results)
                    if (result.Session is not null) await result.Session.DisposeAsync();
                throw new OperationCanceledException(token);
            }
            foreach (var result in results)
            {
                var tile = _tiles.First(item => item.Index == result.Index);
                if (result.Session is { } session)
                {
                    _sessions[result.Index] = session;
                    tile.ManagedStatus = "ready";
                    tile.ConnectionState = AgentConnectionState.Ready;
                    tile.Slot.EmulatorProcessId = session.ProcessId;
                    tile.Slot.FramePipeName = session.FramePipeName;
                    // Stable across restarts: the agent keeps its model files in its working directory.
                    tile.Slot.RuntimeDirectory = Directory.CreateDirectory(
                        Path.Combine(profile.RuntimeRoot, "agents", $"slot-{result.Index}")).FullName;
                    _ = WatchExitAsync(session);
                }
                else
                {
                    tile.ManagedStatus = "failed";
                    tile.ConnectionState = AgentConnectionState.Error;
                    tile.ErrorMessage = result.Error;
                }
            }
            Status = $"{_sessions.Count} of {results.Count} managed emulators ready. Agents are not started.";
            if (_sessions.Count > 0) _previewTimer.Start();
        }
        catch (OperationCanceledException)
        {
            MarkStopped();
            Status = "Startup cancelled.";
        }
        catch (ManagedStartupException error)
        {
            foreach (var tile in _tiles)
            {
                tile.ManagedStatus = "failed";
                tile.ErrorMessage = $"{error.Stage}: {error.Message}";
            }
            Status = $"Startup failed at {error.Stage}: {error.Message}";
        }
        finally
        {
            if (_starting == starting) _starting = null;
            starting.Dispose();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void ResetTiles(ManagedStartupProfile profile)
    {
        _tiles.Clear();
        for (var index = 0; index < profile.SlotCount; index++)
        {
            _tiles.Add(new AgentTileViewModel(new AgentSlot { Index = index, Port = profile.BasePort + index })
            {
                ManagedStatus = "pending"
            });
        }
        _tilesReset();
    }

    private async Task WatchExitAsync(ManagedEmulatorSession session)
    {
        await session.Exited;
        await _dispatcher.InvokeAsync(() =>
        {
            // A session we removed ourselves was stopped on purpose.
            if (_disposed || !_sessions.TryGetValue(session.Index, out var current) || current != session) return;
            var tile = _tiles.FirstOrDefault(item => item.Index == session.Index);
            if (tile is null) return;
            _agents.StopAgent(session.Index);
            _liveAgents.Remove(session.Index);
            tile.ManagedStatus = "failed";
            tile.ConnectionState = AgentConnectionState.Error;
            tile.PreviewImage = null;
            tile.ErrorMessage = "The emulator host exited. Stop and start the emulators to retry.";
            Status = $"Emulator {session.Index} exited unexpectedly.";
            CommandManager.InvalidateRequerySuggested();
        });
    }

    private async Task RefreshPreviewsAsync()
    {
        if (_capturing) return;
        _capturing = true;
        try
        {
            foreach (var (index, session) in _sessions.ToArray())
            {
                var tile = _tiles.FirstOrDefault(item => item.Index == index);
                if (tile is null || !session.IsAlive) continue;
                try
                {
                    var frame = await Task.Run(() => session.CaptureAsync());
                    // Stopped while this capture was in flight.
                    if (!_sessions.ContainsValue(session)) continue;
                    if (!_freshness.TryGetValue(session, out var freshness))
                        _freshness[session] = freshness = new FrameFreshness(TimeSpan.FromSeconds(1));
                    if (freshness.IsStale(frame.Sequence, _clock.Elapsed))
                    {
                        tile.PreviewImage = null;
                        tile.ErrorMessage = StaleFrame;
                        continue;
                    }
                    if (tile.ErrorMessage == StaleFrame) tile.ErrorMessage = null;
                    var image = BitmapSource.Create(ManagedEmulatorSession.Width, ManagedEmulatorSession.Height,
                        96, 96, PixelFormats.Rgb24, null, frame.Rgb, ManagedEmulatorSession.Width * 3);
                    image.Freeze();
                    tile.PreviewImage = image;
                }
                catch (Exception error) when (error is IOException or OperationCanceledException
                                                  or ObjectDisposedException or InvalidOperationException)
                {
                    tile.PreviewImage = null;
                    tile.ErrorMessage = $"No live frame: {error.Message}";
                }
            }
        }
        finally
        {
            _capturing = false;
        }
    }

    private void StartAgents()
    {
        _liveAgents.Clear();
        foreach (var tile in _tiles)
        {
            tile.ErrorMessage = null;
            var started = _agents.StartAgent(tile.Slot);
            tile.Slot.Status = started ? AgentSlotStatus.Running : AgentSlotStatus.Error;
            if (started) _liveAgents.Add(tile.Index);
        }
        Status = _liveAgents.Count > 0
            ? "Agents started on the managed emulators."
            : "No agent could be started. See the agent log.";
        CommandManager.InvalidateRequerySuggested();
    }

    private void OnAgentExited(object? sender, AgentExitedEventArgs e)
    {
        var dispatcher = _previewTimer.Dispatcher;
        if (!dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(() => OnAgentExited(sender, e));
            return;
        }
        if (!_liveAgents.Remove(e.AgentIndex) || _liveAgents.Count > 0) return;
        Status = "All agents have exited. Emulators keep running.";
        CommandManager.InvalidateRequerySuggested();
    }

    private void StopAgents()
    {
        _agents.StopAll();
        foreach (var tile in _tiles) tile.Slot.Status = AgentSlotStatus.Stopped;
        _liveAgents.Clear();
        Status = "Agents stopped. Emulators keep running.";
        CommandManager.InvalidateRequerySuggested();
    }

    private async Task StopEmulatorsAsync()
    {
        if (_starting is { } starting)
        {
            await starting.CancelAsync();
            Status = "Cancelling startup...";
            return;
        }
        if (_liveAgents.Count > 0) StopAgents();
        _previewTimer.Stop();
        var sessions = _sessions.Values.ToList();
        _sessions.Clear();
        _freshness.Clear();
        _stopping = true;
        MarkStopped();
        Status = "Stopping managed emulators...";
        CommandManager.InvalidateRequerySuggested();
        try
        {
            await DisposeSessionsAsync(sessions);
            Status = "Managed emulators are stopped.";
        }
        finally
        {
            _stopping = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void MarkStopped()
    {
        foreach (var tile in _tiles)
        {
            tile.ManagedStatus = "stopped";
            tile.Slot.FramePipeName = null;
            tile.ConnectionState = AgentConnectionState.Disconnected;
            tile.PreviewImage = null;
        }
    }

    // Runs off the UI thread so that window shutdown can block on it without deadlocking.
    private static Task DisposeSessionsAsync(List<ManagedEmulatorSession> sessions) => Task.Run(async () =>
    {
        foreach (var session in sessions) await session.DisposeAsync();
    });

    private const string StaleFrame = "No live frame: the emulator stopped rendering.";

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _previewTimer.Stop();
        _starting?.Cancel();
        var sessions = _sessions.Values.ToList();
        _sessions.Clear();
        DisposeSessionsAsync(sessions).GetAwaiter().GetResult();
    }
}
