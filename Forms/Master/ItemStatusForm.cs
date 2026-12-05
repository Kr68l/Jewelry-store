using System.Drawing;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class ItemStatusForm : MasterBaseForm
    {
        public ItemStatusForm() : base("Статус прикраси")
        {
            ContentPanel.Controls.Add(new Label
            {
                Text = "Тут буде пошук прикраси за артикулом і зміна її статусу " +
                       "(Не почато → Прийнято в роботу → В процесі → Готово).",
                Top = 20,
                Left = 20,
                AutoSize = true,
                Font = new Font("Segoe UI", 12)
            });
        }
    }
}