using System.Net;
using System.Net.Sockets;
using PortMap.Server;

Console.WriteLine("=== PortMap Server - 内网穿透服务端");
Console.WriteLine("===================================");

var listenPort = GetListenPort(args);
var listener = new TcpListener(IPAddress.Any, listenPort);

Console.WriteLine($"正在监听端口 {listenPort}...");
Console.WriteLine("按 Ctrl+C 停止服务");
Console.WriteLine();

var cts = new CancellationTokenSource();
var sessions = new List<ClientSession>();

Console.CancelKeyPress += (s, e) =>
{
    Console.WriteLine("\n正在停止服务...");
    cts.Cancel();
    listener.Stop();
    e.Cancel = true;
};

try
{
    listener.Start();
    
    while (!cts.Token.IsCancellationRequested)
    {
        try
        {
            var client = await listener.AcceptTcpClientAsync(cts.Token);
            var session = new ClientSession(client);
            sessions.Add(session);
            
            _ = Task.Run(() => session.StartAsync(), cts.Token)
                .ContinueWith(t => 
                {
                    sessions.Remove(session);
                    session.Dispose();
                }, cts.Token);
        }
        catch (OperationCanceledException)
        {
            break;
        }
        catch (Exception ex)
        {
            if (!cts.Token.IsCancellationRequested)
            {
                Console.WriteLine($"接受连接错误: {ex.Message}");
            }
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine($"服务错误: {ex.Message}");
}
finally
{
    Console.WriteLine("服务已停止");
}

static int GetListenPort(string[] args)
{
    if (args.Length > 0 && int.TryParse(args[0], out var port))
    {
        return port;
    }
    
    Console.Write("请输入监听端口 (默认 8888): ");
    var input = Console.ReadLine();
    if (!string.IsNullOrEmpty(input) && int.TryParse(input, out var customPort))
    {
        return customPort;
    }
    
    return 8888;
}
