using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Audio;
using TheLastGate.Characters;
using TheLastGate.Config;
using TheLastGate.Hud;
using TheLastGate.Hud.Depot;
using TheLastGate.Items;
using TheLastGate.Items.Catalogue;
using TheLastGate.Macros;
using TheLastGate.Map;
using TheLastGate.Net;
using TheLastGate.Notes;
using TheLastGate.Planner;
using TheLastGate.Profiling;
using TheLastGate.Saves;
using TheLastGate.State;
using TheLastGate.Windows;
using TheLastGate.World;

namespace TheLastGate.Game;

public partial class GameScreen : Control
{
    private const string ClassicFontName = "Classic";
    private const string LauncherScene = "res://Launcher/launcher.tscn";
    private const string SpriteProbeScene = "res://World/sprite_probe.tscn";
    private const long SpriteCacheBudgetBytes = 256L * 1024 * 1024;
    private const int WorldViewIndex = 1;
    private const int ErrorFont = 0;
    private const int StatusFont = 1;

    private readonly GameSession gameSession;
    private readonly GameState gameState = new();
    private readonly NavigationKeys navigationKeys = new();
    private readonly TickPacer pacer = new();
    private readonly HashSet<string> reportedUnusualData = [];
    private readonly Stopwatch sessionClock = Stopwatch.StartNew();
    private readonly SharingReport sharingReport = new();
    private string[] characterFiles = [];
    private ServerConnection connection = null!;
    private ServerFile<DepotLayouts>? depotKeeper;
    private DepotDirectory? depots;
    private ExploredMapKeeper? exploredMap;
    private FontSets? fontSets;
    private HudView hudView = null!;
    private ConnectionState lastConnectionState;
    private LoginHandoff login = null!;
    private ServerFile<NoteSet>? mapNotes;
    private bool newCharacterSaved;
    private PacketCounter? packetCounter;
    private TickPlayback playback = null!;
    private TickProcessor processor = null!;
    private ScreenGammaLayer? screenGamma;
    private SeenItemsKeeper? seenItems;
    private Action<byte[]> sendUserData = null!;
    private CatalogueClient? sharedCatalogue;
    private ServerFile<SharedRecords>? sharedRecords;
    private CatalogueUploads? sharedUploads;
    private HashSet<AccessibilityOption> shownAccessibility = [];
    private SoundEffects soundEffects = null!;
    private SpriteLoader? sprites;
    private UserDataUpload? userDataUpload;
    private WorldView? worldView;

    public GameScreen() => gameSession = new GameSession(gameState);

    public override void _Ready()
    {
        navigationKeys.TurnOff();
        hudView = GetNode<HudView>("%HudView");
        soundEffects = GetNode<SoundEffects>("%SoundEffects");
        hudView.LeaveRequested += ReturnToLauncher;

        if (LoginHandoff.Take() is not { } startedLogin)
        {
            SetProcess(false);
            ReturnToLauncher();
            return;
        }

        login = startedLogin;
        connection = startedLogin.Connection;
        CursorShapes.Register(ClientSettings.Load().CursorScale);
        OpenExploredMap();
        OpenSeenItems();
        AddWorldView();
        playback = new TickPlayback(pacer);
        processor = new TickProcessor(gameState);

        userDataUpload = UserDataUpload.For(login.Record, gameState.Chat);
        gameState.Player.NameReceived += SaveCharacterName;
        gameState.UniqueIdReceived += UniqueIdStore.Save;
        gameState.ExitRequested += LeaveOnServerExit;
        gameState.UnusualDataSeen += ReportUnusualDataOnce;
        gameSession.MapFrames.UnusualDataSeen += ReportUnusualDataOnce;
    }

    public override void _Process(double delta)
    {
        while (connection.TryDequeueMessage(out var message))
        {
            gameState.Chat.Add(new LogLine(message, StatusFont));
        }

        SaveMapsWhenTheConnectionEnds();
        exploredMap?.Advance(TimeSpan.FromSeconds(delta));
        seenItems?.Advance(TimeSpan.FromSeconds(delta));
        sharedUploads?.Advance(TimeSpan.FromSeconds(delta));

        if (!newCharacterSaved && connection.State == ConnectionState.Connected
            && login.Handshake.CreatedKey is { } createdKey)
        {
            SaveNewCharacter(createdKey);
        }

        while (connection.TryDequeueTick(out var tick))
        {
            playback.Receive(tick);
        }

        try
        {
            var ticksPlayed = 0;
            using (Timings.Measure("tick.playback"))
            {
                playback.PlayDueTicks(
                    NowMilliseconds(),
                    payload =>
                    {
                        Timings.Recorder?.BeginTick();
                        processor.Process(payload);
                        Timings.Recorder?.EndTick();
                        gameSession.SessionCurrencies.Observe(gameState.Player, sessionClock.Elapsed);
                        ticksPlayed++;
                        SendUserData();
                    });
            }

            if (ticksPlayed > 0)
            {
                if (sprites != null)
                {
                    exploredMap?.See(gameState.Map, gameSession.MapFrames, sprites);
                }

                worldView?.Refresh();
                worldView?.RecordMovement(ticksPlayed, TickMilliseconds());
                hudView.Refresh(worldView?.SelectedCharacter ?? 0);
            }
        }
        catch (ProtocolDesyncException exception)
        {
            gameState.Chat.Add(new LogLine($"Lost track of the server's data: {exception.Message}", ErrorFont));
            connection.Disconnect();
        }
    }

    public override void _ExitTree()
    {
        Timings.Recorder = null;
        navigationKeys.TurnOn();
        exploredMap?.Save();
        mapNotes?.Save();
        depots?.Save();
        seenItems?.Save();
        sharedUploads?.Dispose();
        sharedRecords?.Save();
        sharedCatalogue?.Dispose();
        CursorShapes.Clear();
        connection?.Dispose();
        sprites?.Dispose();
    }

    private void OpenExploredMap()
    {
        var keeper = new ExploredMapKeeper(login.Server);
        gameState.MinimapBoxCleared += keeper.Recorder.ClearBox;
        gameState.SpectatingStarted += () => keeper.Recorder.Paused = true;
        gameState.SpectatingStopped += () => keeper.Recorder.Paused = false;
        exploredMap = keeper;
        mapNotes = new ServerFile<NoteSet>(login.Server);
    }

    private void OpenSeenItems()
    {
        var keeper = new SeenItemsKeeper(login.Server);
        gameState.ItemLooks.LookKept += (look, sprite) => keeper.See(look, sprite, DateTimeOffset.UtcNow);
        seenItems = keeper;
        hudView.UseItemSource(keeper);
        sharedCatalogue = new CatalogueClient(
            new HttpClientHandler(),
            CatalogueClient.LiveService,
            login.Server,
            TimeProvider.System);
        sharedRecords = new ServerFile<SharedRecords>(login.Server);
        sharedUploads = new CatalogueUploads(sharedCatalogue, keeper.Items, sharedRecords.Data);
        sharedUploads.Uploaded += ReportCatalogueUpload;
    }

    private void ReportCatalogueUpload(CatalogueUpload upload)
    {
        sharedRecords?.Save();
        sharingReport.Record(upload, DateTimeOffset.Now);
        if (sharedUploads is { Enabled: true })
        {
            hudView.ShowSharingStatus(sharingReport.Text);
        }

        LogCatalogueUpload(upload);
    }

    private void ShareSeenItems(bool shared)
    {
        if (sharedUploads == null)
        {
            return;
        }

        if (shared && !sharedUploads.Enabled)
        {
            sharingReport.Restart();
        }

        sharedUploads.Enabled = shared;
        hudView.ShowSharingStatus(shared ? sharingReport.Text : null);
    }

    private static void LogCatalogueUpload(CatalogueUpload upload)
    {
        if (upload.Status != CatalogueStatus.Ok)
        {
            GD.Print($"Shared item catalogue: upload not sent ({upload.Status}), trying again later.");
        }
        else if (upload.Accepted + upload.Rejected > 0)
        {
            GD.Print($"Shared item catalogue: {upload.Accepted} items accepted, {upload.Rejected} rejected.");
        }
    }

    // The current client saves its maps when the connection fails, in case the game is closed straight after.
    private void SaveMapsWhenTheConnectionEnds()
    {
        var connectionState = connection.State;
        if (connectionState != lastConnectionState
            && connectionState is ConnectionState.Closed or ConnectionState.Failed)
        {
            exploredMap?.Save();
            mapNotes?.Save();
            depots?.Save();
            seenItems?.Save();
        }

        lastConnectionState = connectionState;
    }

    private void ApplyClientSettings(ClientSettings settings)
    {
        soundEffects.Enabled = settings.SoundEnabled;
        soundEffects.Volume = settings.SoundVolume;
        CursorShapes.Register(settings.CursorScale);
        gameState.ItemLooks.Enabled = settings.ItemTooltips;
        gameState.Clock.Enabled = settings.GameClock;
        gameSession.UseQueue.Enabled = settings.UseQueue;
        gameSession.StubbornUse.Enabled = settings.StubbornUse;
        gameSession.DivinerCard.Enabled = settings.DivinerCard;
        gameSession.ShiftGearSwap.Enabled = settings.ShiftGearSwap;
        hudView.UseItemCatalogue(settings.CatalogueSearch ? sharedCatalogue : null);
        ShareSeenItems(settings.CatalogueUpload);

        gameSession.GiveMore.Enabled = settings.GiveMore;
        pacer.Adaptive = settings.AdaptivePacing;
        screenGamma?.ShowGamma(settings.ScreenGamma);
        if (worldView != null)
        {
            worldView.GlideMovement = settings.GlideMovement;
            worldView.PickTileDrawnUnderMouse = settings.PickTileDrawnUnderMouse;
            worldView.WorldGamma = settings.WorldGamma;
            worldView.PlainInfravision = settings.AccessibilityOn.Contains(AccessibilityOption.PlainInfravision);
        }

        ShowFonts(settings);
        ShowSwaps(settings);
    }

    private void ShowFonts(ClientSettings settings)
    {
        if (fontSets?.For(settings.FontId) is not { } fonts || fonts == hudView.Fonts)
        {
            return;
        }

        hudView.Fonts = fonts;
        if (worldView != null)
        {
            worldView.Fonts = fonts;
        }
    }

    private void ShowSwaps(ClientSettings settings)
    {
        if (sprites == null || shownAccessibility.SetEquals(settings.AccessibilityOn))
        {
            return;
        }

        shownAccessibility = [.. settings.AccessibilityOn];
        sprites.Swaps = AccessibilityOptions.SpritesFor(shownAccessibility);
        worldView?.RedrawSprites();
    }

    private static long NowMilliseconds() => Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;

    private double TickMilliseconds() =>
        pacer.MeasuredPeriodMilliseconds >= 1 ? pacer.MeasuredPeriodMilliseconds : TickPacer.NominalTickMilliseconds;

    private void AddWorldView()
    {
        if (OS.IsDebugBuild())
        {
            Timings.Recorder = new TimingRecorder();
            packetCounter = new PacketCounter();
        }

        sendUserData = Counted("UserData", connection.SendCommand);

        try
        {
            sprites = new SpriteLoader(DataPaths.Root(), SpriteCacheBudgetBytes);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"Couldn't open the sprite archives: {exception.Message}");
            return;
        }

        var characterSettings = login.Record.Settings();
        var clientSettings = ClientSettings.Load();
        fontSets = new FontSets(FontSets.ReadCatalogue(DataPaths.Root()), DataPaths.Root());
        var fonts = fontSets.For(clientSettings.FontId);
        worldView = new WorldView
        {
            State = gameState,
            Session = gameSession,
            Sprites = sprites,
            Fonts = fonts,
            SendCommand = Counted("Player", SendAction),
            PlayClick = soundEffects.PlayClick,
            PickTileDrawnUnderMouse = clientSettings.PickTileDrawnUnderMouse,
            GlideMovement = clientSettings.GlideMovement,
            WorldGamma = clientSettings.WorldGamma,
            PlainInfravision = clientSettings.AccessibilityOn.Contains(AccessibilityOption.PlainInfravision),
            ShowShadows = clientSettings.Shadows,
            ShowNames = characterSettings.ShowNames,
            ShowHealthPercent = characterSettings.ShowHealthPercent,
            ShowHealthBars = characterSettings.ShowHealthBars,
            WallHiding = characterSettings.WallHiding,
        };
        AddChild(worldView);
        MoveChild(worldView, WorldViewIndex);
        ShowSwaps(clientSettings);
        hudView.Sprites = sprites;
        hudView.Settings = characterSettings;
        hudView.ClientSettings = clientSettings;
        hudView.PlannerChoices = new CharacterFile<PlannerChoices>(login.Server, LoggedInCharacter);
        hudView.FontChoices =
        [
            new FontOption(FontChoice.ClassicId, ClassicFontName),
            .. fontSets.Available.Select(entry => new FontOption(entry.Id, entry.Name)),
        ];
        hudView.ClientSettingsChanged += () => ApplyClientSettings(clientSettings);
        hudView.SettingsChanged += () => ApplyCharacterSettings(characterSettings);
        hudView.PlayClick = soundEffects.PlayClick;
        hudView.StartAreaUse = worldView.StartAreaUse;
        hudView.ReadDebugFacts = ReadDebugFacts;
        hudView.ExploredMap = exploredMap?.Recorder.Map;
        hudView.NotesSetAsideFile = mapNotes is { WasSetAside: true } ? mapNotes.FileName : null;
        hudView.MapNotes = mapNotes?.Data;
        worldView.MapNotes = mapNotes?.Data;
        hudView.SaveMapNotes = mapNotes == null ? null : mapNotes.Save;
        depotKeeper = new ServerFile<DepotLayouts>(login.Server);
        hudView.Macros = new CharacterFile<MacroLines>(login.Server, LoggedInCharacter);
        characterFiles = clientSettings.CharacterHistory.Entries.Select(entry => entry.FilePath).ToArray();
        ShowDepots(login.Record.Key);
        hudView.Show(gameState, gameSession, fonts, Counted("Player", SendAction));
        if (Timings.Recorder != null && packetCounter != null)
        {
            hudView.ShowTimings(Timings.Recorder, packetCounter);
        }

        soundEffects.Start(DataPaths.Root(), clientSettings.SoundEnabled, clientSettings.SoundVolume);
        gameState.SoundRequested += soundEffects.PlayServerSound;
        gameState.ItemLooks.SendLook = Counted("ItemLooks", connection.SendCommand);
        gameState.ItemLooks.Enabled = clientSettings.ItemTooltips;
        gameSession.UseQueue.Enabled = clientSettings.UseQueue;
        gameSession.StubbornUse.Enabled = clientSettings.StubbornUse;
        gameSession.StubbornUse.Send = Counted("StubbornUse", connection.SendCommand);
        gameSession.DivinerCard.Enabled = clientSettings.DivinerCard;
        gameSession.DivinerCard.Send = Counted("DivinerCard", connection.SendCommand);
        gameSession.ShiftGearSwap.Enabled = clientSettings.ShiftGearSwap;
        gameSession.ShiftGearSwap.Send = Counted("ShiftGearSwap", connection.SendCommand);
        hudView.UseItemCatalogue(clientSettings.CatalogueSearch ? sharedCatalogue : null);
        ShareSeenItems(clientSettings.CatalogueUpload);

        // A queued use has already clicked when it was queued.
        gameSession.UseQueue.Send = Counted("UseQueue", SendQueued);
        gameSession.GiveMore.Enabled = clientSettings.GiveMore;
        pacer.Adaptive = clientSettings.AdaptivePacing;
        gameSession.GiveMore.Send = Counted("GiveMore", SendAction);
        gameState.ShopRefresh.Send = Counted("ShopRefresh", connection.SendCommand);
        gameState.TickReports.Send = Counted("TickReports", connection.SendCommand);
        gameState.NameRequests.Send = Counted("NameRequests", connection.SendCommand);
        gameSession.AutoWalk.Send = Counted("AutoWalk", connection.SendCommand);
        var sendBuffWatch = Counted("BuffWatch", connection.SendCommand);
        gameState.BuffWatch.Say = text =>
        {
            foreach (var packet in ChatPackets.Say(text))
            {
                sendBuffWatch(packet);
            }
        };
        var sendClock = Counted("GameClock", connection.SendCommand);
        gameState.Clock.Say = text =>
        {
            foreach (var packet in ChatPackets.Say(text))
            {
                sendClock(packet);
            }
        };
        gameState.Clock.Enabled = clientSettings.GameClock;
        screenGamma = new ScreenGammaLayer();
        AddChild(screenGamma);
        screenGamma.ShowGamma(clientSettings.ScreenGamma);
        if (SpriteProbeView.IsAvailable)
        {
            AddSpriteProbe(worldView, fonts);
        }
    }

    private void AddSpriteProbe(WorldView world, IFontSet fonts)
    {
        var probe = GD.Load<PackedScene>(SpriteProbeScene).Instantiate<SpriteProbeView>();
        probe.World = world;
        AddChild(probe);
        probe.UseFont(fonts.For(TextColour.White));
    }

    private DebugFacts ReadDebugFacts() => new(
        typeof(GameScreen).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? "",
        login.Handshake.ServerVersion,
        Engine.GetVersionInfo()["string"].AsString(),
        RenderingServer.GetVideoAdapterName(),
        RenderingServer.GetVideoAdapterVendor(),
        RenderingServer.GetVideoAdapterApiVersion(),
        playback.QueuedTicks,
        pacer.BufferTarget,
        pacer.MeasuredPeriodMilliseconds);

    private Action<byte[]> Counted(string sender, Action<byte[]> send) => CountedSend.For(packetCounter, sender, send);

    private void SendQueued(byte[] packet)
    {
        connection.SendCommand(packet);
        gameSession.StubbornUse.Sent(packet);
    }

    private void SendAction(byte[] packet)
    {
        soundEffects.PlayClickFor(packet);
        gameSession.UseQueue.Sent(packet);
        gameSession.StubbornUse.Sent(packet);
        gameState.ItemLooks.Sent(packet);

        // Using or looking at something lets the next window the server opens stay open.
        if ((ClientCommand)packet[0] is ClientCommand.Use or ClientCommand.Look)
        {
            gameSession.Pause.Cancel();
        }

        gameSession.DivinerCard.BeforeSending(packet, gameSession.CardSight());
        connection.SendCommand(packet);
    }

    // Once sent, the character is no longer changed, so the next login doesn't send it again.
    private void SendUserData()
    {
        if (userDataUpload?.Tick() is not { } packet)
        {
            return;
        }

        sendUserData(packet);
        if (userDataUpload.Done)
        {
            userDataUpload = null;
            login.Record.Changed = false;
            CharacterStore.Save(login.Record);
        }
    }

    private void SaveNewCharacter(LoginKey createdKey)
    {
        newCharacterSaved = true;
        var record = login.Record;
        record.Key = createdKey;
        var settings = record.Settings();
        settings.SetStartingHotbar(CharacterRace.FromNumber(createdKey.Race).Class);
        record.Store(settings);
        CharacterStore.Save(record);
        ShowDepots(createdKey);
    }

    private void ShowDepots(LoginKey loggedIn)
    {
        if (depotKeeper == null)
        {
            return;
        }

        depots = new DepotDirectory(
            depotKeeper,
            CharacterRace.FromNumber(loggedIn.Race).Season,
            DepotCharacters.FromHistory(loggedIn, characterFiles, DepotCharacters.ReadKey));
        hudView.Depots = depots;
    }

    private void ApplyCharacterSettings(CharacterSettings settings)
    {
        if (worldView != null)
        {
            worldView.ShowNames = settings.ShowNames;
            worldView.ShowHealthPercent = settings.ShowHealthPercent;
            worldView.ShowHealthBars = settings.ShowHealthBars;
            worldView.WallHiding = settings.WallHiding;
            worldView.Refresh();
        }

        login.Record.Store(settings);
        CharacterStore.Save(login.Record);
    }

    private CharacterId LoggedInCharacter() => new(login.Record.Key.UserNumber, login.Record.Key.Name);

    private void SaveCharacterName()
    {
        var record = login.Record;
        var renamed = record.Key.Name != gameState.Player.Name;
        record.Key = record.Key with { Name = gameState.Player.Name, Race = gameState.Player.Race };
        CharacterStore.Save(record);
        if (renamed)
        {
            ShowDepots(record.Key);
        }
    }

    private void ReportUnusualDataOnce(string description)
    {
        if (reportedUnusualData.Add(description))
        {
            GD.PushWarning(description);
        }
    }

    private void LeaveOnServerExit(ServerExit exit)
    {
        gameState.Chat.Add(new LogLine(" ", StatusFont));
        gameState.Chat.Add(new LogLine($"EXIT: {exit.Reason}", StatusFont));
        connection.Disconnect();
        hudView.ServerEnded(exit.Code);
    }

    private void ReturnToLauncher() => GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, LauncherScene);
}
