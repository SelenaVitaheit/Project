using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Project;

public class Sender : NetworkWorkerBase
{
    private const int ConstantValue = 0x41424344; // 4 байта константы

    // Потокобезопасные счетчики для UI
    public long TotalBytesSent;
    public long TotalPacketsSent;

    public Sender(Parameters parameters) : base(parameters) { }

    protected override async Task WorkLoopAsync(CancellationToken token)
    {
        int totalPackets = GetRandomValue(Parameters.MinPackets, Parameters.MaxPackets);
        long counter = 0;

        SocketType sockType = Parameters.Protocol == ProtocolType.TCP ? SocketType.Stream : SocketType.Dgram;
        var netProto = Parameters.Protocol == ProtocolType.TCP ? System.Net.Sockets.ProtocolType.Tcp : System.Net.Sockets.ProtocolType.Udp;

        using Socket socket = new Socket(AddressFamily.InterNetwork, sockType, netProto);

        try
        {
            await socket.ConnectAsync(Parameters.IpAddress, Parameters.Port, token);
            Log($"[{Parameters.Protocol}] Соединение установлено. План: {totalPackets} пакетов.");
        }
        catch (Exception ex)
        {
            Log($"Ошибка подключения: {ex.Message}");
            return;
        }

        // ТЗ: "Не выделять память". Берем буфер в аренду.
        int maxBufferSize = 24 + Parameters.MaxPayload; // 24 байта (заголовок) + payload
        byte[] buffer = ArrayPool<byte>.Shared.Rent(maxBufferSize);

        try
        {
            while (counter < totalPackets && !token.IsCancellationRequested)
            {
                int payloadSize = GetRandomValue(Parameters.MinPayload, Parameters.MaxPayload);
                int totalPacketSize = 24 + payloadSize;

                // Формируем пакет прямо в памяти
                Span<byte> span = buffer.AsSpan(0, totalPacketSize);
                BinaryPrimitives.WriteInt32LittleEndian(span.Slice(0, 4), ConstantValue);
                BinaryPrimitives.WriteInt32LittleEndian(span.Slice(4, 4), totalPacketSize); // Длина
                BinaryPrimitives.WriteInt64LittleEndian(span.Slice(8, 8), counter);         // Счетчик
                BinaryPrimitives.WriteInt64LittleEndian(span.Slice(16, 8), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()); // Время
                span.Slice(24, payloadSize).Clear(); // Заполнитель (забиваем нулями)

                int sent = await socket.SendAsync(buffer.AsMemory(0, totalPacketSize), SocketFlags.None, token);

                Interlocked.Add(ref TotalBytesSent, sent);
                Interlocked.Increment(ref TotalPacketsSent);
                counter++;

                int delay = GetRandomValue(Parameters.MinDelay, Parameters.MaxDelay);
                if (delay > 0) await Task.Delay(delay, token);
            }
            Log($"Готово. Отправлено {counter} пакетов.");
        }
        catch (OperationCanceledException) { Log("Остановлено пользователем."); }
        catch (Exception ex) { Log($"Ошибка отправки: {ex.Message}"); }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer); // Обязательно возвращаем буфер
        }
    }
}