using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoffeeApp.Models
{
    public class Role
    {
        [Key]
        public int RoleID { get; set; }
        
        [Required]
        [MaxLength(50)]
        public string RoleName { get; set; } = string.Empty; // Admin, Cashier, Kitchen

        public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();
    }

    public class Account
    {
        [Key]
        public int AccountID { get; set; }

        [Required]
        [MaxLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [MaxLength(256)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        public int RoleID { get; set; }

        [ForeignKey("RoleID")]
        public virtual Role? Role { get; set; }

        public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
    }

    public class Category
    {
        [Key]
        public int CategoryID { get; set; }

        [Required]
        [MaxLength(100)]
        public string CategoryName { get; set; } = string.Empty;

        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public class Product
    {
        [Key]
        public int ProductID { get; set; }

        [Required]
        [MaxLength(100)]
        public string ProductName { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal BasePrice { get; set; }

        public int CategoryID { get; set; }

        [ForeignKey("CategoryID")]
        public virtual Category? Category { get; set; }

        public bool IsAvailable { get; set; } = true;

        [MaxLength(200)]
        public string ImageUrl { get; set; } = string.Empty; // For nice cards

        public virtual ICollection<Recipe> Recipes { get; set; } = new List<Recipe>();
        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }

    public class Ingredient
    {
        [Key]
        public int IngredientID { get; set; }

        [Required]
        [MaxLength(100)]
        public string IngredientName { get; set; } = string.Empty;

        public double StockQuantity { get; set; }

        [Required]
        [MaxLength(20)]
        public string Unit { get; set; } = string.Empty; // g, ml, pcs

        public double MinThreshold { get; set; }

        public virtual ICollection<Recipe> Recipes { get; set; } = new List<Recipe>();
    }

    public class Recipe
    {
        [Key]
        public int RecipeID { get; set; }

        public int ProductID { get; set; }

        [ForeignKey("ProductID")]
        public virtual Product? Product { get; set; }

        public int IngredientID { get; set; }

        [ForeignKey("IngredientID")]
        public virtual Ingredient? Ingredient { get; set; }

        public double RequiredQuantity { get; set; }
    }

    public class Order
    {
        [Key]
        public int OrderID { get; set; }

        public int AccountID { get; set; }

        [ForeignKey("AccountID")]
        public virtual Account? Account { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Pending"; // Pending, Processing, Ready, Completed, Cancelled

        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }

    public class OrderDetail
    {
        [Key]
        public int DetailID { get; set; }

        public int OrderID { get; set; }

        [ForeignKey("OrderID")]
        public virtual Order? Order { get; set; }

        public int ProductID { get; set; }

        [ForeignKey("ProductID")]
        public virtual Product? Product { get; set; }

        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; } // Historical price + topping price bọc bằng Decorator

        [MaxLength(500)]
        public string Note { get; set; } = string.Empty;
    }
}
