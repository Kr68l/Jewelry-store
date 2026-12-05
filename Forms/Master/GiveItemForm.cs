using System.Drawing;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class GiveItemForm : MasterBaseForm
    {
        public GiveItemForm() : base("Віддати прикрасу")
        {
            ContentPanel.Controls.Add(new Label
            {
                Text = "Тут буде форма видачі готової прикраси покупцю " +
                       "(пошук за артикулом, позначка \"Видано\").",
                Top = 20,
                Left = 20,
                AutoSize = true,
                Font = new Font("Segoe UI", 12)
            });
        }
    }
}