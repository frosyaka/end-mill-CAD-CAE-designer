using System;
using System.Windows.Forms;
using WindowsFormsApp1.Domain;
using WindowsFormsApp1.Infrastructure;

namespace WindowsFormsApp1
{
    public partial class GostBuilderForm : Form
    {
        private readonly GostDatabaseReader databaseReader;
        private readonly Builder builderForm;

        public GostBuilderForm(Builder builderForm)
        {
            this.builderForm = builderForm ?? throw new ArgumentNullException(nameof(builderForm));
            databaseReader = new GostDatabaseReader(new AppSettings());

            InitializeComponent();
            LoadDiameters();
        }

        private void LoadDiameters()
        {
            try
            {
                comboBox1.DataSource = databaseReader.GetDiameters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Произошла ошибка при чтении базы данных: {ex.Message}");
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                int selectedIndex = comboBox1.SelectedIndex;
                if (selectedIndex < 0)
                {
                    MessageBox.Show("Выберите диаметр из списка.");
                    return;
                }

                GostCutterData data = databaseReader.ReadById(selectedIndex + 1);
                builderForm.FillOut(data);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Произошла ошибка при получении данных из базы: {ex.Message}");
            }
        }
    }
}
