using System;

namespace CoffeeApp.Patterns
{
    // Base component for Decorator Pattern
    public abstract class Drink
    {
        public virtual string Name { get; set; } = "Unknown Drink";
        public abstract decimal GetPrice();
    }

    // Concrete Components
    public class Espresso : Drink
    {
        public override string Name { get; set; } = "Espresso";
        public override decimal GetPrice() => 30000;
    }

    public class FruitTea : Drink
    {
        public override string Name { get; set; } = "Fruit Tea";
        public override decimal GetPrice() => 35000;
    }

    public class MatchaLatte : Drink
    {
        public override string Name { get; set; } = "Matcha Latte";
        public override decimal GetPrice() => 40000;
    }

    public class MilkTea : Drink
    {
        public override string Name { get; set; } = "Milk Tea";
        public override decimal GetPrice() => 32000;
    }

    // Factory Pattern Implementation
    public static class DrinkFactory
    {
        public static Drink CreateDrink(string type)
        {
            return type.ToLower().Replace(" ", "") switch
            {
                "espresso" => new Espresso(),
                "fruittea" => new FruitTea(),
                "matchalatte" => new MatchaLatte(),
                "milktea" => new MilkTea(),
                _ => throw new ArgumentException($"Drink type '{type}' is not supported.")
            };
        }
    }

    // Decorator base class
    public abstract class DrinkDecorator : Drink
    {
        protected readonly Drink _drink;

        protected DrinkDecorator(Drink drink)
        {
            _drink = drink;
        }

        public override string Name
        {
            get => _drink.Name;
            set => _drink.Name = value;
        }
    }

    // Concrete Decorators
    public class MilkFoamDecorator : DrinkDecorator
    {
        public MilkFoamDecorator(Drink drink) : base(drink) { }

        public override string Name => _drink.Name + " + Milk Foam";
        public override decimal GetPrice() => _drink.GetPrice() + 7000;
    }

    public class BubbleDecorator : DrinkDecorator
    {
        public BubbleDecorator(Drink drink) : base(drink) { }

        public override string Name => _drink.Name + " + Pearls (Trân châu)";
        public override decimal GetPrice() => _drink.GetPrice() + 5000;
    }

    public class PuddingDecorator : DrinkDecorator
    {
        public PuddingDecorator(Drink drink) : base(drink) { }

        public override string Name => _drink.Name + " + Pudding";
        public override decimal GetPrice() => _drink.GetPrice() + 8000;
    }

    public class ExtraShotDecorator : DrinkDecorator
    {
        public ExtraShotDecorator(Drink drink) : base(drink) { }

        public override string Name => _drink.Name + " + Extra Shot Espresso";
        public override decimal GetPrice() => _drink.GetPrice() + 10000;
    }
}
