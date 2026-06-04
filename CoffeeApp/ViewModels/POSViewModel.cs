using CoffeeApp.Data;
using CoffeeApp.Models;
using CoffeeApp.Patterns;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace CoffeeApp.ViewModels
{
    public class CartItem : ViewModelBase
    {
        private int _quantity;
        private string _note = "";

        public Product Product { get; set; } = null!;
        public string DrinkName { get; set; } = "";
        public decimal UnitPrice { get; set; }

        public int Quantity
        {
            get => _quantity;
            set
            {
                if (SetProperty(ref _quantity, value))
                {
                    OnPropertyChanged(nameof(TotalPrice));
                }
            }
        }

        public string Note
        {
            get => _note;
            set => SetProperty(ref _note, value);
        }

        public decimal TotalPrice => UnitPrice * Quantity;
    }

    public class ProductCardViewModel : ViewModelBase
    {
        private bool _isOutOfStock;
        public Product Product { get; set; } = null!;
        
        public bool IsOutOfStock
        {
            get => _isOutOfStock;
            set => SetProperty(ref _isOutOfStock, value);
        }

        public decimal Price => Product.BasePrice;
    }

    public class POSViewModel : ViewModelBase
    {
        private readonly MainViewModel _mainViewModel;
        
        private ObservableCollection<Category> _categories = new();
        private Category? _selectedCategory;
        private ObservableCollection<ProductCardViewModel> _products = new();
        private ObservableCollection<ProductCardViewModel> _filteredProducts = new();
        private ObservableCollection<CartItem> _cart = new();
        private string _searchText = "";
        private decimal _cartTotal;
        private bool _showToppingPopup;
        
        // Topping selection popup bindings
        private ProductCardViewModel? _toppingTargetProduct;
        private bool _hasMilkFoam;
        private bool _hasPearls;
        private bool _hasPudding;
        private bool _hasExtraShot;
        private decimal _toppingPopupPrice;
        private string _toppingPopupName = "";
        private string _orderNote = "";

        // Status Notification
        private string _notificationMessage = "";
        private bool _isNotificationVisible;

        public ObservableCollection<Category> Categories
        {
            get => _categories;
            set => SetProperty(ref _categories, value);
        }

        public Category? SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                {
                    ApplyFilters();
                }
            }
        }

        public ObservableCollection<ProductCardViewModel> FilteredProducts
        {
            get => _filteredProducts;
            set => SetProperty(ref _filteredProducts, value);
        }

        public ObservableCollection<CartItem> Cart
        {
            get => _cart;
            set => SetProperty(ref _cart, value);
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    ApplyFilters();
                }
            }
        }

        public decimal CartTotal
        {
            get => _cartTotal;
            set => SetProperty(ref _cartTotal, value);
        }

        public bool ShowToppingPopup
        {
            get => _showToppingPopup;
            set => SetProperty(ref _showToppingPopup, value);
        }

        public ProductCardViewModel? ToppingTargetProduct
        {
            get => _toppingTargetProduct;
            set => SetProperty(ref _toppingTargetProduct, value);
        }

        public bool HasMilkFoam
        {
            get => _hasMilkFoam;
            set { if (SetProperty(ref _hasMilkFoam, value)) UpdateToppingPreview(); }
        }

        public bool HasPearls
        {
            get => _hasPearls;
            set { if (SetProperty(ref _hasPearls, value)) UpdateToppingPreview(); }
        }

        public bool HasPudding
        {
            get => _hasPudding;
            set { if (SetProperty(ref _hasPudding, value)) UpdateToppingPreview(); }
        }

        public bool HasExtraShot
        {
            get => _hasExtraShot;
            set { if (SetProperty(ref _hasExtraShot, value)) UpdateToppingPreview(); }
        }

        public decimal ToppingPopupPrice
        {
            get => _toppingPopupPrice;
            set => SetProperty(ref _toppingPopupPrice, value);
        }

        public string ToppingPopupName
        {
            get => _toppingPopupName;
            set => SetProperty(ref _toppingPopupName, value);
        }

        public string OrderNote
        {
            get => _orderNote;
            set => SetProperty(ref _orderNote, value);
        }

        public string NotificationMessage
        {
            get => _notificationMessage;
            set => SetProperty(ref _notificationMessage, value);
        }

        public bool IsNotificationVisible
        {
            get => _isNotificationVisible;
            set => SetProperty(ref _isNotificationVisible, value);
        }

        // Simulating printed receipt modal
        private bool _showReceiptPreview;
        private Order? _printedOrder;

        public bool ShowReceiptPreview
        {
            get => _showReceiptPreview;
            set => SetProperty(ref _showReceiptPreview, value);
        }

        public Order? PrintedOrder
        {
            get => _printedOrder;
            set => SetProperty(ref _printedOrder, value);
        }

        public RelayCommand<ProductCardViewModel> SelectProductCommand { get; }
        public RelayCommand CloseToppingPopupCommand { get; }
        public RelayCommand AddToCartCommand { get; }
        public RelayCommand<CartItem> IncrementCartItemCommand { get; }
        public RelayCommand<CartItem> DecrementCartItemCommand { get; }
        public RelayCommand<CartItem> RemoveCartItemCommand { get; }
        public RelayCommand CheckoutCommand { get; }
        public RelayCommand CloseReceiptCommand { get; }
        public RelayCommand LogoutCommand { get; }
        public RelayCommand ClearCategoryCommand { get; }

        public POSViewModel(MainViewModel mainViewModel)
        {
            _mainViewModel = mainViewModel;

            SelectProductCommand = new RelayCommand<ProductCardViewModel>(ExecuteSelectProduct);
            CloseToppingPopupCommand = new RelayCommand(() => ShowToppingPopup = false);
            AddToCartCommand = new RelayCommand(ExecuteAddToCart);
            IncrementCartItemCommand = new RelayCommand<CartItem>(ExecuteIncrementCartItem);
            DecrementCartItemCommand = new RelayCommand<CartItem>(ExecuteDecrementCartItem);
            RemoveCartItemCommand = new RelayCommand<CartItem>(ExecuteRemoveCartItem);
            CheckoutCommand = new RelayCommand(ExecuteCheckout);
            CloseReceiptCommand = new RelayCommand(() => ShowReceiptPreview = false);
            LogoutCommand = new RelayCommand(ExecuteLogout);
            ClearCategoryCommand = new RelayCommand(() => SelectedCategory = null);

            LoadData();

            // Register ready notifications
            MainViewModel.SignalRClient.OnOrderReadyNotification += (orderId, message) =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    ShowNotification(message);
                });
            };
        }

        private void LoadData()
        {
            using (var db = new CoffeeDbContext())
            {
                var cats = db.Categories.ToList();
                Categories = new ObservableCollection<Category>(cats);
                
                var productsList = db.Products
                    .Include(p => p.Recipes)
                    .ThenInclude(r => r.Ingredient)
                    .ToList();

                var tempProducts = new List<ProductCardViewModel>();
                foreach (var p in productsList)
                {
                    bool isOutOfStock = false;
                    foreach (var recipe in p.Recipes)
                    {
                        if (recipe.Ingredient != null && recipe.Ingredient.StockQuantity < recipe.RequiredQuantity)
                        {
                            isOutOfStock = true;
                            break;
                        }
                    }

                    tempProducts.Add(new ProductCardViewModel
                    {
                        Product = p,
                        IsOutOfStock = isOutOfStock
                    });
                }

                _products = new ObservableCollection<ProductCardViewModel>(tempProducts);
                ApplyFilters();
            }
        }

        private void ApplyFilters()
        {
            var list = _products.AsEnumerable();

            if (SelectedCategory != null)
            {
                list = list.Where(p => p.Product.CategoryID == SelectedCategory.CategoryID);
            }

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var query = SearchText.ToLower();
                list = list.Where(p => p.Product.ProductName.ToLower().Contains(query));
            }

            FilteredProducts = new ObservableCollection<ProductCardViewModel>(list);
        }

        private void ExecuteSelectProduct(ProductCardViewModel card)
        {
            if (card == null || card.IsOutOfStock) return;

            ToppingTargetProduct = card;
            HasMilkFoam = false;
            HasPearls = false;
            HasPudding = false;
            HasExtraShot = false;
            OrderNote = "";

            UpdateToppingPreview();
            ShowToppingPopup = true;
        }

        private void UpdateToppingPreview()
        {
            if (ToppingTargetProduct == null) return;

            // Apply Factory Pattern
            Drink drink = DrinkFactory.CreateDrink(ToppingTargetProduct.Product.ProductName);

            // Apply Decorator Pattern based on checked checkboxes
            if (HasMilkFoam) drink = new MilkFoamDecorator(drink);
            if (HasPearls) drink = new BubbleDecorator(drink);
            if (HasPudding) drink = new PuddingDecorator(drink);
            if (HasExtraShot) drink = new ExtraShotDecorator(drink);

            ToppingPopupPrice = drink.GetPrice();
            ToppingPopupName = drink.Name;
        }

        private void ExecuteAddToCart()
        {
            if (ToppingTargetProduct == null) return;

            var existingItem = Cart.FirstOrDefault(i => i.Product.ProductID == ToppingTargetProduct.Product.ProductID && 
                                                         i.DrinkName == ToppingPopupName && 
                                                         i.Note == OrderNote);

            if (existingItem != null)
            {
                existingItem.Quantity++;
            }
            else
            {
                Cart.Add(new CartItem
                {
                    Product = ToppingTargetProduct.Product,
                    DrinkName = ToppingPopupName,
                    UnitPrice = ToppingPopupPrice,
                    Quantity = 1,
                    Note = OrderNote
                });
            }

            UpdateCartTotal();
            ShowToppingPopup = false;
        }

        private void ExecuteIncrementCartItem(CartItem item)
        {
            if (item == null) return;
            item.Quantity++;
            UpdateCartTotal();
        }

        private void ExecuteDecrementCartItem(CartItem item)
        {
            if (item == null) return;
            if (item.Quantity > 1)
            {
                item.Quantity--;
            }
            else
            {
                Cart.Remove(item);
            }
            UpdateCartTotal();
        }

        private void ExecuteRemoveCartItem(CartItem item)
        {
            if (item != null)
            {
                Cart.Remove(item);
                UpdateCartTotal();
            }
        }

        private void UpdateCartTotal()
        {
            CartTotal = Cart.Sum(item => item.TotalPrice);
        }

        private void ExecuteCheckout()
        {
            if (Cart.Count == 0)
            {
                MessageBox.Show("Please add items to cart before checking out.", "Empty Cart", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new CoffeeDbContext())
                {
                    // Create main order record
                    var order = new Order
                    {
                        AccountID = _mainViewModel.CurrentAccount?.AccountID ?? 1,
                        OrderDate = DateTime.Now,
                        TotalAmount = CartTotal,
                        Status = "Pending"
                    };

                    db.Orders.Add(order);
                    db.SaveChanges(); // Generate OrderID

                    foreach (var item in Cart)
                    {
                        var detail = new OrderDetail
                        {
                            OrderID = order.OrderID,
                            ProductID = item.Product.ProductID,
                            Quantity = item.Quantity,
                            Price = item.UnitPrice,
                            Note = item.Note
                        };
                        db.OrderDetails.Add(detail);
                    }

                    db.SaveChanges();

                    // Retrieve fully loaded order for receipt print preview
                    PrintedOrder = db.Orders
                        .Include(o => o.Account)
                        .Include(o => o.OrderDetails)
                        .ThenInclude(d => d.Product)
                        .FirstOrDefault(o => o.OrderID == order.OrderID);

                    // Notify Cook via SignalR Hub client
                    Task.Run(async () =>
                    {
                        await MainViewModel.SignalRClient.SendOrderAsync(order.OrderID);
                    });

                    // Clear POS cart and update menu availability dynamically
                    Cart.Clear();
                    UpdateCartTotal();
                    LoadData(); // Reload menu items to reflect any out of stock items instantly
                    
                    // Show custom slide notification and print layout modal
                    ShowNotification($"Order #{order.OrderID} created and sent to kitchen.");
                    ShowReceiptPreview = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Checkout failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowNotification(string message)
        {
            NotificationMessage = message;
            IsNotificationVisible = true;

            Task.Run(async () =>
            {
                await Task.Delay(4000);
                Application.Current.Dispatcher.Invoke(() =>
                {
                    IsNotificationVisible = false;
                });
            });
        }

        private void ExecuteLogout()
        {
            _mainViewModel.NavigateToLogin();
        }
    }
}
