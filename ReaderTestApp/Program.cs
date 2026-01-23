using FrightVision.Devices.RfidReaders;
using FrightVision.Devices.RfidReaders.SysIOT;

// See https://aka.ms/new-console-template for more information
internal class Program
{
    static object _console =  new object();

    static SR_RU120G09A _reader;

    private static void Main(string[] args)
    {
        Console.WriteLine("Reader Test Console");

        (string ip, int port, byte address) readerConfig;

        try
        {
            readerConfig = (args[0], int.Parse(args[1]), byte.Parse(args[2]));
        }
        catch
        {
            Console.WriteLine("Usage: ReaderTestApp <ip_address> <port> <device_addr>");

            return;
        }

        ConsoleKeyInfo key;
        System.Net.IPEndPoint ep = new System.Net.IPEndPoint(System.Net.IPAddress.Parse(readerConfig.ip), readerConfig.port);
        IDeviceComms comms = new SocketDeviceComms(ep, readerConfig.address);

        _reader = new SR_RU120G09A(comms);

        _reader.ReaderFault += OnReaderFault;
        _reader.TagDetected += (tag) => Console.WriteLine($"+ {BitConverter.ToString(tag.EPC)}");
        _reader.TagUpdated += (tag) => Console.WriteLine($"* {BitConverter.ToString(tag.EPC)}");
        _reader.TagUndetected += (tag) => Console.WriteLine($"- {BitConverter.ToString(tag.EPC)}");
#if DEBUG
        _reader.DebugMessage += OnDebugMessage;
#endif

        Console.WriteLine($"Device Config: {_reader.GetType().Name} - {comms.Label} - addr: {comms.DeviceAddress}");

        PrintHelp();

        do
        {
            Console.Write($"> ");
            key = Console.ReadKey();
            Console.WriteLine($"{ (comms.IsConnected ? "1" : "0")}");

            switch (key.Key)
            {
                case ConsoleKey.D1:
                    Console.WriteLine("Reader Start Requested");
                    _reader.StartListening();
                    break;
                case ConsoleKey.D2:
                    Console.WriteLine("Reader Stop Requested");
                    _reader.StopListening();
                    break;
                case ConsoleKey.D3:
                    Console.WriteLine("Power Cycle Requested");
                    _reader.PowerCycle();
                    break;
                case ConsoleKey.D4:
                    Console.WriteLine("GetParameters Requested");
                    GetParameters();
                    break;
                case ConsoleKey.D5:
                    Console.WriteLine("SetParameters Requested");
                    SetParameters();
                    break;
                case ConsoleKey.D6:
                    Console.WriteLine("Start MultiRead Requested");
                    _reader.StartRead();
                    break;
                case ConsoleKey.D7:
                    Console.WriteLine("Stop MultiRead Requested");
                    _reader.StopRead();
                    break;
                case ConsoleKey.H:
                    PrintHelp();
                    break;
                default:
                    break;
            }
        } while (key.Key != ConsoleKey.Escape);
    }

    private static void PrintHelp()
    {
        Console.WriteLine("1: Start, 2: Stop, 3: Reset, 4: Get Parameters, 5: Set Random Parameters");
        Console.WriteLine("6: Start Multi, 7: Stop Multi, h: Help, ESC: Quit");
    }

    private static void SetParameters()
    {
        if (_reader is not SR_RU120G09A)
        {
            Console.WriteLine($"Parameters not implemented for reader of type {_reader.GetType().Name}");

            return;
        }

        ushort rnd = (ushort)new Random().Next(3000);

        var randomParams = new SysIotReaderParameters()
        {
            VersionInfo = DateTime.Now.ToString("G"),
            AntennaPower = rnd,
            IsBeepEnabled = rnd % 2 == 0
        };

        try
        {
            _reader.SetParameters(randomParams);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
        
    }

    private static void GetParameters()
    {
        if (_reader is not SR_RU120G09A)
        {
            Console.WriteLine($"Parameters not implemented for reader of type {_reader.GetType().Name}");

            return;
        }

        IReaderParameters ps;

        try
        {
            ps = _reader.GetParameters();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            
            return;
        }

        Console.WriteLine("Parameters Received:");

        var props = typeof(SysIotReaderParameters)
            .GetProperties()
            .Where(p => Attribute.GetCustomAttribute(p, typeof(SysIotParameterGetAttribute)) is not null);

        foreach (var prop in props)
        {
            Console.WriteLine($"{prop.Name}: {prop.GetValue(ps) ?? "NULL"}");
        }
    }

#if DEBUG
    private static void OnDebugMessage(string mesg)
    {
        lock (_console)
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine($"\t{mesg}");
            Console.ResetColor();
        }
    }
#endif

    private static void OnReaderFault(IRfidReader.ReaderErrorType err, string msg)
    {
        lock (_console)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"FAULT: {msg}");
            Console.ResetColor();
        }
    }
}