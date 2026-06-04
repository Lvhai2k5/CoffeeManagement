using CoffeeApp.Data;
using CoffeeApp.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Media;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace CoffeeApp.ViewModels
{
    public class KDSTicketViewModel : ViewModelBase
    {
        public Order Order { get; set; } = null!;
        public string ItemsSummary { get; set; } = "";
    }

    public class KDSViewModel : ViewModelBase
    {
        private readonly MainViewModel _mainViewModel;
        private ObservableCollection<KDSTicketViewModel> _pendingOrders = new();
        private ObservableCollection<KDSTicketViewModel> _processingOrders = new();
        private DispatcherTimer? _pollingTimer;

        public ObservableCollection<KDSTicketViewModel> PendingOrders
        {
            get => _pendingOrders;
            set => SetProperty(ref _pendingOrders, value);
        }

        public ObservableCollection<KDSTicketViewModel> ProcessingOrders
        {
            get => _processingOrders;
            set => SetProperty(ref _processingOrders, value);
        }

        public RelayCommand<KDSTicketViewModel> StartOrderCommand { get; }
        public RelayCommand<KDSTicketViewModel> CompleteOrderCommand { get; }
        public RelayCommand LogoutCommand { get; }

        public KDSViewModel(MainViewModel mainViewModel)
        {
            _mainViewModel = mainViewModel;

            StartOrderCommand = new RelayCommand<KDSTicketViewModel>(ExecuteStartOrder);
            CompleteOrderCommand = new RelayCommand<KDSTicketViewModel>(ExecuteCompleteOrder);
            LogoutCommand = new RelayCommand(() => _mainViewModel.NavigateToLogin());

            LoadOrders();

            // Setup SignalR event handlers
            MainViewModel.SignalRClient.OnNewOrderReceived += HandleNewOrderReceived;
            MainViewModel.SignalRClient.OnStatusUpdated += HandleOrderStatusUpdated;

            // Setup Polling Timer for offline fallback
            _pollingTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(10)
            };
            _pollingTimer.Tick += (s, e) =>
            {
                if (!_mainViewModel.IsSignalRConnected)
                {
                    LoadOrders();
                }
            };
            _pollingTimer.Start();
        }

        private void LoadOrders()
        {
            try
            {
                using (var db = new CoffeeDbContext())
                {
                    var pending = db.Orders
                        .Include(o => o.OrderDetails)
                        .ThenInclude(d => d.Product)
                        .Where(o => o.Status == "Pending")
                        .OrderBy(o => o.OrderDate)
                        .ToList();

                    var processing = db.Orders
                        .Include(o => o.OrderDetails)
                        .ThenInclude(d => d.Product)
                        .Where(o => o.Status == "Processing")
                        .OrderBy(o => o.OrderDate)
                        .ToList();

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        PendingOrders = new ObservableCollection<KDSTicketViewModel>(
                            pending.Select(o => new KDSTicketViewModel { Order = o, ItemsSummary = GetItemsSummary(o) })
                        );
                        ProcessingOrders = new ObservableCollection<KDSTicketViewModel>(
                            processing.Select(o => new KDSTicketViewModel { Order = o, ItemsSummary = GetItemsSummary(o) })
                        );
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load orders: {ex.Message}");
            }
        }

        private string GetItemsSummary(Order o)
        {
            return string.Join("\n", o.OrderDetails.Select(d => $"{d.Quantity}x {d.Product?.ProductName} ({d.Note})"));
        }

        private void HandleNewOrderReceived(int orderId)
        {
            // Play notification sound
            try
            {
                SystemSounds.Asterisk.Play();
            }
            catch { }

            LoadOrders();
        }

        private void HandleOrderStatusUpdated(int orderId, string status)
        {
            LoadOrders();
        }

        private void ExecuteStartOrder(KDSTicketViewModel ticket)
        {
            if (ticket == null) return;

            try
            {
                using (var db = new CoffeeDbContext())
                {
                    var order = db.Orders.FirstOrDefault(o => o.OrderID == ticket.Order.OrderID);
                    if (order != null)
                    {
                        order.Status = "Processing";
                        db.SaveChanges();
                    }
                }

                // Notify all clients via SignalR
                Task.Run(async () =>
                {
                    await MainViewModel.SignalRClient.UpdateOrderStatusAsync(ticket.Order.OrderID, "Processing");
                });

                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to start order: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteCompleteOrder(KDSTicketViewModel ticket)
        {
            if (ticket == null) return;

            try
            {
                using (var db = new CoffeeDbContext())
                {
                    // 1. Update order status to Ready
                    var order = db.Orders
                        .Include(o => o.OrderDetails)
                        .ThenInclude(d => d.Product)
                        .ThenInclude(p => p.Recipes)
                        .FirstOrDefault(o => o.OrderID == ticket.Order.OrderID);

                    if (order != null && order.OrderDetails != null)
                    {
                        order.Status = "Ready";

                        // 2. Kích hoạt logic trừ kho nguyên liệu dựa trên định mức Recipe
                        foreach (var detail in order.OrderDetails)
                        {
                            var recipes = db.Recipes.Where(r => r.ProductID == detail.ProductID).ToList();
                            foreach (var r in recipes)
                            {
                                var ingredient = db.Ingredients.FirstOrDefault(i => i.IngredientID == r.IngredientID);
                                if (ingredient != null)
                                {
                                    // StockQuantity = StockQuantity - (RequiredQuantity * Quantity)
                                    ingredient.StockQuantity -= (r.RequiredQuantity * detail.Quantity);
                                    if (ingredient.StockQuantity < 0) ingredient.StockQuantity = 0;
                                }
                            }
                        }

                        db.SaveChanges();
                    }
                }

                // 3. Notify POS client that order is ready
                Task.Run(async () =>
                {
                    await MainViewModel.SignalRClient.UpdateOrderStatusAsync(ticket.Order.OrderID, "Ready");
                    await MainViewModel.SignalRClient.NotifyOrderReadyAsync(ticket.Order.OrderID, $"Order #{ticket.Order.OrderID} is Ready for pick up!");
                });

                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to complete order: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
