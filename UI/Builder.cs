using System;
using System.Globalization;
using System.Windows.Forms;
using WindowsFormsApp1.Domain;
using WindowsFormsApp1.UI;

namespace WindowsFormsApp1
{
    public partial class Builder : Form
    {
        private readonly BuilderFormController controller;

        public Builder()
        {
            InitializeComponent();
            controller = new BuilderFormController();
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }

        private void label10_Click(object sender, EventArgs e)
        {
        }

        private void button2_Click(object sender, EventArgs e)
        {
            OperationResult result = controller.SaveModel(textName.Text);
            ShowOperationResult(result, "Модель успешно сохранена.");
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (!TryReadCutterParameters(out CutterParameters cutterParameters) ||
                !TryReadAnalysisParameters(cutterParameters, out AnalysisParameters analysisParameters))
            {
                MessageBox.Show("Ошибка: некорректные данные в одном из полей.");
                return;
            }

            OperationResult result = controller.BuildAndAnalyze(cutterParameters, analysisParameters);
            ShowOperationResult(result, "Построение модели и частотный анализ завершены.");
        }

        private void label13_Click(object sender, EventArgs e)
        {
        }

        private void label11_Click(object sender, EventArgs e)
        {
        }

        private void textBox11_TextChanged(object sender, EventArgs e)
        {
        }

        private void label12_Click(object sender, EventArgs e)
        {
        }

        private void textBox13_TextChanged(object sender, EventArgs e)
        {
        }

        private void textBox12_TextChanged(object sender, EventArgs e)
        {
        }

        private void textangle2_TextChanged(object sender, EventArgs e)
        {
        }

        private void button3_Click(object sender, EventArgs e)
        {
            using (GostBuilderForm gostBuilder = new GostBuilderForm(this))
            {
                gostBuilder.ShowDialog();
            }
        }

        public void FillOut(GostCutterData data)
        {
            if (data == null)
            {
                MessageBox.Show("Не удалось получить данные из базы.");
                return;
            }

            textd.Text = FormatNumber(data.D);
            textl.Text = FormatNumber(data.L);
            textl2.Text = FormatNumber(data.L1);
            textf1.Text = FormatNumber(data.F1);
            texth.Text = FormatNumber(data.H);
            textr.Text = FormatNumber(data.R);
            textf2.Text = FormatNumber(data.F2);
            textBox3.Text = FormatNumber(data.L2);
            textBox2.Text = FormatNumber(data.D * 0.75 / 10);
            textBox1.Text = FormatNumber(data.D * 0.75 / 10 / 20);
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (!TryParseFloat(textd.Text, out _) ||
                !TryParseInt(textl.Text, out _) ||
                !TryParseInt(textBox3.Text, out _) ||
                !TryParseDouble(textBox2.Text, out _) ||
                !TryParseDouble(textBox1.Text, out _))
            {
                MessageBox.Show("Ошибка: некорректные данные в одном из полей.");
            }
        }

        private void textd_TextChanged(object sender, EventArgs e)
        {
        }

        private void pictureBox3_Click(object sender, EventArgs e)
        {
        }

        private void pictureBox2_Click(object sender, EventArgs e)
        {
        }

        private bool TryReadCutterParameters(out CutterParameters parameters)
        {
            parameters = null;

            if (!TryParseFloat(textd.Text, out float diameter) ||
                !TryParseInt(textl.Text, out int workingLength) ||
                !TryParseInt(textl2.Text, out int totalLength) ||
                !TryParseInt(textangle1.Text, out int firstAngle) ||
                !TryParseInt(textangle2.Text, out int secondAngle) ||
                !TryParseFloat(textf1.Text, out float f1) ||
                !TryParseFloat(texth.Text, out float h) ||
                !TryParseFloat(textr.Text, out float r) ||
                !TryParseFloat(textf2.Text, out float f2) ||
                !TryParseInt(textangle3.Text, out int thirdAngle) ||
                !TryParseInt(textangle4.Text, out int fourthAngle) ||
                !TryParseInt(textBox3.Text, out int additionalLength))
            {
                return false;
            }

            parameters = new CutterParameters
            {
                Diameter = diameter,
                ShankDiameter = diameter,
                WorkingLength = workingLength,
                TotalLength = totalLength,
                FirstAngle = firstAngle,
                SecondAngle = secondAngle,
                F1 = f1,
                H = h,
                R = r,
                F2 = f2,
                ThirdAngle = thirdAngle,
                FourthAngle = fourthAngle,
                AdditionalLength = additionalLength
            };

            return true;
        }

        private bool TryReadAnalysisParameters(CutterParameters cutterParameters, out AnalysisParameters parameters)
        {
            parameters = null;

            if (cutterParameters == null ||
                !TryParseDouble(textBox2.Text, out double meshSize) ||
                !TryParseDouble(textBox1.Text, out double meshAllowance))
            {
                return false;
            }

            parameters = new AnalysisParameters
            {
                Diameter = cutterParameters.Diameter,
                Length = cutterParameters.WorkingLength + cutterParameters.AdditionalLength,
                MeshSize = meshSize,
                MeshAllowance = meshAllowance
            };

            return true;
        }

        private static bool TryParseFloat(string value, out float result)
        {
            return float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out result);
        }

        private static bool TryParseDouble(string value, out double result)
        {
            return double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out result);
        }

        private static bool TryParseInt(string value, out int result)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.CurrentCulture, out result);
        }

        private static string FormatNumber(double value)
        {
            return value.ToString(CultureInfo.CurrentCulture);
        }

        private static void ShowOperationResult(OperationResult result, string successMessage)
        {
            if (result == null)
            {
                MessageBox.Show("Операция не была выполнена.");
                return;
            }

            MessageBox.Show(result.IsSuccess ? successMessage : $"Произошла ошибка: {result.ErrorMessage}");
        }
    }
}
