using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Data;

namespace InventorySystem;

public class Item
{
    public string Name { get; set; }
    public decimal PricePerUnit { get; set; }
    public Item(string name, decimal pricePerUnit) { Name = name; PricePerUnit = pricePerUnit; }
    public override string ToString() => $"{Name} ({PricePerUnit:C})";
}

public class BulkItem : Item
{
    public string MeasurementUnit { get; set; }
    public BulkItem(string name, decimal pricePerUnit, string unit) : base(name, pricePerUnit) => MeasurementUnit = unit;
}

public class UnitItem : Item
{
    public double Weight { get; set; }
    public UnitItem(string name, decimal pricePerUnit, double weight) : base(name, pricePerUnit) => Weight = weight;
}

public class OrderLine
{
    public Item Item { get; set; }
    public double Quantity { get; set; }
    public OrderLine(Item item, double quantity) { Item = item; Quantity = quantity; }
    public decimal LineTotal() => (decimal)Quantity * Item.PricePerUnit;
}

public class Order
{
    public DateTime Time { get; set; } = DateTime.Now;
    public ObservableCollection<OrderLine> OrderLines { get; set; } = new();
    public decimal TotalPrice => OrderLines.Sum(ol => ol.LineTotal());
}

public class Inventory
{
    private readonly Dictionary<Item,double> _stock = new();
    public void AddStock(Item item, double qty)
    {
        if (_stock.ContainsKey(item)) _stock[item] += qty;
        else _stock[item] = qty;
    }
    public void ReduceStock(Order order)
    {
        foreach (var line in order.OrderLines)
            if (_stock.ContainsKey(line.Item)) _stock[line.Item] -= line.Quantity;
    }
}

public class OrderBook
{
    public ObservableCollection<Order> QueuedOrders { get; } = new();
    public ObservableCollection<Order> ProcessedOrders { get; } = new();
    public decimal TotalRevenue { get; private set; }
    private readonly Inventory _inventory;
    public OrderBook(Inventory inventory) => _inventory = inventory;
    public void QueueOrder(Order order) => QueuedOrders.Add(order);
    public void ProcessNextOrder()
    {
        if (QueuedOrders.Count == 0) return;
        var next = QueuedOrders[0];
        QueuedOrders.RemoveAt(0);
        _inventory.ReduceStock(next);
        ProcessedOrders.Add(next);
        TotalRevenue += next.TotalPrice;
    }
}

public class Customer
{
    public string Name { get; set; }
    public ObservableCollection<Order> Orders { get; } = new();
    public Customer(string name) => Name = name;
    public void CreateOrder(OrderBook book, Order order)
    {
        Orders.Add(order);
        book.QueueOrder(order);
    }
}

public class MainViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    void Raise([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    public OrderBook OrderBook { get; }
    public ObservableCollection<Order> QueuedOrders => OrderBook.QueuedOrders;
    public ObservableCollection<Order> ProcessedOrders => OrderBook.ProcessedOrders;
    public decimal TotalRevenue => OrderBook.TotalRevenue;

    public MainViewModel()
    {
        var inv = new Inventory();
        var rice  = new BulkItem("Rice", 15m, "kg");
        var cable = new BulkItem("Copper cable", 49m, "m");
        var pen   = new UnitItem("Pen", 10m, 0.02);
        inv.AddStock(rice, 100);
        inv.AddStock(cable, 30);
        inv.AddStock(pen, 200);
        OrderBook = new OrderBook(inv);
        var c1 = new Customer("Ali");
        var o1 = new Order();
        o1.OrderLines.Add(new OrderLine(rice, 2.5));
        o1.OrderLines.Add(new OrderLine(pen, 4));
        c1.CreateOrder(OrderBook, o1);
        var c2 = new Customer("Sara");
        var o2 = new Order();
        o2.OrderLines.Add(new OrderLine(cable, 3));
        c2.CreateOrder(OrderBook, o2);
    }

    public void ProcessNext()
    {
        OrderBook.ProcessNextOrder();
        Raise(nameof(TotalRevenue));
    }
}

public class SimpleApp : Application { }

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var builder = AppBuilder.Configure(() => new SimpleApp())
                                .UsePlatformDetect()
                                .LogToTrace()
                                .SetupWithoutStarting();

        var vm = new MainViewModel();

        var header = new TextBlock
        {
            Text = "Inventory System (Queued vs Processed)",
            Margin = new Thickness(12),
            FontSize = 22
        };

        var processBtn = new Button { Content = "Process next order" };
        var revenueValue = new TextBlock
        {
            Text = vm.TotalRevenue.ToString("C"),
            VerticalAlignment = VerticalAlignment.Center,
            FontWeight = Avalonia.Media.FontWeight.Bold
        };
        processBtn.Click += (_, __) =>
        {
            vm.ProcessNext();
            revenueValue.Text = vm.TotalRevenue.ToString("C");
        };

        var queuedGrid = new DataGrid
        {
            ItemsSource = vm.QueuedOrders,
            AutoGenerateColumns = false,
            Height = 350,
            Margin = new Thickness(12)
        };
        queuedGrid.Columns.Add(new DataGridTextColumn { Header = "Time",  Binding = new Binding("Time") });
        queuedGrid.Columns.Add(new DataGridTextColumn { Header = "Lines", Binding = new Binding("OrderLines.Count") });
        queuedGrid.Columns.Add(new DataGridTextColumn { Header = "Total", Binding = new Binding("TotalPrice") });

        var processedGrid = new DataGrid
        {
            ItemsSource = vm.ProcessedOrders,
            AutoGenerateColumns = false,
            Height = 350,
            Margin = new Thickness(12)
        };
        processedGrid.Columns.Add(new DataGridTextColumn { Header = "Time",  Binding = new Binding("Time") });
        processedGrid.Columns.Add(new DataGridTextColumn { Header = "Lines", Binding = new Binding("OrderLines.Count") });
        processedGrid.Columns.Add(new DataGridTextColumn { Header = "Total", Binding = new Binding("TotalPrice") });

        var topRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            Margin = new Thickness(12)
        };
        topRow.Children.Add(processBtn);
        topRow.Children.Add(new TextBlock { Text = "Total revenue:", VerticalAlignment = VerticalAlignment.Center });
        topRow.Children.Add(revenueValue);

        var grids = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            RowDefinitions = new RowDefinitions("Auto,Auto,*")
        };
        grids.Children.Add(header);
        Grid.SetColumnSpan(header, 2);
        grids.Children.Add(topRow);
        Grid.SetRow(topRow, 1);
        grids.Children.Add(queuedGrid);
        Grid.SetRow(queuedGrid, 2);
        Grid.SetColumn(queuedGrid, 0);
        grids.Children.Add(processedGrid);
        Grid.SetRow(processedGrid, 2);
        Grid.SetColumn(processedGrid, 1);

        var window = new Window
        {
            Title = "Inventory System",
            Width = 900,
            Height = 520,
            Content = grids
        };

        window.Show();
        builder.Instance!.Run(window);
    }
}

