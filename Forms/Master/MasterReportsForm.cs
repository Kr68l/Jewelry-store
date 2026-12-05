using System.Drawing;
using System.Windows.Forms;

namespace JewelryStore.Forms.Master
{
    public class MasterReportsForm : MasterBaseForm
    {
        public MasterReportsForm() : base("Звіти")
        {
            ContentPanel.Controls.Add(new Label
            {
                Text = "Тут буде звіт по ремонтах (наприклад, через ReportService/ReportPdf, " +
                       "як у адміна, — скажи якщо потрібен саме такий формат).",
                Top = 20,
                Left = 20,
                AutoSize = true,
                Font = new Font("Segoe UI", 12)
            });
        }
    }
}