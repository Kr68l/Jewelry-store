namespace JewelryStore
{
    public sealed class JewelryItem
    {
        public int Id { get; }
        public string Name { get; }
        public string Article { get; }
        public string TypeName { get; }
        public string MaterialName { get; }
        public double Weight { get; }
        public string Stone { get; }
        public string Description { get; }
        public int Price { get; }
        public int Stock { get; }
        public string ImageFile { get; }

        public bool InStock => Stock > 0;

        public JewelryItem(
            int id, string name, string article,
            string typeName, string materialName,
            double weight, string stone, string description,
            int price, int stock, string imageFile)
        {
            Id = id;
            Name = name;
            Article = article;
            TypeName = typeName;
            MaterialName = materialName;
            Weight = weight;
            Stone = stone;
            Description = description;
            Price = price;
            Stock = stock;
            ImageFile = imageFile;
        }
    }

    // Позиция в корзине
    public sealed class CartLine
    {
        public JewelryItem Item { get; }
        public int Quantity { get; set; }
        public int Total => Item.Price * Quantity;

        public CartLine(JewelryItem item, int quantity)
        {
            Item = item;
            Quantity = quantity;
        }
    }
}