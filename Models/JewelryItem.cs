namespace JewelryStore
{
    public sealed class JewelryItem
    {
        public int Id { get; }
        public string Name { get; }
        public string Article { get; }
        public string TypeName { get; }
        public string MaterialName { get; }
        public int Fineness { get; }
        public double Weight { get; }
        public double? RingSize { get; }
        public string Stone { get; }
        public string Description { get; }
        public int Price { get; }
        public int Stock { get; }
        public string ImageFile { get; }

        public bool InStock => Stock > 0;

        public string MetalText => Fineness > 0 ? $"{MaterialName}, {Fineness}" : MaterialName;

        public JewelryItem(
            int id, string name, string article,
            string typeName, string materialName,
            double weight, string stone, string description,
            int price, int stock, string imageFile,
            int fineness = 0,
            double? ringSize = null)
        {
            Id = id;
            Name = name;
            Article = article;
            TypeName = typeName;
            MaterialName = materialName;
            Weight = weight;
            RingSize = ringSize;
            Stone = stone;
            Description = description;
            Price = price;
            Stock = stock;
            ImageFile = imageFile;
            Fineness = fineness;
        }
    }

    // Позиция в корзине (с учётом выбранного размера кольца)
    public sealed class CartLine
    {
        public JewelryItem Item { get; }
        public double? SelectedRingSize { get; }
        public int Quantity { get; set; }
        public int Total => Item.Price * Quantity;

        public string DisplayName => SelectedRingSize.HasValue
            ? $"{Item.Name} (розм. {FormatSize(SelectedRingSize.Value)})"
            : Item.Name;

        public CartLine(JewelryItem item, int quantity, double? selectedRingSize = null)
        {
            Item = item;
            Quantity = quantity;
            SelectedRingSize = selectedRingSize;
        }

        public static string FormatSize(double size) =>
            System.Math.Abs(size % 1) < 0.001
                ? size.ToString("0")
                : size.ToString("0.0");
    }
}