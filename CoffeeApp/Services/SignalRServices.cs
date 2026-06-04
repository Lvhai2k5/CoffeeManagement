using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Threading.Tasks;
using System.Threading;

namespace CoffeeApp.Services
{
    // --- SERVER SIDE ---
    public class CoffeeHub : Hub
    {
        public async Task SendOrder(int orderId)
        {
            await Clients.All.SendAsync("ReceiveNewOrder", orderId);
        }

        public async Task UpdateOrderStatus(int orderId, string status)
        {
            await Clients.All.SendAsync("ReceiveStatusUpdate", orderId, status);
        }

        public async Task NotifyOrderReady(int orderId, string message)
        {
            await Clients.All.SendAsync("ReceiveOrderReadyNotification", orderId, message);
        }
    }

    public static class SignalRServerHost
    {
        private static WebApplication? _app;
        private static CancellationTokenSource? _cts;

        public static void StartServer()
        {
            _cts = new CancellationTokenSource();
            Task.Run(() =>
            {
                try
                {
                    var builder = WebApplication.CreateBuilder();
                    builder.WebHost.ConfigureKestrel(options =>
                    {
                        options.ListenLocalhost(5000);
                    });
                    
                    builder.Services.AddSignalR();
                    builder.Services.AddCors(options =>
                    {
                        options.AddPolicy("AllowAll", policy =>
                        {
                            policy.AllowAnyHeader()
                                  .AllowAnyMethod()
                                  .SetIsOriginAllowed(_ => true)
                                  .AllowCredentials();
                        });
                    });

                    _app = builder.Build();
                    _app.UseCors("AllowAll");
                    _app.MapHub<CoffeeHub>("/coffeeHub");
                    
                    _app.RunAsync("http://localhost:5000");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to start SignalR Server: {ex.Message}");
                }
            });
        }

        public static async Task StopServer()
        {
            if (_app != null)
            {
                await _app.StopAsync();
                await _app.DisposeAsync();
            }
            _cts?.Cancel();
        }
    }

    // --- CLIENT SIDE ---
    public class SignalRClientService
    {
        private HubConnection? _connection;
        public event Action<int>? OnNewOrderReceived;
        public event Action<int, string>? OnStatusUpdated;
        public event Action<int, string>? OnOrderReadyNotification;
        public event Action<bool>? OnConnectionStatusChanged; // True if connected, false if disconnected

        public bool IsConnected => _connection?.State == HubConnectionState.Connected;

        public async Task InitializeAsync()
        {
            _connection = new HubConnectionBuilder()
                .WithUrl("http://localhost:5000/coffeeHub")
                .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10) })
                .Build();

            _connection.On<int>("ReceiveNewOrder", (orderId) =>
            {
                OnNewOrderReceived?.Invoke(orderId);
            });

            _connection.On<int, string>("ReceiveStatusUpdate", (orderId, status) =>
            {
                OnStatusUpdated?.Invoke(orderId, status);
            });

            _connection.On<int, string>("ReceiveOrderReadyNotification", (orderId, message) =>
            {
                OnOrderReadyNotification?.Invoke(orderId, message);
            });

            _connection.Closed += (error) =>
            {
                OnConnectionStatusChanged?.Invoke(false);
                return Task.CompletedTask;
            };

            _connection.Reconnecting += (error) =>
            {
                OnConnectionStatusChanged?.Invoke(false);
                return Task.CompletedTask;
            };

            _connection.Reconnected += (connectionId) =>
            {
                OnConnectionStatusChanged?.Invoke(true);
                return Task.CompletedTask;
            };

            try
            {
                await _connection.StartAsync();
                OnConnectionStatusChanged?.Invoke(true);
            }
            catch
            {
                OnConnectionStatusChanged?.Invoke(false);
            }
        }

        public async Task SendOrderAsync(int orderId)
        {
            if (IsConnected && _connection != null)
            {
                await _connection.InvokeAsync("SendOrder", orderId);
            }
        }

        public async Task UpdateOrderStatusAsync(int orderId, string status)
        {
            if (IsConnected && _connection != null)
            {
                await _connection.InvokeAsync("UpdateOrderStatus", orderId, status);
            }
        }

        public async Task NotifyOrderReadyAsync(int orderId, string message)
        {
            if (IsConnected && _connection != null)
            {
                await _connection.InvokeAsync("NotifyOrderReady", orderId, message);
            }
        }
    }
}
