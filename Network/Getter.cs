using System;
using System.Buffers;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Project;

public class Getter : NetworkWorkerBase
{
    public long TotalBytesReceived;
    public long TotalPacketsReceived;

    public Getter(Parameters parameters) : base(parameters) { }

    protected override async Task WorkLoopAsync(CancellationToken token)
    {
        SocketType sockType = Parameters.Protocol == ProtocolType.TCP ? SocketType.Stream : SocketType.Dgram;
        var netProto = Parameters.Protocol == ProtocolType.TCP ? System.Net.Sockets.ProtocolType.Tcp : System.Net.Sockets.ProtocolType.Udp;

        using Socket listener = new Socket(AddressFamily.InterNetwork, sockType, netProto);
        // Парсим IP из параметров. Если что-то не так, по умолчанию слушаем всё (Any)
        IPAddress bindIp = IPAddress.TryParse(Parameters.IpAddress, out var parsedIp) ? parsedIp : IPAddress.Any;
        listener.Bind(new IPEndPoint(bindIp, Parameters.Port));

        byte[] buffer = ArrayPool<byte>.Shared.Rent(65536); // Большой буфер для приема
        Log($"[{Parameters.Protocol}] Слушаю порт {Parameters.Port}...");

        try
        {
            if (Parameters.Protocol == ProtocolType.TCP)
            {
                listener.Listen(10);
                while (!token.IsCancellationRequested)
                {
                    using Socket client = await listener.AcceptAsync(token);
                    Log($"Клиент {client.RemoteEndPoint} подключился.");
                    await ReceiveLoopAsync(client, buffer, token);
                }
            }
            else // UDP
            {
                await ReceiveLoopAsync(listener, buffer, token);
            }
        }
        catch (OperationCanceledException) { Log("Прослушивание остановлено."); }
        catch (Exception ex) { Log($"Сетевая ошибка: {ex.Message}"); }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private async Task ReceiveLoopAsync(Socket socket, byte[] buffer, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            int received = await socket.ReceiveAsync(buffer.AsMemory(), SocketFlags.None, token);

            if (received == 0)
                break; // Для TCP означает, что клиент разорвал соединение

            // Увеличиваем счетчики для UI
            Interlocked.Add(ref TotalBytesReceived, received);
            Interlocked.Increment(ref TotalPacketsReceived);

            // Здесь при необходимости можно читать константу и длину из пакета, 
            // используя BinaryPrimitives (как мы делали при отправке).
        }
    }
}