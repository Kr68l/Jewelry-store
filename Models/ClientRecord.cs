namespace JewelryStore
{
    public sealed class ClientRecord
    {
        public string FullName { get; }
        public string City { get; }
        public string Branch { get; }                         // "1"
        public string BranchDisplay => $"{Branch}-ше відділення";
        public string JewelryType { get; }
        public string Material { get; }
        public int SalesCount { get; }
        public string ClientId { get; }

        public ClientRecord(
            string fullName,
            string city,
            string branch,
            string jewelryType,
            string material,
            int salesCount,
            string clientId)
        {
            FullName = fullName;
            City = city;
            Branch = branch;
            JewelryType = jewelryType;
            Material = material;
            SalesCount = salesCount;
            ClientId = clientId;
        }
    }
}