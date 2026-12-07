using Djohnnie.AnkerSolix.ModBus.TCP.Constants;
using Djohnnie.AnkerSolix.ModBus.TCP.TestConsole;

const string DefaultIp = "192.168.10.202";

string ip = DefaultIp;
int port = AnkerSolixConsts.DefaultPort;
byte unitId = AnkerSolixConsts.DefaultUnitIdentifier;

for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--ip")
        ip = args[i + 1];
    else if (args[i] == "--port" && int.TryParse(args[i + 1], out var p))
        port = p;
    else if (args[i] == "--unit" && byte.TryParse(args[i + 1], out var u))
        unitId = u;
}

var shell = new AppShell(ip, port, unitId);
await shell.RunAsync();
