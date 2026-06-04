using CoffeeApp.Data;
using CoffeeApp.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace CoffeeApp.ViewModels
{
    public class IngredientItemViewModel : ViewModelBase
    {
        private double _stockQuantity;
        private bool _isBelowThreshold;

        public Ingredient Ingredient { get; set; } = null!;

        public double StockQuantity
        {
            get => _stockQuantity;
            set
            {
                if (SetProperty(ref _stockQuantity, value))
                {
                    IsBelowThreshold = value <= Ingredient.MinThreshold;
                }
            }
        }

        public bool IsBelowThreshold
        {
            get => _isBelowThreshold;
            set => SetProperty(ref _isBelowThreshold, value);
        }
    }

    public class SalesReportPoint : ViewModelBase
    {
        public string DateString { get; set; } = "";
        public decimal Revenue { get; set; }
        public double XCoordinate { get; set; }
        public double YCoordinate { get; set; }
        public string RevenueFormatted => $"{Revenue:N0}đ";
    }

    public class AdminViewModel : ViewModelBase
    {
        private readonly MainViewModel _mainViewModel;

        // Inventory bindings
        private ObservableCollection<IngredientItemViewModel> _ingredients = new();
        
        // Menu bindings
        private ObservableCollection<Product> _products = new();
        private Product? _selectedProductForRecipe;
        private ObservableCollection<Recipe> _selectedProductRecipes = new();
        
        // Analytics bindings
        private ObservableCollection<SalesReportPoint> _reportPoints = new();
        private decimal _totalWeeklyRevenue;
        private List<KeyValuePair<string, int>> _topSellingProducts = new();

        public ObservableCollection<IngredientItemViewModel> Ingredients
        {
            get => _ingredients;
            set => SetProperty(ref _ingredients, value);
        }

        public ObservableCollection<Product> Products
        {
            get => _products;
            set => SetProperty(ref _products, value);
        }

        public Product? SelectedProductForRecipe
        {
            get => _selectedProductForRecipe;
            set
            {
                if (SetProperty(ref _selectedProductForRecipe, value))
                {
                    LoadSelectedProductRecipes();
                }
            }
        }

        public ObservableCollection<Recipe> SelectedProductRecipes
        {
            get => _selectedProductRecipes;
            set => SetProperty(ref _selectedProductRecipes, value);
        }

        public ObservableCollection<SalesReportPoint> ReportPoints
        {
            get => _reportPoints;
            set => SetProperty(ref _reportPoints, value);
        }

        public decimal TotalWeeklyRevenue
        {
            get => _totalWeeklyRevenue;
            set => SetProperty(ref _totalWeeklyRevenue, value);
        }

        public List<KeyValuePair<string, int>> TopSellingProducts
        {
            get => _topSellingProducts;
            set => SetProperty(ref _topSellingProducts, value);
        }

        // Add Product Popup fields
        private string _newProductName = "";
        private decimal _newProductPrice;
        private Category? _newProductCategory;
        private ObservableCollection<Category> _availableCategories = new();
        private bool _showAddProductPopup;

        public string NewProductName
        {
            get => _newProductName;
            set => SetProperty(ref _newProductName, value);
        }

        public decimal NewProductPrice
        {
            get => _newProductPrice;
            set => SetProperty(ref _newProductPrice, value);
        }

        public Category? NewProductCategory
        {
            get => _newProductCategory;
            set => SetProperty(ref _newProductCategory, value);
        }

        public ObservableCollection<Category> AvailableCategories
        {
            get => _availableCategories;
            set => SetProperty(ref _availableCategories, value);
        }

        public bool ShowAddProductPopup
        {
            get => _showAddProductPopup;
            set => SetProperty(ref _showAddProductPopup, value);
        }

        public RelayCommand<IngredientItemViewModel> RestockIngredientCommand { get; }
        public RelayCommand ShowAddProductCommand { get; }
        public RelayCommand SaveNewProductCommand { get; }
        public RelayCommand CloseAddProductCommand { get; }
        public RelayCommand LogoutCommand { get; }

        public AdminViewModel(MainViewModel mainViewModel)
        {
            _mainViewModel = mainViewModel;

            RestockIngredientCommand = new RelayCommand<IngredientItemViewModel>(ExecuteRestock);
            ShowAddProductCommand = new RelayCommand(ExecuteShowAddProduct);
            SaveNewProductCommand = new RelayCommand(ExecuteSaveNewProduct);
            CloseAddProductCommand = new RelayCommand(() => ShowAddProductPopup = false);
            LogoutCommand = new RelayCommand(() => _mainViewModel.NavigateToLogin());

            LoadData();
        }

        private void LoadData()
        {
            using (var db = new CoffeeDbContext())
            {
                // 1. Load Ingredients
                var ingredientsList = db.Ingredients.ToList();
                Ingredients = new ObservableCollection<IngredientItemViewModel>(
                    ingredientsList.Select(i => new IngredientItemViewModel
                    {
                        Ingredient = i,
                        StockQuantity = i.StockQuantity,
                        IsBelowThreshold = i.StockQuantity <= i.MinThreshold
                    })
                );

                // 2. Load Products
                var productsList = db.Products.Include(p => p.Category).ToList();
                Products = new ObservableCollection<Product>(productsList);
                AvailableCategories = new ObservableCollection<Category>(db.Categories.ToList());

                // 3. Load Selected Product Recipe if any
                if (SelectedProductForRecipe != null)
                {
                    SelectedProductForRecipe = Products.FirstOrDefault(p => p.ProductID == SelectedProductForRecipe.ProductID);
                }
                else if (Products.Any())
                {
                    SelectedProductForRecipe = Products.First();
                }

                // 4. Calculate Sales Report (Last 7 Days)
                CalculateWeeklyReport(db);
            }
        }

        private void LoadSelectedProductRecipes()
        {
            if (SelectedProductForRecipe == null)
            {
                SelectedProductRecipes = new ObservableCollection<Recipe>();
                return;
            }

            using (var db = new CoffeeDbContext())
            {
                var recipes = db.Recipes
                    .Include(r => r.Ingredient)
                    .Where(r => r.ProductID == SelectedProductForRecipe.ProductID)
                    .ToList();
                SelectedProductRecipes = new ObservableCollection<Recipe>(recipes);
            }
        }

        private void ExecuteRestock(IngredientItemViewModel item)
        {
            if (item == null) return;

            try
            {
                using (var db = new CoffeeDbContext())
                {
                    var ing = db.Ingredients.FirstOrDefault(i => i.IngredientID == item.Ingredient.IngredientID);
                    if (ing != null)
                    {
                        // Add 1000g / 1000ml / 50pcs depending on unit
                        double amountToAdd = ing.Unit.ToLower() switch
                        {
                            "g" => 1000.0,
                            "ml" => 1000.0,
                            _ => 50.0
                        };

                        ing.StockQuantity += amountToAdd;
                        db.SaveChanges();

                        item.StockQuantity = ing.StockQuantity;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Restock failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteShowAddProduct()
        {
            NewProductName = "";
            NewProductPrice = 30000;
            if (AvailableCategories.Any()) NewProductCategory = AvailableCategories.First();
            ShowAddProductPopup = true;
        }

        private void ExecuteSaveNewProduct()
        {
            if (string.IsNullOrWhiteSpace(NewProductName) || NewProductCategory == null)
            {
                MessageBox.Show("Please enter product details.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new CoffeeDbContext())
                {
                    var prod = new Product
                    {
                        ProductName = NewProductName,
                        BasePrice = NewProductPrice,
                        CategoryID = NewProductCategory.CategoryID,
                        IsAvailable = true,
                        ImageUrl = "espresso" // Default image code
                    };

                    db.Products.Add(prod);
                    db.SaveChanges();

                    ShowAddProductPopup = false;
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save product: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateWeeklyReport(CoffeeDbContext db)
        {
            var today = DateTime.Today;
            var last7Days = Enumerable.Range(0, 7)
                .Select(i => today.AddDays(-i))
                .Reverse()
                .ToList();

            var startDateTime = last7Days.First();
            var orders = db.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(d => d.Product)
                .Where(o => o.OrderDate >= startDateTime)
                .ToList();

            TotalWeeklyRevenue = orders.Sum(o => o.TotalAmount);

            // Chart point mapping logic (Scale coordinates for custom vector drawing inside 400x200 canvas)
            var points = new List<SalesReportPoint>();
            decimal maxRevenue = 100000; // Minimum limit for nice scale scaling

            var dayGroup = orders
                .GroupBy(o => o.OrderDate.Date)
                .ToDictionary(g => g.Key, g => g.Sum(o => o.TotalAmount));

            foreach (var date in last7Days)
            {
                decimal rev = dayGroup.ContainsKey(date) ? dayGroup[date] : 0;
                if (rev > maxRevenue) maxRevenue = rev;

                points.Add(new SalesReportPoint
                {
                    DateString = date.ToString("dd/MM"),
                    Revenue = rev
                });
            }

            // Map coordinates: X spreads evenly across 0-380, Y goes 0-180 (inverted for screen coordinates)
            for (int i = 0; i < points.Count; i++)
            {
                points[i].XCoordinate = 20 + (i * 55); // 7 points over 400px width
                
                double yPercent = (double)(points[i].Revenue / maxRevenue);
                points[i].YCoordinate = 180 - (yPercent * 140); // Leave some margin on top/bottom
            }

            ReportPoints = new ObservableCollection<SalesReportPoint>(points);

            // Calculate Top 5 Selling Products
            var topList = orders
                .SelectMany(o => o.OrderDetails)
                .GroupBy(d => d.Product != null ? d.Product.ProductName : "Unknown")
                .Select(g => new KeyValuePair<string, int>(g.Key, g.Sum(d => d.Quantity)))
                .OrderByDescending(kv => kv.Value)
                .Take(5)
                .ToList();

            TopSellingProducts = topList;
        }
    }
}
