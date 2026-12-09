using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp17
{
    public partial class Form4 : Form
    {
        string nazvanie;
        string tekst;
        string fail;

        public Form4(string nazvanie, string tekst)
        {
            InitializeComponent();
            this.nazvanie = nazvanie;
            this.tekst = tekst;
            fail = Form3.ImyaFaila(nazvanie);
        }

        private void Form4_Load(object sender, EventArgs e)
        {
            comboBox1.SelectedIndex = 0;
            textBox4.Text = "Информация о фильме " + nazvanie;
            textBox5.Text = "Добрый день!" + Environment.NewLine + Environment.NewLine + "Результаты поиска по фильму \"" + nazvanie + "\" во вложении.";
            label8.Text = "Вложение: " + fail;
            label9.Text = "";
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            string server = comboBox1.Text.Trim();
            string ot = textBox1.Text.Trim();
            if (server == "")
            {
                MessageBox.Show("Укажите SMTP сервер");
                return;
            }
            if (ot == "" || textBox2.Text == "")
            {
                MessageBox.Show("Укажите почту отправителя и пароль");
                return;
            }
            string[] komu = textBox3.Text.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (komu.Length == 0)
            {
                MessageBox.Show("Укажите адресата");
                return;
            }

            MailMessage msg;
            try
            {
                msg = new MailMessage();
                msg.From = new MailAddress(ot);
                foreach (string a in komu)
                    msg.To.Add(new MailAddress(a));
            }
            catch (FormatException)
            {
                MessageBox.Show("Неправильный адрес почты");
                return;
            }
            msg.Subject = textBox4.Text;
            msg.SubjectEncoding = Encoding.UTF8;
            msg.Body = textBox5.Text;
            msg.BodyEncoding = Encoding.UTF8;

            byte[] bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(tekst)).ToArray();
            Attachment att = new Attachment(new MemoryStream(bytes), fail, "text/plain");
            att.NameEncoding = Encoding.UTF8;
            att.ContentType.CharSet = "utf-8";
            msg.Attachments.Add(att);

            SmtpClient smtp = new SmtpClient(server, (int)numericUpDown1.Value);
            smtp.EnableSsl = checkBox1.Checked;
            smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
            smtp.UseDefaultCredentials = false;
            smtp.Credentials = new NetworkCredential(ot, textBox2.Text);
            smtp.Timeout = 20000;

            button1.Enabled = false;
            label9.Text = "Отправка...";
            try
            {
                await smtp.SendMailAsync(msg);
                MessageBox.Show("Письмо отправлено", "Почта", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                string text = ex.Message;
                if (ex.InnerException != null)
                    text += "\n" + ex.InnerException.Message;
                if (!IsDisposed)
                    label9.Text = "Ошибка отправки";
                MessageBox.Show("Не удалось отправить письмо\n" + text, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                msg.Dispose();
                smtp.Dispose();
                if (!IsDisposed)
                    button1.Enabled = true;
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
