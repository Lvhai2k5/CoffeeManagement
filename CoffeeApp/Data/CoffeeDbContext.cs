using Microsoft.EntityFrameworkCore;
using CoffeeApp.Models;
using System;
using System.Linq;

namespace CoffeeApp.Data
{
    public class CoffeeDbContext : DbContext
    {
        public DbSet<Role> Roles { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Ingredient> Ingredients { get; set; }
        public DbSet<Recipe> Recipes { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=SmartCoffeeDb;Trusted_Connection=True;MultipleActiveResultSets=true");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Cascade rules or other mapping adjustments if needed
        }

        public void SeedInitialData()
        {
            Database.EnsureCreated();

            if (Roles.Any()) return; // Database already seeded

            // 1. Roles
            var adminRole = new Role { RoleName = "Admin" };
            var cashierRole = new Role { RoleName = "Cashier" };
            var kitchenRole = new Role { RoleName = "Kitchen" };
            Roles.AddRange(adminRole, cashierRole, kitchenRole);
            SaveChanges();

            // 2. Accounts
            var adminAcc = new Account { Username = "admin", PasswordHash = "admin", FullName = "System Administrator", RoleID = adminRole.RoleID };
            var cashierAcc = new Account { Username = "cashier", PasswordHash = "cashier", FullName = "Anna Cashier", RoleID = cashierRole.RoleID };
            var kitchenAcc = new Account { Username = "kitchen", PasswordHash = "kitchen", FullName = "Bob Chef", RoleID = kitchenRole.RoleID };
            Accounts.AddRange(adminAcc, cashierAcc, kitchenAcc);
            SaveChanges();

            // 3. Categories
            var coffeeCat = new Category { CategoryName = "Coffee" };
            var teaCat = new Category { CategoryName = "Fruit Tea" };
            var milkTeaCat = new Category { CategoryName = "Milk Tea" };
            Categories.AddRange(coffeeCat, teaCat, milkTeaCat);
            SaveChanges();

            // 4. Products
            var espresso = new Product { ProductName = "Espresso", BasePrice = 30000, CategoryID = coffeeCat.CategoryID, IsAvailable = true, ImageUrl = "espresso" };
            var fruitTea = new Product { ProductName = "Fruit Tea", BasePrice = 35000, CategoryID = teaCat.CategoryID, IsAvailable = true, ImageUrl = "fruittea" };
            var matchaLatte = new Product { ProductName = "Matcha Latte", BasePrice = 40000, CategoryID = coffeeCat.CategoryID, IsAvailable = true, ImageUrl = "matchalatte" };
            var milkTea = new Product { ProductName = "Milk Tea", BasePrice = 32000, CategoryID = milkTeaCat.CategoryID, IsAvailable = true, ImageUrl = "milktea" };
            Products.AddRange(espresso, fruitTea, matchaLatte, milkTea);
            SaveChanges();

            // 5. Ingredients
            var coffeeBeans = new Ingredient { IngredientName = "Coffee Beans", StockQuantity = 5000, Unit = "g", MinThreshold = 500 };
            var teaLeaves = new Ingredient { IngredientName = "Tea Leaves", StockQuantity = 2000, Unit = "g", MinThreshold = 200 };
            var matchaPowder = new Ingredient { IngredientName = "Matcha Powder", StockQuantity = 1000, Unit = "g", MinThreshold = 150 };
            var pearl = new Ingredient { IngredientName = "Pearls", StockQuantity = 3000, Unit = "g", MinThreshold = 500 };
            var milk = new Ingredient { IngredientName = "Milk", StockQuantity = 10000, Unit = "ml", MinThreshold = 1000 };
            var sugar = new Ingredient { IngredientName = "Sugar", StockQuantity = 5000, Unit = "g", MinThreshold = 300 };
            Ingredients.AddRange(coffeeBeans, teaLeaves, matchaPowder, pearl, milk, sugar);
            SaveChanges();

            // 6. Recipes
            // Espresso: 18g coffee beans
            Recipes.Add(new Recipe { ProductID = espresso.ProductID, IngredientID = coffeeBeans.IngredientID, RequiredQuantity = 18 });
            
            // Fruit Tea: 5g tea leaves, 20g sugar
            Recipes.Add(new Recipe { ProductID = fruitTea.ProductID, IngredientID = teaLeaves.IngredientID, RequiredQuantity = 5 });
            Recipes.Add(new Recipe { ProductID = fruitTea.ProductID, IngredientID = sugar.IngredientID, RequiredQuantity = 20 });

            // Matcha Latte: 10g matcha powder, 150ml milk, 15g sugar
            Recipes.Add(new Recipe { ProductID = matchaLatte.ProductID, IngredientID = matchaPowder.IngredientID, RequiredQuantity = 10 });
            Recipes.Add(new Recipe { ProductID = matchaLatte.ProductID, IngredientID = milk.IngredientID, RequiredQuantity = 150 });
            Recipes.Add(new Recipe { ProductID = matchaLatte.ProductID, IngredientID = sugar.IngredientID, RequiredQuantity = 15 });

            // Milk Tea: 8g tea leaves, 100ml milk, 50g pearl, 25g sugar
            Recipes.Add(new Recipe { ProductID = milkTea.ProductID, IngredientID = teaLeaves.IngredientID, RequiredQuantity = 8 });
            Recipes.Add(new Recipe { ProductID = milkTea.ProductID, IngredientID = milk.IngredientID, RequiredQuantity = 100 });
            Recipes.Add(new Recipe { ProductID = milkTea.ProductID, IngredientID = pearl.IngredientID, RequiredQuantity = 50 });
            Recipes.Add(new Recipe { ProductID = milkTea.ProductID, IngredientID = sugar.IngredientID, RequiredQuantity = 25 });

            SaveChanges();
        }
    }
}
