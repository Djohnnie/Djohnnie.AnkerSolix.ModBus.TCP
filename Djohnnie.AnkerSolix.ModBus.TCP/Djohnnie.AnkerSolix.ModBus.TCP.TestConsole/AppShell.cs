using Djohnnie.AnkerSolix.ModBus.TCP.Constants;
using Djohnnie.AnkerSolix.ModBus.TCP.Enums;
using Djohnnie.AnkerSolix.ModBus.TCP.Model;
using Djohnnie.AnkerSolix.ModBus.TCP.TestConsole.Registry;
using Djohnnie.AnkerSolix.ModBus.TCP.Types;
using Spectre.Console;
using System.Globalization;
using System.Reflection;

namespace Djohnnie.AnkerSolix.ModBus.TCP.TestConsole;

/// <summary>
/// Spectre.Console interactive shell for the Anker SOLIX MODBUS TCP library.
/// Navigates register groups via nested selection menus and supports both
/// reading (single or all) and writing (with enum or numeric prompts), plus the
/// typed SDK models, SDK commands and a live monitor.
/// </summary>
public sealed class AppShell
{
    private static readonly MethodInfo _readMethod =
        typeof(IModbusClient).GetMethod(nameof(IModbusClient.ReadRegisterAsync))!;

    private readonly string _ip;
    private readonly int _port;
    private readonly byte _unitId;
    private ModbusClient? _client;
    private AnkerSolixClient? _sdkClient;

    public AppShell(string ip, int port, byte unitId)
    {
        _ip = ip;
        _port = port;
        _unitId = unitId;
    }

    // =========================================================================
    // Entry point
    // =========================================================================

    public async Task RunAsync()
    {
        ShowBanner();

        if (!await ConnectAsync())
        {
            AnsiConsole.MarkupLine("[red]Could not connect. Exiting.[/]");
            return;
        }

        await MainMenuLoopAsync();

        _client?.Disconnect();
        _client?.Dispose();
        _sdkClient = null;
        AnsiConsole.MarkupLine("\n[dim]Disconnected. Goodbye![/]");
    }

    // =========================================================================
    // Connection
    // =========================================================================

    private async Task<bool> ConnectAsync()
    {
        _client = new ModbusClient(_ip, _port, _unitId);

        bool success = false;

        await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("green"))
            .StartAsync($"Connecting to [yellow]{_ip}:{_port}[/] (unit {_unitId})…", async ctx =>
            {
                try
                {
                    await _client.ConnectAsync();
                    ctx.Status("[green]Connected![/]");
                    _sdkClient = new AnkerSolixClient(_client!, new BatchReader(_client!));
                    success = true;
                }
                catch (Exception ex)
                {
                    ctx.Status($"[red]Failed: {Markup.Escape(ex.Message)}[/]");
                }
            });

        if (success)
            AnsiConsole.MarkupLine($"[green]✓[/] Connected to [yellow]{_ip}:{_port}[/]\n");
        else
            AnsiConsole.MarkupLine($"[red]✗[/] Could not reach [yellow]{_ip}:{_port}[/]\n");

        return success;
    }

    // =========================================================================
    // Main menu
    // =========================================================================

    private async Task MainMenuLoopAsync()
    {
        while (true)
        {
            AnsiConsole.Write(new Rule("[bold]Main Menu[/]").RuleStyle("grey").LeftJustified());

            const string sdkEntry = "SDK Data Models  [dim]⚡[/]";
            const string commandsEntry = "SDK Commands  [dim]⚙[/]";
            const string liveEntry = "Live Monitor  [dim]⏱[/]";

            var choices = RegisterRegistry.Groups
                .Select(g => $"{g.Name}  [dim]{(g.HasWritable ? "R/W" : "R")}[/]")
                .Prepend(liveEntry)
                .Prepend(commandsEntry)
                .Prepend(sdkEntry)
                .Append("[dim]Exit[/]")
                .ToList();

            var selection = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Select a [green]menu[/] to explore:")
                    .PageSize(14)
                    .HighlightStyle(Style.Parse("green bold"))
                    .AddChoices(choices));

            if (selection.StartsWith("[dim]Exit[/]"))
                break;

            switch (selection)
            {
                case sdkEntry:
                    await SdkMenuLoopAsync();
                    continue;
                case commandsEntry:
                    await CommandsMenuLoopAsync();
                    continue;
                case liveEntry:
                    await LiveMonitorAsync();
                    continue;
            }

            // Offset by 3 because we prepended the SDK, commands and live entries.
            var index = choices.IndexOf(selection) - 3;
            var group = RegisterRegistry.Groups[index];
            await GroupMenuLoopAsync(group);
        }
    }

    // =========================================================================
    // Group submenu
    // =========================================================================

    private async Task GroupMenuLoopAsync(RegisterGroup group)
    {
        while (true)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.Write(new Rule($"[bold]{Markup.Escape(group.Name)}[/]").RuleStyle("blue").LeftJustified());
            AnsiConsole.MarkupLine($"[dim]{Markup.Escape(group.Description)}[/]\n");

            var options = new List<string> { "Read all registers", "Read a specific register" };
            if (group.HasWritable)
                options.Add("Write a register");
            options.Add("< Back");

            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("What would you like to do?")
                    .HighlightStyle(Style.Parse("blue bold"))
                    .AddChoices(options));

            switch (choice)
            {
                case "Read all registers":
                    await ReadAllRegistersAsync(group);
                    break;
                case "Read a specific register":
                    await ReadSingleRegisterAsync(group);
                    break;
                case "Write a register":
                    await WriteRegisterAsync(group);
                    break;
                default:
                    return;
            }
        }
    }

    // =========================================================================
    // Read – all registers in the group
    // =========================================================================

    private async Task ReadAllRegistersAsync(RegisterGroup group)
    {
        AnsiConsole.WriteLine();
        var results = new List<(RegisterEntry Entry, ModbusType? Value, string? Error)>();

        // Collect definitions for this group, then read in optimised batches.
        var definitions = group.Entries
            .Select(GetDefinition)
            .OfType<RegisterDefinition>()
            .ToList();

        BatchResult? batchResult = null;

        await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("blue"))
            .StartAsync($"Reading {group.Entries.Count} register(s) in batches…", async _ =>
            {
                var reader = new BatchReader(_client!);
                batchResult = await reader.ReadBatchAsync(definitions);
            });

        foreach (var entry in group.Entries)
        {
            var def = GetDefinition(entry);
            if (def is null)
            {
                results.Add((entry, null, "No definition found"));
                continue;
            }

            if (batchResult!.TryGet<ModbusType>(def.Address, out var value))
                results.Add((entry, value, null));
            else
                results.Add((entry, null, batchResult.GetError(def.Address)?.Message ?? "Not returned"));
        }

        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderStyle(Style.Parse("grey"))
            .AddColumn(new TableColumn("[bold]Address[/]").Centered())
            .AddColumn(new TableColumn("[bold]FC[/]").Centered())
            .AddColumn(new TableColumn("[bold]Name[/]"))
            .AddColumn(new TableColumn("[bold]Value[/]").RightAligned())
            .AddColumn(new TableColumn("[bold]Units[/]").Centered())
            .AddColumn(new TableColumn("[bold]Description[/]"));

        foreach (var (entry, value, error) in results)
        {
            var def = GetDefinition(entry);
            var addr = $"{entry.Address}";
            var fc = def is null ? "" : FunctionCodeLabel(def.Kind);
            var name = def?.Name ?? "?";
            var units = def?.Units ?? "";
            var desc = TruncateDescription(def?.Description ?? "");

            if (error is not null)
            {
                table.AddRow(
                    $"[grey]{addr}[/]",
                    $"[grey]{fc}[/]",
                    $"[grey]{Markup.Escape(name)}[/]",
                    $"[red]{Markup.Escape(error)}[/]",
                    "",
                    "");
                continue;
            }

            table.AddRow(
                $"[grey]{addr}[/]",
                $"[grey]{fc}[/]",
                Markup.Escape(name),
                $"[yellow]{Markup.Escape(FormatValue(value, entry))}[/]",
                $"[dim]{Markup.Escape(def?.Gain > 1 ? "" : units)}[/]",
                $"[dim]{Markup.Escape(desc)}[/]");

            if (def is not null && ComputeGainedValue(value, def) is double gained)
            {
                table.AddRow(
                    "",
                    "",
                    $"[dim]  └ ÷ {def.Gain}[/]",
                    $"[cyan]{Markup.Escape(gained.ToString("0.0", CultureInfo.InvariantCulture))}[/]",
                    $"[dim]{Markup.Escape(units)}[/]",
                    "");
            }
        }

        AnsiConsole.Write(table);
        PressAnyKey();
    }

    // =========================================================================
    // Read – single register
    // =========================================================================

    private async Task ReadSingleRegisterAsync(RegisterGroup group)
    {
        AnsiConsole.WriteLine();
        var entry = PromptSelectRegister("Select the register to [green]read[/]:", group, writableOnly: false);
        if (entry is null) return;

        ModbusType? result = null;
        string? error = null;

        await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("green"))
            .StartAsync("Reading…", async _ =>
            {
                try { result = await ExecuteReadAsync(entry); }
                catch (Exception ex) { error = ex.Message; }
            });

        var def = GetDefinition(entry);

        AnsiConsole.WriteLine();
        if (error is not null)
        {
            AnsiConsole.Write(new Panel($"[red]{Markup.Escape(error)}[/]")
                .Header($"[red]Error – {Markup.Escape(def?.Name ?? "?")}[/]")
                .BorderStyle(Style.Parse("red")));
        }
        else
        {
            var gained = def is null ? null : ComputeGainedValue(result, def);
            var lines = new List<string>
            {
                $"[bold]Address:[/] [yellow]{entry.Address}[/]  ([dim]0x{entry.Address:X4}, {(def is null ? "?" : FunctionCodeLabel(def.Kind))}[/])",
                $"[bold]Value:[/]   [green]{Markup.Escape(FormatValue(result, entry))}[/]" +
                    (gained is null && !string.IsNullOrEmpty(def?.Units) ? $"  [dim]{Markup.Escape(def.Units)}[/]" : ""),
            };
            if (gained is double g)
                lines.Add($"[bold]Scaled:[/]  [cyan]{g.ToString("0.0", CultureInfo.InvariantCulture)}[/]  [dim]{Markup.Escape(def!.Units)} (÷ {def.Gain})[/]");
            if (!string.IsNullOrEmpty(def?.Description))
                lines.Add($"\n[dim]{Markup.Escape(def.Description)}[/]");

            AnsiConsole.Write(new Panel(string.Join("\n", lines))
                .Header($"[bold]{Markup.Escape(def?.Name ?? "?")}[/]")
                .BorderStyle(Style.Parse("green")));
        }

        PressAnyKey();
    }

    // =========================================================================
    // Write – single register
    // =========================================================================

    private async Task WriteRegisterAsync(RegisterGroup group)
    {
        AnsiConsole.WriteLine();
        var entry = PromptSelectRegister("Select the register to [yellow]write[/]:", group, writableOnly: true);
        if (entry is null) return;

        var def = GetDefinition(entry);
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"Writing [bold]{Markup.Escape(def?.Name ?? "?")}[/]  " +
            $"[grey]({entry.Address}  {(string.IsNullOrEmpty(def?.Units) ? "" : Markup.Escape(def.Units))})[/]");

        if (!string.IsNullOrEmpty(def?.Description))
            AnsiConsole.MarkupLine($"[dim]{Markup.Escape(def.Description)}[/]");
        AnsiConsole.WriteLine();

        object writeValue;

        if (entry.EnumType is not null)
        {
            var rawInt = PromptEnum(entry.EnumType);
            writeValue = entry.WriteAs switch
            {
                WriteType.Short => (short)rawInt,
                WriteType.UInt => (uint)rawInt,
                WriteType.Int => rawInt,
                _ => (object)(ushort)rawInt,
            };
        }
        else
        {
            var prompt = entry.WriteAs switch
            {
                WriteType.UShort => new TextPrompt<string>("Enter [yellow]UInt16[/] value (0–65535):")
                    .Validate(s => ushort.TryParse(s, out _)
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]Please enter a whole number between 0 and 65535.[/]")),
                WriteType.Short => new TextPrompt<string>("Enter [yellow]Int16[/] value (-32768–32767):")
                    .Validate(s => short.TryParse(s, out _)
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]Please enter a signed whole number between -32768 and 32767.[/]")),
                WriteType.UInt => new TextPrompt<string>("Enter [yellow]UInt32[/] value:")
                    .Validate(s => uint.TryParse(s, out _)
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]Please enter a non-negative whole number.[/]")),
                _ => new TextPrompt<string>("Enter [yellow]Int32[/] value:")
                    .Validate(s => int.TryParse(s, out _)
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]Please enter a signed whole number.[/]")),
            };

            var raw = AnsiConsole.Prompt(prompt);
            writeValue = entry.WriteAs switch
            {
                WriteType.UShort => ushort.Parse(raw),
                WriteType.Short => short.Parse(raw),
                WriteType.UInt => uint.Parse(raw),
                _ => (object)int.Parse(raw),
            };
        }

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"About to write [yellow]{Markup.Escape(writeValue.ToString()!)}[/] " +
            $"to [bold]{Markup.Escape(def?.Name ?? "?")}[/]  [grey]({entry.Address})[/]");

        await ConfirmAndRunAsync(() => ExecuteWriteAsync(entry, writeValue));
    }

    // =========================================================================
    // SDK Data Models menu
    // =========================================================================

    private async Task SdkMenuLoopAsync()
    {
        while (true)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.Write(new Rule("[bold]SDK Data Models[/]").RuleStyle("green").LeftJustified());
            AnsiConsole.MarkupLine("[dim]Reads typed model data via AnkerSolixClient — gains applied internally.[/]\n");

            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Select a [green]model[/] to fetch:")
                    .HighlightStyle(Style.Parse("green bold"))
                    .AddChoices(
                        "Plant Information",
                        "Plant Control",
                        "Plant Settings",
                        "< Back"));

            switch (choice)
            {
                case "Plant Information": await ShowPlantInformationAsync(); break;
                case "Plant Control":     await ShowPlantControlAsync();     break;
                case "Plant Settings":    await ShowPlantSettingsAsync();    break;
                default:                  return;
            }
        }
    }

    private async Task ShowPlantInformationAsync()
    {
        PlantInformation? data = null;

        await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("green"))
            .StartAsync("Reading Plant Information…", async _ =>
                data = await _sdkClient!.GetPlantInformationAsync());

        PrintModelTable("Plant Information", data!.HasErrors, PlantInformationRows(data));
        PressAnyKey();
    }

    private async Task ShowPlantControlAsync()
    {
        PlantControl? data = null;

        await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("green"))
            .StartAsync("Reading Plant Control…", async _ =>
                data = await _sdkClient!.GetPlantControlAsync());

        PrintModelTable("Plant Control", data!.HasErrors, new[]
        {
            ("System Time",            data.SystemTime?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz") ?? NullLabel, ""),
            ("System Time (raw)",      data.SystemTimeRaw?.ToString() ?? NullLabel,          "s"),
            ("Work Mode",              FormatEnum(data.WorkMode),                            ""),
            ("Active Power Control",   data.ActivePowerControlW?.ToString() ?? NullLabel,    "W"),
            ("Export Power Limitation", FormatEnum(data.ExportPowerLimitation),              ""),
            ("Export Power Limit",     data.ExportPowerLimitW?.ToString() ?? NullLabel,      "W"),
        });
        PressAnyKey();
    }

    private async Task ShowPlantSettingsAsync()
    {
        PlantSettings? data = null;

        await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("green"))
            .StartAsync("Reading Plant Settings…", async _ =>
                data = await _sdkClient!.GetPlantSettingsAsync());

        PrintModelTable("Plant Settings", data!.HasErrors, new[]
        {
            ("Charge Limit SOC",    data.ChargeLimitSocPct?.ToString() ?? NullLabel,    "%"),
            ("Discharge Limit SOC", data.DischargeLimitSocPct?.ToString() ?? NullLabel, "%"),
            ("Reserve SOC",         data.ReserveSocPct?.ToString() ?? NullLabel,        "%"),
            ("Backup Reserve",      FormatEnum(data.BackupReserve),                     ""),
        });
        PressAnyKey();
    }

    private static (string, string, string)[] PlantInformationRows(PlantInformation data) =>
    [
        ("Plant Status",               FormatEnum(data.PlantStatus),                                ""),
        ("Battery Status",             FormatEnum(data.BatteryStatus),                              ""),
        ("State of Charge",            data.StateOfChargePct?.ToString() ?? NullLabel,              "%"),
        ("State of Health",            data.StateOfHealthPct?.ToString() ?? NullLabel,              "%"),
        ("PV Power",                   data.PvPowerW?.ToString() ?? NullLabel,                      "W"),
        ("3rd Party PV Power",         data.ThirdPartyPvPowerW?.ToString() ?? NullLabel,            "W"),
        ("Active Power",               data.ActivePowerW?.ToString() ?? NullLabel,                  "W"),
        ("Battery Power",              data.BatteryPowerW?.ToString() ?? NullLabel,                 "W"),
        ("Load Power",                 data.LoadPowerW?.ToString() ?? NullLabel,                    "W"),
        ("Grid Power",                 data.GridPowerW?.ToString() ?? NullLabel,                    "W"),
        ("Rechargeable Power",         data.RechargeablePowerW?.ToString() ?? NullLabel,            "W"),
        ("Dischargeable Power",        data.DischargeablePowerW?.ToString() ?? NullLabel,           "W"),
        ("Total PV Generation",        FormatNullable(data.TotalPvGenerationKwh),                   "kWh"),
        ("Total Battery Charge",       FormatNullable(data.TotalBatteryChargeEnergyKwh),            "kWh"),
        ("Total Battery Discharge",    FormatNullable(data.TotalBatteryDischargeEnergyKwh),         "kWh"),
        ("Total Load Consumption",     FormatNullable(data.TotalLoadConsumptionEnergyKwh),          "kWh"),
        ("Total Purchased Energy",     FormatNullable(data.TotalPurchasedEnergyKwh),                "kWh"),
        ("Total Feed-in Energy",       FormatNullable(data.TotalFeedInEnergyKwh),                   "kWh"),
        ("Number of PCS",              data.NumberOfPcs?.ToString() ?? NullLabel,                   ""),
        ("Number of Available PCS",    data.NumberOfAvailablePcs?.ToString() ?? NullLabel,          ""),
    ];

    // =========================================================================
    // SDK Commands menu
    // =========================================================================

    private async Task CommandsMenuLoopAsync()
    {
        while (true)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.Write(new Rule("[bold]SDK Commands[/]").RuleStyle("yellow").LeftJustified());
            AnsiConsole.MarkupLine("[dim]Writes through the typed AnkerSolixClient API. Every write asks for confirmation.[/]\n");

            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Select a [yellow]command[/]:")
                    .PageSize(14)
                    .HighlightStyle(Style.Parse("yellow bold"))
                    .AddChoices(
                        "Set Work Mode",
                        "Set Active Power Control",
                        "Enable/Disable Export Power Limitation",
                        "Set Export Power Limit",
                        "Set Charge Limit SOC",
                        "Set Discharge Limit SOC",
                        "Set Reserve SOC",
                        "Enable/Disable Backup Reserve",
                        "Sync System Time to this PC",
                        "< Back"));

            AnsiConsole.WriteLine();

            Func<Task>? action = choice switch
            {
                "Set Work Mode" => PrepareSetWorkMode(),
                "Set Active Power Control" => PrepareSetActivePowerControl(),
                "Enable/Disable Export Power Limitation" => PrepareToggle("Export power limitation",
                    v => _sdkClient!.SetExportPowerLimitationAsync(v)),
                "Set Export Power Limit" => PrepareInt("Export power limit [dim](W)[/]",
                    v => _sdkClient!.SetExportPowerLimitAsync(v)),
                "Set Charge Limit SOC" => PrepareSoc("Charge limit SOC",
                    v => _sdkClient!.SetChargeLimitSocAsync(v)),
                "Set Discharge Limit SOC" => PrepareSoc("Discharge limit SOC",
                    v => _sdkClient!.SetDischargeLimitSocAsync(v)),
                "Set Reserve SOC" => PrepareSoc("Reserve SOC",
                    v => _sdkClient!.SetReserveSocAsync(v)),
                "Enable/Disable Backup Reserve" => PrepareToggle("Backup reserve",
                    v => _sdkClient!.SetBackupReserveAsync(v)),
                "Sync System Time to this PC" => PrepareSyncTime(),
                _ => null,
            };

            if (action is null)
                return;

            await ConfirmAndRunAsync(action);
        }
    }

    private Func<Task> PrepareSetWorkMode()
    {
        var mode = (WorkMode)PromptEnum(typeof(WorkMode));
        AnsiConsole.MarkupLine($"About to set work mode to [yellow]{mode}[/].");
        return () => _sdkClient!.SetWorkModeAsync(mode);
    }

    private Func<Task> PrepareSetActivePowerControl()
    {
        AnsiConsole.MarkupLine("[dim]Positive = discharge to the grid port, negative = charge from the grid. " +
            "Only effective in work mode ThirdPartyControl.[/]");
        return PrepareInt("Active power setpoint [dim](W)[/]", v => _sdkClient!.SetActivePowerControlAsync(v));
    }

    private static Func<Task> PrepareInt(string label, Func<int, Task> apply)
    {
        var value = AnsiConsole.Prompt(new TextPrompt<int>($"{label}:"));
        AnsiConsole.MarkupLine($"About to write [yellow]{value}[/].");
        return () => apply(value);
    }

    private static Func<Task> PrepareSoc(string label, Func<ushort, Task> apply)
    {
        var value = AnsiConsole.Prompt(new TextPrompt<ushort>($"{label} [dim](0–100 %)[/]:")
            .Validate(v => v <= 100
                ? ValidationResult.Success()
                : ValidationResult.Error("[red]SOC must be between 0 and 100.[/]")));
        AnsiConsole.MarkupLine($"About to set {label.ToLowerInvariant()} to [yellow]{value} %[/].");
        return () => apply(value);
    }

    private static Func<Task> PrepareToggle(string label, Func<bool, Task> apply)
    {
        var enabled = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title($"{label}:")
                .HighlightStyle(Style.Parse("yellow bold"))
                .AddChoices("Enable", "Disable")) == "Enable";
        AnsiConsole.MarkupLine($"About to [yellow]{(enabled ? "enable" : "disable")}[/] {label.ToLowerInvariant()}.");
        return () => apply(enabled);
    }

    private Func<Task> PrepareSyncTime()
    {
        AnsiConsole.MarkupLine($"About to set the device time to [yellow]{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}[/] " +
            "[dim](sent as UTC Unix seconds at the moment of confirmation)[/].");
        return () => _sdkClient!.SetSystemTimeAsync(DateTimeOffset.UtcNow);
    }

    // =========================================================================
    // Live monitor
    // =========================================================================

    private async Task LiveMonitorAsync()
    {
        AnsiConsole.Clear();
        AnsiConsole.Write(new Rule("[bold]Live Monitor[/]").RuleStyle("green").LeftJustified());
        AnsiConsole.MarkupLine("[dim]Refreshing Plant Information every 2 seconds. Press any key to stop.[/]\n");

        using var cts = new CancellationTokenSource();

        await AnsiConsole.Live(new Markup("[dim]Waiting for first read…[/]"))
            .AutoClear(false)
            .StartAsync(async ctx =>
            {
                while (!cts.IsCancellationRequested)
                {
                    try
                    {
                        var data = await _sdkClient!.GetPlantInformationAsync(cts.Token);
                        ctx.UpdateTarget(BuildModelTable(
                            $"Plant Information  [dim]{DateTime.Now:HH:mm:ss}[/]", PlantInformationRows(data)));
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex)
                    {
                        ctx.UpdateTarget(new Markup($"[red]{Markup.Escape(ex.Message)}[/]"));
                    }

                    // Poll for a key press while waiting for the next refresh.
                    for (int i = 0; i < 20 && !cts.IsCancellationRequested; i++)
                    {
                        if (Console.KeyAvailable)
                        {
                            Console.ReadKey(intercept: true);
                            cts.Cancel();
                        }
                        else
                        {
                            await Task.Delay(100);
                        }
                    }
                }
            });

        ShowBanner();
    }

    // =========================================================================
    // SDK display helpers
    // =========================================================================

    private const string NullLabel = "[dim]—[/]";

    private static string FormatNullable(double? v)
        => v is null ? NullLabel : v.Value.ToString("0.0", CultureInfo.InvariantCulture);

    private static string FormatEnum<TEnum>(TEnum? v) where TEnum : struct, Enum
        => v is null ? NullLabel : $"{v.Value} ({Convert.ToUInt16(v.Value)})";

    private static Table BuildModelTable(string title, IEnumerable<(string Property, string Value, string Units)> rows)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderStyle(Style.Parse("grey"))
            .Title($"[bold]{title}[/]")
            .AddColumn(new TableColumn("[bold]Property[/]"))
            .AddColumn(new TableColumn("[bold]Value[/]").RightAligned())
            .AddColumn(new TableColumn("[bold]Units[/]").Centered());

        foreach (var (prop, value, units) in rows)
        {
            var isNull = value == NullLabel;
            table.AddRow(
                Markup.Escape(prop),
                isNull ? NullLabel : $"[yellow]{Markup.Escape(value)}[/]",
                string.IsNullOrEmpty(units) ? "" : $"[dim]{Markup.Escape(units)}[/]");
        }

        return table;
    }

    private static void PrintModelTable(
        string title,
        bool hasErrors,
        IEnumerable<(string Property, string Value, string Units)> rows)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Write(BuildModelTable(Markup.Escape(title), rows));

        if (hasErrors)
            AnsiConsole.MarkupLine("[yellow]⚠  Some registers could not be read (HasErrors = true). Null values above indicate missing data.[/]");
        else
            AnsiConsole.MarkupLine("[green]✓  All registers read successfully.[/]");
    }

    // =========================================================================
    // MODBUS execution helpers
    // =========================================================================

    private async Task<ModbusType?> ExecuteReadAsync(RegisterEntry entry)
    {
        var def = GetDefinition(entry)
            ?? throw new InvalidOperationException($"No register definition found for address {entry.Address}.");

        var method = _readMethod.MakeGenericMethod(def.Type);
        var task = (Task)method.Invoke(_client!, [entry.Address, CancellationToken.None])!;
        await task.ConfigureAwait(false);
        return (ModbusType?)((dynamic)task).Result;
    }

    private async Task ExecuteWriteAsync(RegisterEntry entry, object value)
    {
        switch (value)
        {
            case ushort u16:
                await _client!.WriteSingleRegisterAsync(entry.Address, u16);
                break;
            case short i16:
                await _client!.WriteSingleRegisterAsync(entry.Address, i16);
                break;
            case uint u32:
                await _client!.WriteMultipleRegistersAsync(entry.Address, u32);
                break;
            case int i32:
                await _client!.WriteMultipleRegistersAsync(entry.Address, i32);
                break;
            default:
                throw new NotSupportedException($"Unsupported write value type '{value.GetType()}'.");
        }
    }

    // =========================================================================
    // UI helpers
    // =========================================================================

    private async Task ConfirmAndRunAsync(Func<Task> action)
    {
        if (!AnsiConsole.Confirm("Confirm write?", defaultValue: false))
        {
            AnsiConsole.MarkupLine("[dim]Write cancelled.[/]");
            return;
        }

        string? error = null;

        await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("yellow"))
            .StartAsync("Writing…", async _ =>
            {
                try { await action(); }
                catch (Exception ex) { error = ex.Message; }
            });

        if (error is not null)
            AnsiConsole.MarkupLine($"\n[red]✗ Write failed:[/] {Markup.Escape(error)}");
        else
            AnsiConsole.MarkupLine("\n[green]✓ Write successful.[/]");

        PressAnyKey();
    }

    private static int PromptEnum(Type enumType)
    {
        var labels = Enum.GetValues(enumType).Cast<object>()
            .Select(v => $"{Convert.ToInt32(v)}  {v}")
            .ToList();

        var selected = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Select a [yellow]value[/]:")
                .HighlightStyle(Style.Parse("yellow bold"))
                .AddChoices(labels));

        return int.Parse(selected.Split(' ')[0].Trim());
    }

    private static RegisterEntry? PromptSelectRegister(string title, RegisterGroup group, bool writableOnly)
    {
        var entries = writableOnly ? group.Entries.Where(e => e.Writable).ToList() : group.Entries.ToList();
        var labels = entries.Select(e =>
        {
            var def = GetDefinition(e);
            var suffix = (e.Writable && !writableOnly) ? " [dim](R/W)[/]" : "";
            var units = string.IsNullOrEmpty(def?.Units) ? "" : $" [dim][[{Markup.Escape(def.Units)}]][/]";
            var desc = def?.Description ?? "";
            if (desc.Length > 50) desc = desc[..47] + "…";
            var descPart = string.IsNullOrEmpty(desc) ? "" : $"  [grey]{Markup.Escape(desc)}[/]";
            return $"[grey]{e.Address}[/]  {Markup.Escape(def?.Name ?? "?")}{units}{suffix}{descPart}";
        }).Append("< Cancel").ToList();

        var selected = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title(title)
                .PageSize(14)
                .HighlightStyle(Style.Parse("green bold"))
                .AddChoices(labels));

        if (selected == "< Cancel") return null;

        var idx = labels.IndexOf(selected);
        return entries[idx];
    }

    private static RegisterDefinition? GetDefinition(RegisterEntry entry) =>
        AnkerSolixConsts.RegisterDefinitions.TryGetValue(entry.Address, out var def) ? def : null;

    private static string FunctionCodeLabel(RegisterKind kind) =>
        kind == RegisterKind.Input ? "0x04" : "0x03";

    private static string FormatValue(ModbusType? value, RegisterEntry? entry = null)
    {
        if (value is null) return "(N/A)";
        var raw = value.ToString() ?? "(N/A)";

        if (entry?.EnumType is { } enumType && long.TryParse(raw, out var numeric))
        {
            var enumVal = Enum.ToObject(enumType, numeric);
            return Enum.IsDefined(enumType, enumVal)
                ? $"{enumVal} ({numeric})"
                : $"Unknown ({numeric})";
        }

        if (value is Types.UInt32 u32 && entry?.Address == AnkerSolixConsts.System_Time)
            return $"{DateTimeOffset.FromUnixTimeSeconds(u32.Value).ToLocalTime():yyyy-MM-dd HH:mm:ss zzz} ({u32.Value})";

        return raw;
    }

    private static string TruncateDescription(string desc, int maxLen = 60) =>
        desc.Length <= maxLen ? desc : desc[..maxLen].TrimEnd() + "…";

    private static double? ComputeGainedValue(ModbusType? raw, RegisterDefinition def)
    {
        if (raw is null || def.Gain <= 1) return null;
        double rawNum = raw switch
        {
            Types.Int16 i16  => i16.Value,
            Types.UInt16 u16 => u16.Value,
            Types.Int32 i32  => i32.Value,
            Types.UInt32 u32 => u32.Value,
            _ => double.NaN
        };
        if (double.IsNaN(rawNum)) return null;
        return rawNum / def.Gain;
    }

    private void PressAnyKey()
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[dim]Press any key to continue…[/]");
        Console.ReadKey(intercept: true);
        ShowBanner();
    }

    // =========================================================================
    // Banner
    // =========================================================================

    private void ShowBanner()
    {
        AnsiConsole.Clear();
        AnsiConsole.Write(
            new FigletText("Anker SOLIX MODBUS")
                .Color(Color.DeepSkyBlue1));

        AnsiConsole.Write(new Rule("[bold]MODBUS TCP Interactive Console[/]").RuleStyle("grey"));
        AnsiConsole.MarkupLine($"  Target: [yellow]{_ip}:{_port}[/] (unit {_unitId})  |  " +
            $"Library: [dim]Djohnnie.AnkerSolix.ModBus.TCP[/]");
        AnsiConsole.Write(new Rule().RuleStyle("grey"));
        AnsiConsole.WriteLine();
    }
}
